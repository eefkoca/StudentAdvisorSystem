using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class ProjectGroup
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string GroupName { get; set; } = string.Empty;

        // The Advisor assigned to this group
        public int AdvisorID { get; set; }

        // Navigation Properties
        public ICollection<User> Students { get; set; } = new List<User>();
        public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
        public ICollection<Assignment> Assignments { get; set; } = new List<Assignment>();
    }
}