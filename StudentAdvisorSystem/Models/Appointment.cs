using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class Appointment
    {
        [Key]
        public int ID { get; set; }

        public int AdvisorID { get; set; }

        public int GroupID { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        public string Status { get; set; } = "Pending"; // "Pending", "Approved", "Rejected"

        // Navigation Property
        public ProjectGroup? ProjectGroup { get; set; }
    }
}