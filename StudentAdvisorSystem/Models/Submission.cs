using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class Submission
    {
        [Key]
        public int ID { get; set; }

        public int AssignmentID { get; set; }

        public int StudentID { get; set; }

        [Required]
        public string FileURL { get; set; } = string.Empty;

        [Required]
        public string Version { get; set; } = "V1";

        [Required]
        public DateTime SubmissionDate { get; set; } = DateTime.Now;

        public bool IsLate { get; set; } = false;

        // Navigation Property
        public Assignment? Assignment { get; set; }
    }
}