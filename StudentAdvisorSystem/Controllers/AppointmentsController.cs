using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;
using StudentAdvisorSystem.ViewModels;

namespace StudentAdvisorSystem.Controllers
{
    public class AppointmentsController : AppController
    {
        private readonly AppointmentService _appointments;
        private readonly TimeProvider _clock;

        public AppointmentsController(ApplicationDbContext db, AppointmentService appointments, TimeProvider clock) : base(db)
        {
            _appointments = appointments;
            _clock = clock;
        }

        public async Task<IActionResult> Index()
        {
            var user = await CurrentUserAsync();
            if (user == null) return Challenge();

            var model = new AppointmentsViewModel
            {
                IsStudent = user.Role == Roles.Student,
                IsAdvisor = user.Role == Roles.Advisor
            };
            var query = Db.Appointments.AsQueryable();

            if (model.IsStudent)
            {
                query = query.Where(a => user.GroupID != null && a.GroupID == user.GroupID);
                var group = user.GroupID == null ? null
                    : await Db.ProjectGroups.Include(g => g.Advisor).SingleOrDefaultAsync(g => g.ID == user.GroupID);
                if (group?.AdvisorID != null)
                {
                    var now = _clock.GetLocalNow().DateTime;
                    model.AdvisorName = group.Advisor?.FullName;
                    model.FreeSlots = await Db.AvailabilitySlots
                        .Where(s => s.AdvisorID == group.AdvisorID && !s.IsBooked && s.StartTime > now)
                        .OrderBy(s => s.StartTime).ToListAsync();
                }
            }
            else if (model.IsAdvisor)
            {
                query = query.Where(a => a.AdvisorID == user.ID);
            }

            model.Appointments = await query.OrderBy(a => a.AppointmentDate).ToListAsync();
            model.GroupNames = await Db.ProjectGroups.ToDictionaryAsync(g => g.ID, g => g.GroupName);
            return View(model);
        }

        [HttpPost, Authorize(Roles = Roles.Student), ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestSlot(int slotId, string? topic)
        {
            Flash(await _appointments.RequestAsync(User.GetUserId(), slotId, topic), "Appointment request sent to your advisor.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, Authorize(Roles = Roles.Advisor), ValidateAntiForgeryToken]
        public async Task<IActionResult> Decide(int id, string decision)
        {
            var approve = decision == "approve";
            Flash(await _appointments.DecideAsync(User.GetUserId(), id, approve), approve ? "Appointment approved." : "Appointment rejected.");
            return RedirectToAction(nameof(Index));
        }
    }
}
