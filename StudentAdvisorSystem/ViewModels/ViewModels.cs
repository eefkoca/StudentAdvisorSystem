using System.ComponentModel.DataAnnotations;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.ViewModels
{
    public class LoginViewModel
    {
        [Required, EmailAddress, Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }

    public class CreateUserViewModel
    {
        [Required, Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, Display(Name = "E-mail")]
        public string Email { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(8)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = Roles.Student;
    }

    public class CreateAssignmentViewModel
    {
        [Required, Display(Name = "Group")]
        public int GroupID { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Required, Display(Name = "Deadline")]
        public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7).AddHours(17);

        public List<ProjectGroup> Groups { get; set; } = new();
    }

    public class AssignmentDetailsViewModel
    {
        public Assignment Assignment { get; set; } = null!;
        public List<Submission> Submissions { get; set; } = new();
        public Dictionary<int, string> StudentNames { get; set; } = new();
        public bool CanSubmit { get; set; }
        public bool CanReview { get; set; }
    }

    public class SlotViewModel
    {
        [Required, Display(Name = "Start")]
        public DateTime StartTime { get; set; } = DateTime.Today.AddDays(1).AddHours(10);

        [Required, Display(Name = "End")]
        public DateTime EndTime { get; set; } = DateTime.Today.AddDays(1).AddHours(11);

        public List<AvailabilitySlot> Slots { get; set; } = new();
    }

    public class AppointmentsViewModel
    {
        public List<Appointment> Appointments { get; set; } = new();
        public List<AvailabilitySlot> FreeSlots { get; set; } = new();
        public Dictionary<int, string> GroupNames { get; set; } = new();
        public string? AdvisorName { get; set; }
        public bool IsStudent { get; set; }
        public bool IsAdvisor { get; set; }
    }

    public class DashboardViewModel
    {
        public User User { get; set; } = null!;
        public ProjectGroup? Group { get; set; }
        public string? AdvisorName { get; set; }
        public List<ProjectGroup> AdvisedGroups { get; set; } = new();
        public List<Assignment> UpcomingAssignments { get; set; } = new();
        public int PendingReviews { get; set; }
        public int PendingAppointments { get; set; }
        public List<User> FreeStudents { get; set; } = new();
        public int UserCount { get; set; }
        public int GroupCount { get; set; }
    }
}
