using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Services
{
    public class AppointmentService
    {
        public static readonly TimeSpan MaxSlotLength = TimeSpan.FromHours(4);

        private readonly ApplicationDbContext _db;
        private readonly TimeProvider _clock;

        public AppointmentService(ApplicationDbContext db, TimeProvider clock)
        {
            _db = db;
            _clock = clock;
        }

        private DateTime Now => _clock.GetLocalNow().DateTime;

        // FR: an advisor defines available hours.
        public async Task<ServiceResult<AvailabilitySlot>> AddSlotAsync(int advisorId, DateTime start, DateTime end)
        {
            var advisor = await _db.Users.FindAsync(advisorId);
            if (advisor == null || advisor.Role != Roles.Advisor)
                return ServiceResult<AvailabilitySlot>.Fail("Only advisors can define available hours.");
            if (start <= Now)
                return ServiceResult<AvailabilitySlot>.Fail("The slot must start in the future.");
            if (end <= start)
                return ServiceResult<AvailabilitySlot>.Fail("The end time must be after the start time.");
            if (end - start > MaxSlotLength)
                return ServiceResult<AvailabilitySlot>.Fail("A slot can be at most 4 hours long.");

            var overlaps = await _db.AvailabilitySlots.AnyAsync(s =>
                s.AdvisorID == advisorId && start < s.EndTime && end > s.StartTime);
            if (overlaps)
                return ServiceResult<AvailabilitySlot>.Fail("This slot overlaps one of your existing slots.");

            var slot = new AvailabilitySlot { AdvisorID = advisorId, StartTime = start, EndTime = end };
            _db.AvailabilitySlots.Add(slot);
            await _db.SaveChangesAsync();
            return ServiceResult<AvailabilitySlot>.Ok(slot);
        }

        public async Task<ServiceResult> DeleteSlotAsync(int advisorId, int slotId)
        {
            var slot = await _db.AvailabilitySlots.FindAsync(slotId);
            if (slot == null || slot.AdvisorID != advisorId)
                return ServiceResult.Fail("Slot not found.");
            if (slot.IsBooked || await _db.Appointments.AnyAsync(a => a.SlotID == slotId && a.Status != AppointmentStatus.Rejected))
                return ServiceResult.Fail("A slot with an active appointment request cannot be deleted.");

            _db.AvailabilitySlots.Remove(slot);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }

        // FR: a student requests an appointment in one of the advisor's free slots.
        public async Task<ServiceResult<Appointment>> RequestAsync(int studentId, int slotId, string? topic)
        {
            var student = await _db.Users.FindAsync(studentId);
            if (student == null || student.Role != Roles.Student)
                return ServiceResult<Appointment>.Fail("Only students can request appointments.");
            if (student.GroupID == null)
                return ServiceResult<Appointment>.Fail("You must belong to a project group to request an appointment.");

            var group = await _db.ProjectGroups.FindAsync(student.GroupID.Value);
            if (group?.AdvisorID == null)
                return ServiceResult<Appointment>.Fail("Your group does not have an advisor yet.");

            var slot = await _db.AvailabilitySlots.FindAsync(slotId);
            if (slot == null || slot.AdvisorID != group.AdvisorID)
                return ServiceResult<Appointment>.Fail("You can only book your own advisor's slots.");
            if (slot.IsBooked)
                return ServiceResult<Appointment>.Fail("This slot is already booked.");
            if (slot.StartTime <= Now)
                return ServiceResult<Appointment>.Fail("This slot is in the past.");

            var duplicate = await _db.Appointments.AnyAsync(a =>
                a.GroupID == group.ID && a.SlotID == slotId && a.Status != AppointmentStatus.Rejected);
            if (duplicate)
                return ServiceResult<Appointment>.Fail("Your group has already requested this slot.");

            var appointment = new Appointment
            {
                AdvisorID = group.AdvisorID.Value,
                GroupID = group.ID,
                SlotID = slot.ID,
                RequestedByID = student.ID,
                AppointmentDate = slot.StartTime,
                Topic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim(),
                Status = AppointmentStatus.Pending
            };
            _db.Appointments.Add(appointment);
            await _db.SaveChangesAsync();
            return ServiceResult<Appointment>.Ok(appointment);
        }

        // FR: the advisor approves or rejects a pending request; approval books the slot.
        public async Task<ServiceResult> DecideAsync(int advisorId, int appointmentId, bool approve)
        {
            var appointment = await _db.Appointments.Include(a => a.Slot).SingleOrDefaultAsync(a => a.ID == appointmentId);
            if (appointment == null || appointment.AdvisorID != advisorId)
                return ServiceResult.Fail("Appointment not found.");
            if (appointment.Status != AppointmentStatus.Pending)
                return ServiceResult.Fail("Only pending requests can be approved or rejected.");

            if (!approve)
            {
                appointment.Status = AppointmentStatus.Rejected;
                await _db.SaveChangesAsync();
                return ServiceResult.Ok();
            }

            // SVTP-35: a meeting whose time has passed can only be rejected.
            if (appointment.AppointmentDate <= Now)
                return ServiceResult.Fail("This meeting time has already passed; the request can only be rejected.");

            if (appointment.Slot != null)
            {
                if (appointment.Slot.IsBooked)
                    return ServiceResult.Fail("This slot is already booked by another group.");
                appointment.Slot.IsBooked = true;

                var competing = await _db.Appointments
                    .Where(a => a.SlotID == appointment.SlotID && a.ID != appointment.ID && a.Status == AppointmentStatus.Pending)
                    .ToListAsync();
                foreach (var other in competing)
                    other.Status = AppointmentStatus.Rejected;
            }

            appointment.Status = AppointmentStatus.Approved;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok();
        }
    }
}
