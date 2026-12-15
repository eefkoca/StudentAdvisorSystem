using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class ProjectGroup
    {
        public const int MaxStudents = 2;

        [Key]
        public int ID { get; set; }

        [Required, StringLength(100)]
        public string GroupName { get; set; } = string.Empty;

        // The advisor assigned to this group (null until the admin assigns one).
        public int? AdvisorID { get; set; }

        public User? Advisor { get; set; }

        public ICollection<User> Students { get; set; } = new List<User>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    }
}
