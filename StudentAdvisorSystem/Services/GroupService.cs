using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Services
{
    public class GroupService
    {
        private readonly ApplicationDbContext _db;

        public GroupService(ApplicationDbContext db) => _db = db;

        public async Task<ServiceResult<ProjectGroup>> CreateGroupAsync(string? groupName)
        {
            if (string.IsNullOrWhiteSpace(groupName))
                return ServiceResult<ProjectGroup>.Fail("Group name is required.");

            var name = groupName.Trim();
            if (await _db.ProjectGroups.AnyAsync(g => g.GroupName == name))
                return ServiceResult<ProjectGroup>.Fail("A group with this name already exists.");

            var group = new ProjectGroup { GroupName = name };
            _db.ProjectGroups.Add(group);
            await _db.SaveChangesAsync();
            return ServiceResult<ProjectGroup>.Ok(group);
        }

        // FR: the admin assigns exactly one advisor to a project group.
        public async Task<ServiceResult> AssignAdvisorAsync(int groupId, int advisorId)
        {
            var group = await _db.ProjectGroups.FindAsync(groupId);
            if (group == null)
                return ServiceResult.Fail("Group not found.");

            var advisor = await _db.Users.FindAsync(advisorId);
            if (advisor == null || advisor.Role != Roles.Advisor)
                return ServiceResult.Fail("The selected user is not an advisor.");

            group.AdvisorID = advisor.ID;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        // FR: a project group has at most two students and a student belongs to one group.
        public async Task<ServiceResult> AddStudentAsync(int groupId, int studentId)
        {
            var group = await _db.ProjectGroups.Include(g => g.Students).SingleOrDefaultAsync(g => g.ID == groupId);
            if (group == null)
                return ServiceResult.Fail("Group not found.");

            var student = await _db.Users.FindAsync(studentId);
            if (student == null || student.Role != Roles.Student)
                return ServiceResult.Fail("The selected user is not a student.");

            if (student.GroupID == groupId)
                return ServiceResult.Fail("The student is already a member of this group.");
            if (student.GroupID != null)
                return ServiceResult.Fail("The student already belongs to another group.");
            if (group.Students.Count >= ProjectGroup.MaxStudents)
                return ServiceResult.Fail($"A group can have at most {ProjectGroup.MaxStudents} students.");

            student.GroupID = group.ID;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public async Task<ServiceResult> RemoveStudentAsync(int groupId, int studentId)
        {
            var student = await _db.Users.FindAsync(studentId);
            if (student == null || student.GroupID != groupId)
                return ServiceResult.Fail("The student is not a member of this group.");

            student.GroupID = null;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
    }
}
