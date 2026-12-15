using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Tests.Support;

namespace StudentAdvisorSystem.Tests.Unit
{
    // FR-08 advisor availability and FR-09 appointment requests.
    // Techniques: boundary value analysis (slot times), state transition testing
    // (Pending -> Approved / Rejected) and equivalence partitioning (who may book).
    public class AppointmentServiceTests
    {
        [Fact(DisplayName = "TC-P01 Slot starting in the past is rejected")]
        public async Task SlotInPast()
        {
            using var t = new TestDb();
            var r = await t.Appointments.AddSlotAsync(t.AdvisorA.ID, t.Clock.Now.AddHours(-1), t.Clock.Now.AddHours(1));
            Assert.False(r.Succeeded);
        }

        [Fact(DisplayName = "TC-P02 End time equal to start time is rejected (boundary)")]
        public async Task EndEqualsStart()
        {
            using var t = new TestDb();
            var start = t.Clock.Now.AddDays(1);
            Assert.False((await t.Appointments.AddSlotAsync(t.AdvisorA.ID, start, start)).Succeeded);
        }

        [Theory(DisplayName = "TC-P03 Slot length boundaries (4 h accepted, 4 h 1 min rejected)")]
        [InlineData(240, true)]
        [InlineData(241, false)]
        public async Task SlotLength(int minutes, bool expected)
        {
            using var t = new TestDb();
            var start = t.Clock.Now.AddDays(1);
            Assert.Equal(expected, (await t.Appointments.AddSlotAsync(t.AdvisorA.ID, start, start.AddMinutes(minutes))).Succeeded);
        }

        [Fact(DisplayName = "TC-P04 Overlapping slot is rejected")]
        public async Task OverlappingSlot()
        {
            using var t = new TestDb();
            var start = t.Clock.Now.AddDays(1);
            t.AddSlot(t.AdvisorA, start, start.AddHours(1));
            Assert.False((await t.Appointments.AddSlotAsync(t.AdvisorA.ID, start.AddMinutes(30), start.AddMinutes(90))).Succeeded);
        }

        [Fact(DisplayName = "TC-P05 Adjacent slot (end = next start) is accepted (boundary)")]
        public async Task AdjacentSlot()
        {
            using var t = new TestDb();
            var start = t.Clock.Now.AddDays(1);
            t.AddSlot(t.AdvisorA, start, start.AddHours(1));
            Assert.True((await t.Appointments.AddSlotAsync(t.AdvisorA.ID, start.AddHours(1), start.AddHours(2))).Succeeded);
        }

        [Fact(DisplayName = "TC-P06 Students cannot define available hours")]
        public async Task StudentCannotAddSlot()
        {
            using var t = new TestDb();
            var start = t.Clock.Now.AddDays(1);
            Assert.False((await t.Appointments.AddSlotAsync(t.Student1.ID, start, start.AddHours(1))).Succeeded);
        }

        [Fact(DisplayName = "TC-P07 Request in own advisor's free slot -> Pending")]
        public async Task RequestPending()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            var r = await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, "SRS review");
            Assert.True(r.Succeeded, r.Error);
            Assert.Equal(AppointmentStatus.Pending, r.Value!.Status);
            Assert.False(slot.IsBooked);
        }

        [Fact(DisplayName = "TC-P08 Pending -> Approved books the slot and rejects competing requests")]
        public async Task ApproveBooksSlot()
        {
            using var t = new TestDb();
            await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student2.ID);
            var groupC = (await t.Groups.CreateGroupAsync("Group C")).Value!;
            await t.Groups.AssignAdvisorAsync(groupC.ID, t.AdvisorA.ID);
            await t.Groups.AddStudentAsync(groupC.ID, t.Student4.ID);

            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            var first = (await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Value!;
            var second = (await t.Appointments.RequestAsync(t.Student4.ID, slot.ID, null)).Value!;

            Assert.True((await t.Appointments.DecideAsync(t.AdvisorA.ID, first.ID, true)).Succeeded);
            Assert.Equal(AppointmentStatus.Approved, first.Status);
            Assert.True(slot.IsBooked);
            Assert.Equal(AppointmentStatus.Rejected, second.Status);
        }

        [Fact(DisplayName = "TC-P09 Pending -> Rejected keeps the slot free")]
        public async Task RejectKeepsSlotFree()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            var a = (await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Value!;
            Assert.True((await t.Appointments.DecideAsync(t.AdvisorA.ID, a.ID, false)).Succeeded);
            Assert.Equal(AppointmentStatus.Rejected, a.Status);
            Assert.False(slot.IsBooked);
        }

        [Fact(DisplayName = "TC-P10 Approved or rejected requests cannot be decided again")]
        public async Task DecideTwice()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            var a = (await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Value!;
            await t.Appointments.DecideAsync(t.AdvisorA.ID, a.ID, false);
            Assert.False((await t.Appointments.DecideAsync(t.AdvisorA.ID, a.ID, true)).Succeeded);
        }

        [Fact(DisplayName = "TC-P11 A booked slot cannot be requested")]
        public async Task BookedSlot()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1), booked: true);
            Assert.False((await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Succeeded);
        }

        [Fact(DisplayName = "TC-P12 A student cannot book another advisor's slot")]
        public async Task OtherAdvisorsSlot()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorB, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            Assert.False((await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Succeeded);
        }

        [Fact(DisplayName = "TC-P13 A student without a group cannot request an appointment")]
        public async Task NoGroup()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            Assert.False((await t.Appointments.RequestAsync(t.Student4.ID, slot.ID, null)).Succeeded);
        }

        [Fact(DisplayName = "TC-P14 The same group cannot request the same slot twice")]
        public async Task DuplicateRequest()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null);
            Assert.False((await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Succeeded);
        }

        [Fact(DisplayName = "TC-P15 Another advisor cannot decide on the request")]
        public async Task OtherAdvisorDecides()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            var a = (await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Value!;
            Assert.False((await t.Appointments.DecideAsync(t.AdvisorB.ID, a.ID, true)).Succeeded);
        }

        [Fact(DisplayName = "TC-P16 A slot with an active request cannot be deleted")]
        public async Task DeleteRequestedSlot()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddDays(1), t.Clock.Now.AddDays(1).AddHours(1));
            await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null);
            Assert.False((await t.Appointments.DeleteSlotAsync(t.AdvisorA.ID, slot.ID)).Succeeded);
        }

        [Fact(DisplayName = "TC-P17 A request whose slot time has already passed cannot be approved")]
        public async Task ApprovePastSlot()
        {
            using var t = new TestDb();
            var slot = t.AddSlot(t.AdvisorA, t.Clock.Now.AddHours(1), t.Clock.Now.AddHours(2));
            var a = (await t.Appointments.RequestAsync(t.Student1.ID, slot.ID, null)).Value!;
            t.Clock.Now = t.Clock.Now.AddHours(3); // the advisor reacts after the meeting time
            Assert.False((await t.Appointments.DecideAsync(t.AdvisorA.ID, a.ID, true)).Succeeded);
            Assert.False(slot.IsBooked);
        }
    }
}
