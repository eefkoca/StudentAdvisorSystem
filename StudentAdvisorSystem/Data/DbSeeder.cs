using Microsoft.AspNetCore.Identity;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Data
{
    // Creates demo accounts and data on an empty database so the system can be tried at once.
    public static class DbSeeder
    {
        public const string DemoPassword = "Passw0rd!";

        public static void Seed(ApplicationDbContext db, IPasswordHasher<User> hasher, TimeProvider clock)
        {
            if (db.Users.Any())
                return;

            User NewUser(string name, string email, string role)
            {
                var u = new User { FullName = name, Email = email, Role = role };
                u.PasswordHash = hasher.HashPassword(u, DemoPassword);
                return u;
            }

            var admin = NewUser("System Admin", "admin@sas.edu", Roles.Admin);
            var advisor1 = NewUser("Dr. Ayse Yilmaz", "ayse.yilmaz@sas.edu", Roles.Advisor);
            var advisor2 = NewUser("Dr. Mehmet Demir", "mehmet.demir@sas.edu", Roles.Advisor);
            var s1 = NewUser("Efe Koca", "efe.koca@sas.edu", Roles.Student);
            var s2 = NewUser("Zeynep Arslan", "zeynep.arslan@sas.edu", Roles.Student);
            var s3 = NewUser("Can Ozturk", "can.ozturk@sas.edu", Roles.Student);
            var s4 = NewUser("Elif Sahin", "elif.sahin@sas.edu", Roles.Student);
            db.Users.AddRange(admin, advisor1, advisor2, s1, s2, s3, s4);
            db.SaveChanges();

            var g1 = new ProjectGroup { GroupName = "Group A - Library App", AdvisorID = advisor1.ID };
            var g2 = new ProjectGroup { GroupName = "Group B - Clinic Booking", AdvisorID = advisor2.ID };
            db.ProjectGroups.AddRange(g1, g2);
            db.SaveChanges();

            s1.GroupID = g1.ID;
            s2.GroupID = g1.ID;
            s3.GroupID = g2.ID;
            db.SaveChanges();

            var today = clock.GetLocalNow().Date;
            db.Assignments.AddRange(
                new Assignment { AdvisorID = advisor1.ID, GroupID = g1.ID, Title = "Requirements document", Description = "Upload the first version of the SRS.", DueDate = today.AddDays(7).AddHours(17) },
                new Assignment { AdvisorID = advisor1.ID, GroupID = g1.ID, Title = "UML diagrams", Description = "Use case and sequence diagrams.", DueDate = today.AddDays(14).AddHours(17) },
                new Assignment { AdvisorID = advisor2.ID, GroupID = g2.ID, Title = "Project proposal", Description = "Two-page proposal.", DueDate = today.AddDays(5).AddHours(17) });

            db.AvailabilitySlots.AddRange(
                new AvailabilitySlot { AdvisorID = advisor1.ID, StartTime = today.AddDays(2).AddHours(10), EndTime = today.AddDays(2).AddHours(11) },
                new AvailabilitySlot { AdvisorID = advisor1.ID, StartTime = today.AddDays(3).AddHours(14), EndTime = today.AddDays(3).AddHours(15) },
                new AvailabilitySlot { AdvisorID = advisor2.ID, StartTime = today.AddDays(2).AddHours(13), EndTime = today.AddDays(2).AddHours(14) });
            db.SaveChanges();
        }
    }
}
