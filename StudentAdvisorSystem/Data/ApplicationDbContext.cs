using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<ProjectGroup> ProjectGroups { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<AvailabilitySlot> AvailabilitySlots { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(e =>
            {
                e.HasIndex(u => u.Email).IsUnique();
                // GroupID is the real foreign key (the first model left it unmapped,
                // so EF created a shadow ProjectGroupID column instead).
                e.HasOne(u => u.ProjectGroup)
                 .WithMany(g => g.Students)
                 .HasForeignKey(u => u.GroupID)
                 .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<ProjectGroup>(e =>
            {
                e.HasOne(g => g.Advisor)
                 .WithMany()
                 .HasForeignKey(g => g.AdvisorID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Assignment>(e =>
            {
                e.HasOne(a => a.ProjectGroup)
                 .WithMany(g => g.Assignments)
                 .HasForeignKey(a => a.GroupID)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Appointment>(e =>
            {
                e.HasOne(a => a.ProjectGroup)
                 .WithMany(g => g.Appointments)
                 .HasForeignKey(a => a.GroupID)
                 .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(a => a.Slot)
                 .WithMany()
                 .HasForeignKey(a => a.SlotID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Submission>(e =>
            {
                e.HasOne(s => s.Assignment)
                 .WithMany(a => a.Submissions)
                 .HasForeignKey(s => s.AssignmentID)
                 .OnDelete(DeleteBehavior.Cascade);
                e.HasOne(s => s.Student)
                 .WithMany()
                 .HasForeignKey(s => s.StudentID)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<AvailabilitySlot>(e =>
            {
                e.HasOne(s => s.Advisor)
                 .WithMany()
                 .HasForeignKey(s => s.AdvisorID)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
