using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Services
{
    public class AssignmentService
    {
        public const long MaxFileBytes = 10 * 1024 * 1024; // 10 MB
        public static readonly string[] AllowedExtensions = { ".pdf", ".docx", ".pptx", ".zip" };

        private readonly ApplicationDbContext _db;
        private readonly IFileStorage _storage;
        private readonly TimeProvider _clock;

        public AssignmentService(ApplicationDbContext db, IFileStorage storage, TimeProvider clock)
        {
            _db = db;
            _storage = storage;
            _clock = clock;
        }

        private DateTime Now => _clock.GetLocalNow().DateTime;

        // FR: an advisor assigns a task with a deadline to one of his/her own groups.
        public async Task<ServiceResult<Assignment>> CreateAsync(int advisorId, int groupId, string? title, string? description, DateTime dueDate)
        {
            var group = await _db.ProjectGroups.FindAsync(groupId);
            if (group == null)
                return ServiceResult<Assignment>.Fail("Group not found.");
            if (group.AdvisorID != advisorId)
                return ServiceResult<Assignment>.Fail("You can only assign tasks to your own groups.");
            if (string.IsNullOrWhiteSpace(title))
                return ServiceResult<Assignment>.Fail("Title is required.");
            if (title.Trim().Length > 150)
                return ServiceResult<Assignment>.Fail("Title can be at most 150 characters.");
            if (dueDate <= Now)
                return ServiceResult<Assignment>.Fail("The deadline must be in the future.");

            var assignment = new Assignment
            {
                AdvisorID = advisorId,
                GroupID = groupId,
                Title = title.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                DueDate = dueDate,
                Status = AssignmentStatus.ToDo
            };
            _db.Assignments.Add(assignment);
            await _db.SaveChangesAsync();
            return ServiceResult<Assignment>.Ok(assignment);
        }

        // FR: a student uploads a deliverable for an assignment of his/her own group.
        public async Task<ServiceResult<Submission>> SubmitAsync(int studentId, int assignmentId, Stream? content, string? fileName, long length)
        {
            var student = await _db.Users.FindAsync(studentId);
            if (student == null || student.Role != Roles.Student)
                return ServiceResult<Submission>.Fail("Only students can submit deliverables.");

            var assignment = await _db.Assignments.FindAsync(assignmentId);
            if (assignment == null)
                return ServiceResult<Submission>.Fail("Assignment not found.");
            if (student.GroupID != assignment.GroupID)
                return ServiceResult<Submission>.Fail("You can only submit to assignments of your own group.");
            if (assignment.Status == AssignmentStatus.Done)
                return ServiceResult<Submission>.Fail("This assignment is already approved and closed.");

            if (content == null || string.IsNullOrWhiteSpace(fileName) || length <= 0)
                return ServiceResult<Submission>.Fail("Please choose a file to upload.");
            if (length > MaxFileBytes)
                return ServiceResult<Submission>.Fail("The file is larger than 10 MB.");

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return ServiceResult<Submission>.Fail("Only .pdf, .docx, .pptx and .zip files are accepted.");

            // SVTP-34: only one version may wait for review at a time.
            if (await _db.Submissions.AnyAsync(s => s.AssignmentID == assignmentId && s.ReviewStatus == ReviewStatus.Pending))
                return ServiceResult<Submission>.Fail("Your previous version is still waiting for the advisor's review.");

            var previous = await _db.Submissions.CountAsync(s => s.AssignmentID == assignmentId);
            var stored = await _storage.SaveAsync(content, extension);
            var now = Now;

            var submission = new Submission
            {
                AssignmentID = assignmentId,
                StudentID = studentId,
                FileURL = stored,
                OriginalFileName = Path.GetFileName(fileName),
                Version = $"V{previous + 1}",
                SubmissionDate = now,
                IsLate = now > assignment.DueDate,
                ReviewStatus = ReviewStatus.Pending
            };
            _db.Submissions.Add(submission);
            assignment.Status = AssignmentStatus.InReview;
            await _db.SaveChangesAsync();
            return ServiceResult<Submission>.Ok(submission);
        }

        // FR: the advisor approves a submission or requests a revision with feedback.
        public async Task<ServiceResult> ReviewAsync(int advisorId, int submissionId, bool approve, string? feedback)
        {
            var submission = await _db.Submissions.Include(s => s.Assignment).SingleOrDefaultAsync(s => s.ID == submissionId);
            if (submission?.Assignment == null)
                return ServiceResult.Fail("Submission not found.");

            var group = await _db.ProjectGroups.FindAsync(submission.Assignment.GroupID);
            if (group == null || group.AdvisorID != advisorId)
                return ServiceResult.Fail("You can only review submissions of your own groups.");
            if (submission.ReviewStatus != ReviewStatus.Pending)
                return ServiceResult.Fail("This submission has already been reviewed.");
            if (!approve && string.IsNullOrWhiteSpace(feedback))
                return ServiceResult.Fail("Feedback is required when requesting a revision.");

            submission.ReviewStatus = approve ? ReviewStatus.Approved : ReviewStatus.RevisionRequested;
            submission.Feedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
            submission.ReviewedAt = Now;
            submission.Assignment.Status = approve ? AssignmentStatus.Done : AssignmentStatus.InProgress;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        public IQueryable<Assignment> VisibleTo(User user)
        {
            var query = _db.Assignments.Include(a => a.ProjectGroup).AsQueryable();
            return user.Role switch
            {
                Roles.Admin => query,
                Roles.Advisor => query.Where(a => a.ProjectGroup!.AdvisorID == user.ID),
                Roles.Student => query.Where(a => user.GroupID != null && a.GroupID == user.GroupID),
                _ => query.Where(a => false)
            };
        }
    }
}
