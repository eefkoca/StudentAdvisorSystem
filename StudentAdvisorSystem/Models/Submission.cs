using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class Submission
    {
        [Key]
        public int ID { get; set; }

        public int AssignmentID { get; set; }

        public int StudentID { get; set; }

        // Stored file name on the server (inside App_Data/uploads), never a public URL.
        [Required]
        public string FileURL { get; set; } = string.Empty;

        [StringLength(255)]
        public string? OriginalFileName { get; set; }

        [Required, StringLength(10)]
        public string Version { get; set; } = "V1";

        [Required]
        public DateTime SubmissionDate { get; set; }

        public bool IsLate { get; set; }

        [Required, StringLength(30)]
        public string ReviewStatus { get; set; } = Models.ReviewStatus.Pending;

        [StringLength(2000)]
        public string? Feedback { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public Assignment? Assignment { get; set; }
        public User? Student { get; set; }
    }
}
