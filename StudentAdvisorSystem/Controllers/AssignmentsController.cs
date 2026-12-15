using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;
using StudentAdvisorSystem.ViewModels;

namespace StudentAdvisorSystem.Controllers
{
    public class AssignmentsController : AppController
    {
        private readonly AssignmentService _assignments;
        private readonly IFileStorage _storage;

        public AssignmentsController(ApplicationDbContext db, AssignmentService assignments, IFileStorage storage) : base(db)
        {
            _assignments = assignments;
            _storage = storage;
        }

        public async Task<IActionResult> Index()
        {
            var user = await CurrentUserAsync();
            if (user == null) return Challenge();
            var list = await _assignments.VisibleTo(user).OrderBy(a => a.DueDate).ToListAsync();
            ViewBag.Role = user.Role;
            return View(list);
        }

        public async Task<IActionResult> Details(int id)
        {
            var user = await CurrentUserAsync();
            if (user == null) return Challenge();

            var assignment = await Db.Assignments.Include(a => a.ProjectGroup).SingleOrDefaultAsync(a => a.ID == id);
            if (assignment == null) return NotFound();
            if (!AccessPolicy.CanViewGroup(user, assignment.ProjectGroup!)) return Forbid();

            var submissions = await Db.Submissions.Where(s => s.AssignmentID == id)
                .OrderByDescending(s => s.SubmissionDate).ToListAsync();
            var studentIds = submissions.Select(s => s.StudentID).Distinct().ToList();
            var names = await Db.Users.Where(u => studentIds.Contains(u.ID)).ToDictionaryAsync(u => u.ID, u => u.FullName);

            return View(new AssignmentDetailsViewModel
            {
                Assignment = assignment,
                Submissions = submissions,
                StudentNames = names,
                CanSubmit = user.Role == Roles.Student && assignment.Status != AssignmentStatus.Done,
                CanReview = user.Role == Roles.Advisor && assignment.ProjectGroup!.AdvisorID == user.ID
            });
        }

        [HttpGet, Authorize(Roles = Roles.Advisor)]
        public async Task<IActionResult> Create()
        {
            var userId = User.GetUserId();
            return View(new CreateAssignmentViewModel
            {
                Groups = await Db.ProjectGroups.Where(g => g.AdvisorID == userId).OrderBy(g => g.GroupName).ToListAsync()
            });
        }

        [HttpPost, Authorize(Roles = Roles.Advisor), ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateAssignmentViewModel model)
        {
            var userId = User.GetUserId();
            if (ModelState.IsValid)
            {
                var result = await _assignments.CreateAsync(userId, model.GroupID, model.Title, model.Description, model.DueDate);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Task assigned to the group.";
                    return RedirectToAction(nameof(Details), new { id = result.Value!.ID });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }
            model.Groups = await Db.ProjectGroups.Where(g => g.AdvisorID == userId).OrderBy(g => g.GroupName).ToListAsync();
            return View(model);
        }

        [HttpPost, Authorize(Roles = Roles.Student), ValidateAntiForgeryToken]
        [RequestSizeLimit(AssignmentService.MaxFileBytes + 1024 * 1024)]
        public async Task<IActionResult> Submit(int id, IFormFile? file)
        {
            ServiceResult result;
            if (file == null)
            {
                result = ServiceResult.Fail("Please choose a file to upload.");
            }
            else
            {
                await using var stream = file.OpenReadStream();
                result = await _assignments.SubmitAsync(User.GetUserId(), id, stream, file.FileName, file.Length);
            }
            Flash(result, "Your file was uploaded and sent to the advisor for review.");
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost, Authorize(Roles = Roles.Advisor), ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(int submissionId, int assignmentId, string decision, string? feedback)
        {
            var approve = decision == "approve";
            var result = await _assignments.ReviewAsync(User.GetUserId(), submissionId, approve, feedback);
            Flash(result, approve ? "Submission approved." : "Revision requested.");
            return RedirectToAction(nameof(Details), new { id = assignmentId });
        }

        public async Task<IActionResult> Download(int submissionId)
        {
            var user = await CurrentUserAsync();
            if (user == null) return Challenge();

            var submission = await Db.Submissions.Include(s => s.Assignment).ThenInclude(a => a!.ProjectGroup)
                .SingleOrDefaultAsync(s => s.ID == submissionId);
            if (submission?.Assignment?.ProjectGroup == null) return NotFound();
            if (!AccessPolicy.CanViewGroup(user, submission.Assignment.ProjectGroup)) return Forbid();

            var stream = _storage.OpenRead(submission.FileURL);
            if (stream == null) return NotFound();
            return File(stream, "application/octet-stream", submission.OriginalFileName ?? submission.FileURL);
        }
    }
}
