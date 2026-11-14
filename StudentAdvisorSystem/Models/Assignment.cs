using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class Assignment
    {
        [Key]
        public int ID { get; set; }

        public int AdvisorID { get; set; }

        public int GroupID { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public DateTime DueDate { get; set; }

        [Required]
        public string Status { get; set; } = "To Do"; // "To Do", "In Progress", "In Review", "Done"

        // Navigation Properties
        public ProjectGroup? ProjectGroup { get; set; }
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }
}