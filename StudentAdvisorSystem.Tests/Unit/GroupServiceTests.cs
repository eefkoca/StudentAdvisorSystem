using StudentAdvisorSystem.Tests.Support;

namespace StudentAdvisorSystem.Tests.Unit
{
    // FR-02 Group management (max two students) and FR-03 advisor assignment.
    // Techniques: boundary value analysis on group size, equivalence partitioning on user roles.
    public class GroupServiceTests
    {
        [Fact(DisplayName = "TC-G01 Adding the 1st student to an empty group succeeds")]
        public async Task FirstStudent()
        {
            using var t = new TestDb();
            var g = (await t.Groups.CreateGroupAsync("Group C")).Value!;
            Assert.True((await t.Groups.AddStudentAsync(g.ID, t.Student2.ID)).Succeeded);
        }

        [Fact(DisplayName = "TC-G02 Adding the 2nd student (capacity boundary) succeeds")]
        public async Task SecondStudent()
        {
            using var t = new TestDb();
            var r = await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student2.ID);
            Assert.True(r.Succeeded, r.Error);
            Assert.Equal(t.GroupA.ID, t.Student2.GroupID);
        }

        [Fact(DisplayName = "TC-G03 Adding a 3rd student is rejected")]
        public async Task ThirdStudent()
        {
            using var t = new TestDb();
            await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student2.ID);
            var r = await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student4.ID);
            Assert.False(r.Succeeded);
            Assert.Contains("at most 2", r.Error);
            Assert.Null(t.Student4.GroupID);
        }

        [Fact(DisplayName = "TC-G04 A student who is already in another group cannot be added")]
        public async Task StudentInOtherGroup()
        {
            using var t = new TestDb();
            Assert.False((await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student3.ID)).Succeeded);
        }

        [Fact(DisplayName = "TC-G05 An advisor cannot be added as a group member")]
        public async Task AdvisorAsMember()
        {
            using var t = new TestDb();
            Assert.False((await t.Groups.AddStudentAsync(t.GroupA.ID, t.AdvisorB.ID)).Succeeded);
        }

        [Fact(DisplayName = "TC-G06 Assigning an advisor to a group succeeds")]
        public async Task AssignAdvisor()
        {
            using var t = new TestDb();
            Assert.True((await t.Groups.AssignAdvisorAsync(t.GroupA.ID, t.AdvisorB.ID)).Succeeded);
            Assert.Equal(t.AdvisorB.ID, t.GroupA.AdvisorID);
        }

        [Fact(DisplayName = "TC-G07 Assigning a student as advisor is rejected")]
        public async Task AssignStudentAsAdvisor()
        {
            using var t = new TestDb();
            Assert.False((await t.Groups.AssignAdvisorAsync(t.GroupA.ID, t.Student2.ID)).Succeeded);
        }

        [Theory(DisplayName = "TC-G08 Empty or duplicate group name is rejected")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("Group A")]
        public async Task InvalidGroupName(string name)
        {
            using var t = new TestDb();
            Assert.False((await t.Groups.CreateGroupAsync(name)).Succeeded);
        }

        [Fact(DisplayName = "TC-G09 Removing a student frees a place in the group")]
        public async Task RemoveStudent()
        {
            using var t = new TestDb();
            await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student2.ID);
            Assert.True((await t.Groups.RemoveStudentAsync(t.GroupA.ID, t.Student2.ID)).Succeeded);
            Assert.True((await t.Groups.AddStudentAsync(t.GroupA.ID, t.Student4.ID)).Succeeded);
        }

        [Fact(DisplayName = "TC-G10 A student without a group creates a group with a partner (SVTP-7)")]
        public async Task StudentCreatesOwnGroup()
        {
            using var t = new TestDb();
            var r = await t.Groups.CreateOwnGroupAsync(t.Student2.ID, "Group C", t.Student4.ID);
            Assert.True(r.Succeeded, r.Error);
            Assert.Equal(r.Value!.ID, t.Student2.GroupID);
            Assert.Equal(r.Value.ID, t.Student4.GroupID);
        }

        [Fact(DisplayName = "TC-G11 A student who already has a group cannot create another one")]
        public async Task StudentWithGroupCannotCreate()
        {
            using var t = new TestDb();
            Assert.False((await t.Groups.CreateOwnGroupAsync(t.Student1.ID, "Group C", null)).Succeeded);
        }

        [Fact(DisplayName = "TC-G12 A partner who already belongs to a group is rejected and no group is created")]
        public async Task PartnerInOtherGroup()
        {
            using var t = new TestDb();
            Assert.False((await t.Groups.CreateOwnGroupAsync(t.Student2.ID, "Group C", t.Student3.ID)).Succeeded);
            Assert.Equal(2, t.Db.ProjectGroups.Count());
            Assert.Null(t.Student2.GroupID);
        }
    }
}
