using System.Net;
using System.Net.Http.Headers;
using StudentAdvisorSystem.Models;
using static StudentAdvisorSystem.Tests.Integration.HttpHelpers;

namespace StudentAdvisorSystem.Tests.Integration
{
    // Black-box tests through HTTP: authentication, role-based authorisation,
    // group-based data access and the main upload / review flow.
    public class WebFlowTests : IClassFixture<AppFactory>
    {
        private readonly AppFactory _app;

        public WebFlowTests(AppFactory app) => _app = app;

        private int AssignmentOf(string groupNameStart) =>
            _app.Query(db => db.Assignments.Where(a => a.ProjectGroup!.GroupName.StartsWith(groupNameStart)).Select(a => a.ID).First());

        [Fact(DisplayName = "TC-I01 Anonymous user is redirected to the login page")]
        public async Task AnonymousRedirect()
        {
            var response = await _app.Client().GetAsync("/Assignments");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
        }

        [Fact(DisplayName = "TC-I02 Valid login sets the auth cookie and opens the dashboard")]
        public async Task ValidLogin()
        {
            var client = _app.Client();
            var response = await LoginAsync(client, "efe.koca@sas.edu");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var dashboard = await client.GetStringAsync("/");
            Assert.Contains("Welcome, Efe Koca", dashboard);
            Assert.Contains("Group A - Library App", dashboard);
        }

