using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;
using StudentAdvisorSystem.ViewModels;

namespace StudentAdvisorSystem.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    public class AdminController : AppController
    {
        private readonly UserService _users;
        private readonly GroupService _groups;

        public AdminController(ApplicationDbContext db, UserService users, GroupService groups) : base(db)
        {
            _users = users;
            _groups = groups;
        }

        public async Task<IActionResult> Users()
        {
            ViewBag.Groups = await Db.ProjectGroups.ToDictionaryAsync(g => g.ID, g => g.GroupName);
            return View(await Db.Users.OrderBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync());
        }

        [HttpGet]
        public IActionResult CreateUser() => View(new CreateUserViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _users.CreateUserAsync(model.FullName, model.Email, model.Password, model.Role);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error!);
                return View(model);
            }

            TempData["Success"] = $"User {result.Value!.FullName} was created.";
            return RedirectToAction(nameof(Users));
        }

        public async Task<IActionResult> Groups()
        {
            ViewBag.Advisors = await Db.Users.Where(u => u.Role == Roles.Advisor).OrderBy(u => u.FullName).ToListAsync();
            ViewBag.FreeStudents = await Db.Users.Where(u => u.Role == Roles.Student && u.GroupID == null).OrderBy(u => u.FullName).ToListAsync();
            var groups = await Db.ProjectGroups.Include(g => g.Students).Include(g => g.Advisor)
                .OrderBy(g => g.GroupName).ToListAsync();
            return View(groups);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateGroup(string? groupName)
        {
            Flash(await _groups.CreateGroupAsync(groupName), "Group created.");
            return RedirectToAction(nameof(Groups));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignAdvisor(int groupId, int advisorId)
        {
            Flash(await _groups.AssignAdvisorAsync(groupId, advisorId), "Advisor assigned.");
            return RedirectToAction(nameof(Groups));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudent(int groupId, int studentId)
        {
            Flash(await _groups.AddStudentAsync(groupId, studentId), "Student added to the group.");
            return RedirectToAction(nameof(Groups));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveStudent(int groupId, int studentId)
        {
            Flash(await _groups.RemoveStudentAsync(groupId, studentId), "Student removed from the group.");
            return RedirectToAction(nameof(Groups));
        }
    }
}
