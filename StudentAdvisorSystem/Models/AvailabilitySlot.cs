using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    // A time window in which an advisor accepts meeting requests.
    public class AvailabilitySlot
    {
        [Key]
        public int ID { get; set; }

        public int AdvisorID { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        public bool IsBooked { get; set; }

        public User? Advisor { get; set; }
    }
}