        [Fact(DisplayName = "TC-I03 Invalid login shows an error and does not sign in")]
        public async Task InvalidLogin()
        {
            var client = _app.Client();
            var response = await LoginAsync(client, "efe.koca@sas.edu", "wrong-password");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Invalid e-mail or password.", await response.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Assignments")).StatusCode);
        }

        [Theory(DisplayName = "TC-I04 Non-admin users cannot open admin pages")]
        [InlineData("efe.koca@sas.edu")]
        [InlineData("ayse.yilmaz@sas.edu")]
        public async Task AdminPagesForbidden(string email)
        {
            var client = await SignedIn(_app, email);
            var response = await client.GetAsync("/Admin/Users");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        }

        [Fact(DisplayName = "TC-I05 Student cannot open another group's task (403)")]
        public async Task StudentOtherGroupForbidden()
        {
            var client = await SignedIn(_app, "efe.koca@sas.edu");
            var response = await client.GetAsync($"/Assignments/Details/{AssignmentOf("Group B")}");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        }

        [Fact(DisplayName = "TC-I06 Advisor cannot open a group that is not assigned to him/her")]
        public async Task AdvisorOtherGroupForbidden()
        {
            var client = await SignedIn(_app, "mehmet.demir@sas.edu");
            var response = await client.GetAsync($"/Assignments/Details/{AssignmentOf("Group A")}");
            Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        }

        [Fact(DisplayName = "TC-I07 Student task list shows only the own group's tasks")]
        public async Task StudentTaskList()
        {
            var client = await SignedIn(_app, "efe.koca@sas.edu");
            var html = await client.GetStringAsync("/Assignments");
            Assert.Contains("Requirements document", html);
            Assert.DoesNotContain("Project proposal", html);
        }

        [Fact(DisplayName = "TC-I08 Upload -> download -> advisor approval works end to end over HTTP")]
        public async Task UploadAndApprove()
        {
            var id = _app.Query(db => db.Assignments.Where(a => a.Title == "UML diagrams").Select(a => a.ID).First());

            var student = await SignedIn(_app, "zeynep.arslan@sas.edu");
            var token = await TokenFrom(student, $"/Assignments/Details/{id}");
            var form = new MultipartFormDataContent();
            var file = new ByteArrayContent(new byte[] { 37, 80, 68, 70 });
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "file", "uml-v1.pdf");
            form.Add(new StringContent(token), "__RequestVerificationToken");
            var upload = await student.PostAsync($"/Assignments/Submit/{id}", form);
            Assert.Equal(HttpStatusCode.Redirect, upload.StatusCode);

            var details = await student.GetStringAsync($"/Assignments/Details/{id}");
            Assert.Contains("uml-v1.pdf", details);
            Assert.Contains("In Review", details);

            var submissionId = _app.Query(db => db.Submissions.Where(s => s.AssignmentID == id).Select(s => s.ID).First());
            var download = await student.GetAsync($"/Assignments/Download?submissionId={submissionId}");
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal(new byte[] { 37, 80, 68, 70 }, await download.Content.ReadAsByteArrayAsync());

            var outsider = await SignedIn(_app, "can.ozturk@sas.edu");
            var denied = await outsider.GetAsync($"/Assignments/Download?submissionId={submissionId}");
            Assert.Contains("/Account/AccessDenied", denied.Headers.Location!.ToString());

            var advisor = await SignedIn(_app, "ayse.yilmaz@sas.edu");
            var reviewToken = await TokenFrom(advisor, $"/Assignments/Details/{id}");
            var review = await advisor.PostAsync("/Assignments/Review", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["submissionId"] = submissionId.ToString(),
                ["assignmentId"] = id.ToString(),
                ["decision"] = "approve",
                ["__RequestVerificationToken"] = reviewToken
            }));
            Assert.Equal(HttpStatusCode.Redirect, review.StatusCode);
            Assert.Equal(ReviewStatus.Approved, _app.Query(db => db.Submissions.Find(submissionId)!.ReviewStatus));
            Assert.Equal(AssignmentStatus.Done, _app.Query(db => db.Assignments.Find(id)!.Status));
        }

        [Fact(DisplayName = "TC-I09 Admin adding a third student to a full group sees an error")]
        public async Task AdminFullGroup()
        {
            var groupId = _app.Query(db => db.ProjectGroups.Where(g => g.GroupName.StartsWith("Group A")).Select(g => g.ID).First());
            var studentId = _app.Query(db => db.Users.Where(u => u.Email == "elif.sahin@sas.edu").Select(u => u.ID).First());

            var admin = await SignedIn(_app, "admin@sas.edu");
            var token = await TokenFrom(admin, "/Admin/Groups");
            var response = await admin.PostAsync("/Admin/AddStudent", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["groupId"] = groupId.ToString(),
                ["studentId"] = studentId.ToString(),
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            var page = await admin.GetStringAsync("/Admin/Groups");
            Assert.Contains("A group can have at most 2 students.", page);
            Assert.Null(_app.Query(db => db.Users.Find(studentId)!.GroupID));
        }

        [Fact(DisplayName = "TC-I10 POST without anti-forgery token is rejected (400)")]
        public async Task MissingAntiForgery()
        {
            var admin = await SignedIn(_app, "admin@sas.edu");
            var response = await admin.PostAsync("/Admin/CreateGroup", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["groupName"] = "Injected group"
            }));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact(DisplayName = "TC-I11 Appointment request -> advisor approval over HTTP books the slot")]
        public async Task AppointmentFlow()
        {
            var slotId = _app.Query(db => db.AvailabilitySlots
                .Where(s => s.Advisor!.Email == "mehmet.demir@sas.edu" && !s.IsBooked).Select(s => s.ID).First());

            var student = await SignedIn(_app, "can.ozturk@sas.edu");
            var page = await student.GetStringAsync("/Appointments");
            Assert.Contains("Dr. Mehmet Demir", page);
            var token = await TokenFrom(student, "/Appointments");
            var request = await student.PostAsync("/Appointments/RequestSlot", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["slotId"] = slotId.ToString(),
                ["topic"] = "Proposal feedback",
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, request.StatusCode);
            var appointmentId = _app.Query(db => db.Appointments.Where(a => a.SlotID == slotId).Select(a => a.ID).First());

            var advisor = await SignedIn(_app, "mehmet.demir@sas.edu");
            var advisorToken = await TokenFrom(advisor, "/Appointments");
            var decide = await advisor.PostAsync($"/Appointments/Decide/{appointmentId}", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["decision"] = "approve",
                ["__RequestVerificationToken"] = advisorToken
            }));
            Assert.Equal(HttpStatusCode.Redirect, decide.StatusCode);
            Assert.Equal(AppointmentStatus.Approved, _app.Query(db => db.Appointments.Find(appointmentId)!.Status));
            Assert.True(_app.Query(db => db.AvailabilitySlots.Find(slotId)!.IsBooked));
        }

        [Fact(DisplayName = "TC-I12 Admin creates an account that can then log in")]
        public async Task AdminCreatesUser()
        {
            var admin = await SignedIn(_app, "admin@sas.edu");
            var token = await TokenFrom(admin, "/Admin/CreateUser");
            var create = await admin.PostAsync("/Admin/CreateUser", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["FullName"] = "Deniz Kaya",
                ["Email"] = "deniz.kaya.it@sas.edu",
                ["Password"] = "Passw0rd!",
                ["Role"] = "Advisor",
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
            Assert.Contains("deniz.kaya.it@sas.edu", await admin.GetStringAsync("/Admin/Users"));

            var login = await LoginAsync(_app.Client(), "deniz.kaya.it@sas.edu");
            Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        }

        [Fact(DisplayName = "TC-I13 Advisor adds and deletes available hours over HTTP; students cannot open the page")]
        public async Task AvailabilityPages()
        {
            var advisor = await SignedIn(_app, "ayse.yilmaz@sas.edu");
            var token = await TokenFrom(advisor, "/Availability");
            var start = DateTime.Today.AddDays(30).AddHours(9);
            var add = await advisor.PostAsync("/Availability/Create", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["StartTime"] = start.ToString("yyyy-MM-ddTHH:mm"),
                ["EndTime"] = start.AddHours(1).ToString("yyyy-MM-ddTHH:mm"),
                ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.Redirect, add.StatusCode);
            var slotId = _app.Query(db => db.AvailabilitySlots.Where(s => s.StartTime == start).Select(s => s.ID).Single());

            var delete = await advisor.PostAsync($"/Availability/Delete/{slotId}", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = await TokenFrom(advisor, "/Availability")
            }));
            Assert.Equal(HttpStatusCode.Redirect, delete.StatusCode);
            Assert.False(_app.Query(db => db.AvailabilitySlots.Any(s => s.ID == slotId)));

            var student = await SignedIn(_app, "efe.koca@sas.edu");
            Assert.Contains("/Account/AccessDenied", (await student.GetAsync("/Availability")).Headers.Location!.ToString());
        }
    }
}
