using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class User
    {
        [Key]
        public int ID { get; set; }

        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Role { get; set; } = string.Empty; // "Student", "Advisor", "Admin"

        // Only students belong to a project group; advisors and admins keep this null.
        public int? GroupID { get; set; }

        public ProjectGroup? ProjectGroup { get; set; }
    }
}
