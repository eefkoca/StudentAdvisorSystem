using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Data // Veya projenin namespace'ine göre düzenle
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
    }
}