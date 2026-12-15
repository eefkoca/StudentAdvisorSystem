using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;
using StudentAdvisorSystem.ViewModels;

namespace StudentAdvisorSystem.Controllers
{
    [Authorize(Roles = Roles.Advisor)]
    public class AvailabilityController : AppController
    {
        private readonly AppointmentService _appointments;

        public AvailabilityController(ApplicationDbContext db, AppointmentService appointments) : base(db)
            => _appointments = appointments;

        public async Task<IActionResult> Index()
        {
            var userId = User.GetUserId();
            return View(new SlotViewModel
            {
                Slots = await Db.AvailabilitySlots.Where(s => s.AdvisorID == userId).OrderBy(s => s.StartTime).ToListAsync()
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SlotViewModel model)
        {
            Flash(await _appointments.AddSlotAsync(User.GetUserId(), model.StartTime, model.EndTime), "Available hours added.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            Flash(await _appointments.DeleteSlotAsync(User.GetUserId(), id), "Slot deleted.");
            return RedirectToAction(nameof(Index));
        }
    }
}
