using System.ComponentModel.DataAnnotations;

namespace StudentAdvisorSystem.Models
{
    public class User
    {
        [Key]
        public int ID { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = string.Empty; // "Student", "Advisor", "Admin"

        // Nullable int because an Advisor or Admin might not have a GroupID
        public int? GroupID { get; set; }

        // Navigation Property
        public ProjectGroup? ProjectGroup { get; set; }
    }
}