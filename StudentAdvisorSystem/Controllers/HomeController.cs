using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.ViewModels;

namespace StudentAdvisorSystem.Controllers
{
    public class HomeController : AppController
    {
        public HomeController(ApplicationDbContext db) : base(db) { }

        public async Task<IActionResult> Index()
        {
            var user = await CurrentUserAsync();
            if (user == null)
                return RedirectToAction("Login", "Account");

            var model = new DashboardViewModel { User = user };

            if (user.Role == Roles.Student && user.GroupID != null)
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
