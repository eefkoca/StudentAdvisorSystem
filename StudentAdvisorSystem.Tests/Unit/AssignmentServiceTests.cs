using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;
using StudentAdvisorSystem.Tests.Support;

namespace StudentAdvisorSystem.Tests.Unit
{
    // FR-04 task assignment with deadlines, FR-05 deliverable upload, FR-06 review.
    // Techniques: boundary value analysis (deadline, file size, title length),
    // equivalence partitioning (file types), decision table (review outcome).
    public class AssignmentServiceTests
    {
        // ---- FR-04 create task ----

        [Fact(DisplayName = "TC-A01 Deadline in the past is rejected")]
        public async Task DeadlineInPast()
        {
            using var t = new TestDb();
            var r = await t.Assignments.CreateAsync(t.AdvisorA.ID, t.GroupA.ID, "SRS", null, t.Clock.Now.AddDays(-1));
            Assert.False(r.Succeeded);
        }

        [Fact(DisplayName = "TC-A02 Deadline equal to now is rejected (boundary)")]
        public async Task DeadlineNow()
        {
            using var t = new TestDb();
            var r = await t.Assignments.CreateAsync(t.AdvisorA.ID, t.GroupA.ID, "SRS", null, t.Clock.Now);
            Assert.False(r.Succeeded);
        }

        [Fact(DisplayName = "TC-A03 Deadline one minute in the future is accepted (boundary)")]
        public async Task DeadlineJustFuture()
        {
            using var t = new TestDb();
            var r = await t.Assignments.CreateAsync(t.AdvisorA.ID, t.GroupA.ID, "SRS", "desc", t.Clock.Now.AddMinutes(1));
            Assert.True(r.Succeeded, r.Error);
            Assert.Equal(AssignmentStatus.ToDo, r.Value!.Status);
        }

        [Fact(DisplayName = "TC-A04 Advisor cannot assign a task to another advisor's group")]
        public async Task OtherAdvisorsGroup()
        {
            using var t = new TestDb();
            var r = await t.Assignments.CreateAsync(t.AdvisorB.ID, t.GroupA.ID, "SRS", null, t.Clock.Now.AddDays(3));
            Assert.False(r.Succeeded);
        }

        [Theory(DisplayName = "TC-A05 Title length boundaries (0, 150, 151 characters)")]
        [InlineData(0, false)]
        [InlineData(150, true)]
        [InlineData(151, false)]
        public async Task TitleLength(int length, bool expected)
        {
            using var t = new TestDb();
            var r = await t.Assignments.CreateAsync(t.AdvisorA.ID, t.GroupA.ID, new string('x', length), null, t.Clock.Now.AddDays(3));
            Assert.Equal(expected, r.Succeeded);
        }

        // ---- FR-05 upload ----

