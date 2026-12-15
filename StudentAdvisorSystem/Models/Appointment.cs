using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class Appointment
    {
        [Key]
        public int ID { get; set; }

        public int AdvisorID { get; set; }

        public int GroupID { get; set; }

        public int? SlotID { get; set; }

        public int? RequestedByID { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [StringLength(300)]
        public string? Topic { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; } = AppointmentStatus.Pending; // "Pending", "Approved", "Rejected"

        public ProjectGroup? ProjectGroup { get; set; }
        public AvailabilitySlot? Slot { get; set; }
    }
}
