using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;

namespace StudentAdvisorSystem.Tests.Support
{
    // Controllable clock so deadline and slot rules can be tested at exact boundaries.
    public class FakeClock : TimeProvider
    {
        public DateTime Now { get; set; } = new(2026, 12, 15, 12, 0, 0);

        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    public class InMemoryFileStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = new();

        public async Task<string> SaveAsync(Stream content, string extension)
        {
            using var ms = new MemoryStream();
            await content.CopyToAsync(ms);
            var name = $"{Guid.NewGuid():N}{extension}";
            Files[name] = ms.ToArray();
            return name;
        }

        public Stream? OpenRead(string storedName) =>
            Files.TryGetValue(storedName, out var bytes) ? new MemoryStream(bytes) : null;
    }

    // A fresh SQLite in-memory database per test, with a small known data set.
    public sealed class TestDb : IDisposable
    {
        private readonly SqliteConnection _connection;
        public ApplicationDbContext Db { get; }
        public FakeClock Clock { get; } = new();
        public InMemoryFileStorage Storage { get; } = new();
        public PasswordHasher<User> Hasher { get; } = new();

        public User Admin { get; }
        public User AdvisorA { get; }
        public User AdvisorB { get; }
        public User Student1 { get; }
        public User Student2 { get; }
        public User Student3 { get; }
        public User Student4 { get; }
        public ProjectGroup GroupA { get; }
        public ProjectGroup GroupB { get; }

        public const string Password = "Passw0rd!";

        public TestDb()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();
            var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
            Db = new ApplicationDbContext(options);
            Db.Database.EnsureCreated();

            Admin = AddUser("Admin", "admin@test.edu", Roles.Admin);
            AdvisorA = AddUser("Advisor A", "advisor.a@test.edu", Roles.Advisor);
            AdvisorB = AddUser("Advisor B", "advisor.b@test.edu", Roles.Advisor);
            Student1 = AddUser("Student 1", "s1@test.edu", Roles.Student);
            Student2 = AddUser("Student 2", "s2@test.edu", Roles.Student);
            Student3 = AddUser("Student 3", "s3@test.edu", Roles.Student);
            Student4 = AddUser("Student 4", "s4@test.edu", Roles.Student);
            Db.SaveChanges();

            GroupA = new ProjectGroup { GroupName = "Group A", AdvisorID = AdvisorA.ID };
            GroupB = new ProjectGroup { GroupName = "Group B", AdvisorID = AdvisorB.ID };
            Db.ProjectGroups.AddRange(GroupA, GroupB);
            Db.SaveChanges();

            Student1.GroupID = GroupA.ID;
            Student3.GroupID = GroupB.ID;
            Db.SaveChanges();
        }

        private User AddUser(string name, string email, string role)
        {
            var u = new User { FullName = name, Email = email, Role = role };
            u.PasswordHash = Hasher.HashPassword(u, Password);
            Db.Users.Add(u);
            return u;
        }

        public UserService Users => new(Db, Hasher);
        public GroupService Groups => new(Db);
        public AssignmentService Assignments => new(Db, Storage, Clock);
        public AppointmentService Appointments => new(Db, Clock);

        public Assignment AddAssignment(ProjectGroup group, DateTime due, string status = AssignmentStatus.ToDo)
        {
            var a = new Assignment { AdvisorID = group.AdvisorID!.Value, GroupID = group.ID, Title = "Task", DueDate = due, Status = status };
            Db.Assignments.Add(a);
            Db.SaveChanges();
            return a;
        }

        public AvailabilitySlot AddSlot(User advisor, DateTime start, DateTime end, bool booked = false)
        {
            var s = new AvailabilitySlot { AdvisorID = advisor.ID, StartTime = start, EndTime = end, IsBooked = booked };
            Db.AvailabilitySlots.Add(s);
            Db.SaveChanges();
            return s;
        }

        public static MemoryStream File(int bytes = 100) => new(new byte[bytes]);

        public void Dispose()
        {
            Db.Dispose();
            _connection.Dispose();
        }
    }
}
