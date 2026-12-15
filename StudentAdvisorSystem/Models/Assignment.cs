using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class Assignment
    {
        [Key]
        public int ID { get; set; }

        public int AdvisorID { get; set; }

        public int GroupID { get; set; }

        [Required, StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [Required]
        public DateTime DueDate { get; set; }

        [Required, StringLength(20)]
        public string Status { get; set; } = AssignmentStatus.ToDo; // "To Do", "In Progress", "In Review", "Done"

        public ProjectGroup? ProjectGroup { get; set; }
        public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
    }
}