        [Fact(DisplayName = "TC-S01 On-time upload creates V1, is not late and moves the task to In Review")]
        public async Task OnTimeUpload()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            var r = await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "srs.pdf", 100);
            Assert.True(r.Succeeded, r.Error);
            Assert.Equal("V1", r.Value!.Version);
            Assert.False(r.Value.IsLate);
            Assert.Equal(AssignmentStatus.InReview, a.Status);
            Assert.Single(t.Storage.Files);
        }

        [Fact(DisplayName = "TC-S02 Upload exactly at the deadline is not late (boundary)")]
        public async Task UploadAtDeadline()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now);
            var r = await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "srs.pdf", 100);
            Assert.False(r.Value!.IsLate);
        }

        [Fact(DisplayName = "TC-S03 Upload one second after the deadline is marked late (boundary)")]
        public async Task UploadAfterDeadline()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddSeconds(-1));
            var r = await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "srs.pdf", 100);
            Assert.True(r.Succeeded, r.Error);
            Assert.True(r.Value!.IsLate);
        }

        [Fact(DisplayName = "TC-S04 A second upload after a revision request becomes V2")]
        public async Task SecondVersion()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            var v1 = (await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "v1.pdf", 100)).Value!;
            await t.Assignments.ReviewAsync(t.AdvisorA.ID, v1.ID, false, "fix");
            var r = await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "v2.pdf", 100);
            Assert.Equal("V2", r.Value!.Version);
        }

        [Fact(DisplayName = "TC-S05 A student cannot upload to another group's task")]
        public async Task OtherGroupUpload()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupB, t.Clock.Now.AddDays(1));
            Assert.False((await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "x.pdf", 100)).Succeeded);
        }

        [Theory(DisplayName = "TC-S06 File type partitions (allowed vs. rejected extensions)")]
        [InlineData("report.pdf", true)]
        [InlineData("report.DOCX", true)]
        [InlineData("slides.pptx", true)]
        [InlineData("code.zip", true)]
        [InlineData("virus.exe", false)]
        [InlineData("notes.txt", false)]
        [InlineData("noextension", false)]
        public async Task FileTypes(string name, bool expected)
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            Assert.Equal(expected, (await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), name, 100)).Succeeded);
        }

        [Theory(DisplayName = "TC-S07 File size boundaries (0 B, 1 B, 10 MB, 10 MB + 1 B)")]
        [InlineData(0L, false)]
        [InlineData(1L, true)]
        [InlineData(AssignmentService.MaxFileBytes, true)]
        [InlineData(AssignmentService.MaxFileBytes + 1, false)]
        public async Task FileSize(long size, bool expected)
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            Assert.Equal(expected, (await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(1), "a.pdf", size)).Succeeded);
        }

        [Fact(DisplayName = "TC-S08 Upload to an approved (Done) task is rejected")]
        public async Task UploadToDoneTask()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1), AssignmentStatus.Done);
            Assert.False((await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "a.pdf", 100)).Succeeded);
        }

        [Fact(DisplayName = "TC-S09 A new upload while the previous version is still waiting for review is rejected")]
        public async Task UploadWhilePendingReview()
        {
            using var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "v1.pdf", 100);
            var second = await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "v2.pdf", 100);
            Assert.False(second.Succeeded);
            Assert.Equal(1, t.Db.Submissions.Count(s => s.AssignmentID == a.ID));
        }

        // ---- FR-06 review (decision table) ----

        private static async Task<(TestDb t, Assignment a, Submission s)> Submitted()
        {
            var t = new TestDb();
            var a = t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            var s = (await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "a.pdf", 100)).Value!;
            return (t, a, s);
        }

        [Fact(DisplayName = "TC-R01 Approve -> submission Approved, task Done")]
        public async Task Approve()
        {
            var (t, a, s) = await Submitted();
            using (t)
            {
                Assert.True((await t.Assignments.ReviewAsync(t.AdvisorA.ID, s.ID, true, null)).Succeeded);
                Assert.Equal(ReviewStatus.Approved, s.ReviewStatus);
                Assert.Equal(AssignmentStatus.Done, a.Status);
            }
        }

        [Fact(DisplayName = "TC-R02 Request revision with feedback -> Revision Requested, task In Progress")]
        public async Task RequestRevision()
        {
            var (t, a, s) = await Submitted();
            using (t)
            {
                Assert.True((await t.Assignments.ReviewAsync(t.AdvisorA.ID, s.ID, false, "Add use cases")).Succeeded);
                Assert.Equal(ReviewStatus.RevisionRequested, s.ReviewStatus);
                Assert.Equal("Add use cases", s.Feedback);
                Assert.Equal(AssignmentStatus.InProgress, a.Status);
            }
        }

        [Fact(DisplayName = "TC-R03 Request revision without feedback is rejected")]
        public async Task RevisionNeedsFeedback()
        {
            var (t, _, s) = await Submitted();
            using (t)
                Assert.False((await t.Assignments.ReviewAsync(t.AdvisorA.ID, s.ID, false, " ")).Succeeded);
        }

        [Fact(DisplayName = "TC-R04 Another group's advisor cannot review the submission")]
        public async Task OtherAdvisorReview()
        {
            var (t, _, s) = await Submitted();
            using (t)
                Assert.False((await t.Assignments.ReviewAsync(t.AdvisorB.ID, s.ID, true, null)).Succeeded);
        }

        [Fact(DisplayName = "TC-R05 A submission cannot be reviewed twice")]
        public async Task ReviewTwice()
        {
            var (t, _, s) = await Submitted();
            using (t)
            {
                await t.Assignments.ReviewAsync(t.AdvisorA.ID, s.ID, false, "fix");
                Assert.False((await t.Assignments.ReviewAsync(t.AdvisorA.ID, s.ID, true, null)).Succeeded);
            }
        }

        [Fact(DisplayName = "TC-R06 After a revision request the student can upload V2")]
        public async Task ResubmitAfterRevision()
        {
            var (t, a, s) = await Submitted();
            using (t)
            {
                await t.Assignments.ReviewAsync(t.AdvisorA.ID, s.ID, false, "fix");
                var r = await t.Assignments.SubmitAsync(t.Student1.ID, a.ID, TestDb.File(), "v2.pdf", 100);
                Assert.True(r.Succeeded, r.Error);
                Assert.Equal("V2", r.Value!.Version);
                Assert.Equal(AssignmentStatus.InReview, a.Status);
            }
        }

        // ---- FR-07 group-based access (SVTP-12 / SVTP-16) ----

        [Fact(DisplayName = "TC-X01 Task lists are filtered by role and group")]
        public async Task VisibleTo()
        {
            using var t = new TestDb();
            t.AddAssignment(t.GroupA, t.Clock.Now.AddDays(1));
            t.AddAssignment(t.GroupB, t.Clock.Now.AddDays(1));
            Assert.Single(t.Assignments.VisibleTo(t.Student1));
            Assert.Single(t.Assignments.VisibleTo(t.AdvisorB));
            Assert.Equal(2, t.Assignments.VisibleTo(t.Admin).Count());
            Assert.Empty(t.Assignments.VisibleTo(t.Student4)); // student without a group
            await Task.CompletedTask;
        }
    }
}
