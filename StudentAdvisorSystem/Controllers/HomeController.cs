using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;
using StudentAdvisorSystem.ViewModels;

namespace StudentAdvisorSystem.Controllers
{
    public class HomeController : AppController
    {
        private readonly GroupService _groups;

        public HomeController(ApplicationDbContext db, GroupService groups) : base(db) => _groups = groups;

        public async Task<IActionResult> Index()
        {
            var user = await CurrentUserAsync();
            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new DashboardViewModel { User = user };

            if (user.Role == Roles.Student && user.GroupID == null)
            {
                model.FreeStudents = await Db.Users
                    .Where(u => u.Role == Roles.Student && u.GroupID == null && u.ID != user.ID)
                    .OrderBy(u => u.FullName).ToListAsync();
            }
            else if (user.Role == Roles.Student)
            {
                model.Group = await Db.ProjectGroups.Include(g => g.Students).Include(g => g.Advisor)
                    .SingleOrDefaultAsync(g => g.ID == user.GroupID);
                model.AdvisorName = model.Group?.Advisor?.FullName;
                model.UpcomingAssignments = await Db.Assignments
                    .Where(a => a.GroupID == user.GroupID && a.Status != AssignmentStatus.Done)
                    .OrderBy(a => a.DueDate).ToListAsync();
                model.PendingAppointments = await Db.Appointments
                    .CountAsync(a => a.GroupID == user.GroupID && a.Status == AppointmentStatus.Pending);
            }
            else if (user.Role == Roles.Advisor)
            {
                model.AdvisedGroups = await Db.ProjectGroups.Include(g => g.Students)
                    .Where(g => g.AdvisorID == user.ID).OrderBy(g => g.GroupName).ToListAsync();
                model.PendingReviews = await Db.Submissions
                    .CountAsync(s => s.Assignment!.ProjectGroup!.AdvisorID == user.ID && s.ReviewStatus == ReviewStatus.Pending);
                model.PendingAppointments = await Db.Appointments
                    .CountAsync(a => a.AdvisorID == user.ID && a.Status == AppointmentStatus.Pending);
            }
            else if (user.Role == Roles.Admin)
            {
                model.UserCount = await Db.Users.CountAsync();
                model.GroupCount = await Db.ProjectGroups.CountAsync();
            }

            return View(model);
        }

        [HttpPost, Authorize(Roles = Roles.Student), ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateMyGroup(string? groupName, int? partnerId)
        {
            var result = await _groups.CreateOwnGroupAsync(User.GetUserId(), groupName, partnerId);
            Flash(result, "Your project group was created.");
            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
        public IActionResult Privacy() => View();

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
