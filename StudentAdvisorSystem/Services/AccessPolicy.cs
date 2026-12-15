using System.Security.Claims;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Services
{
    // Group-based data access rules (students see only their own group,
    // advisors see only the groups assigned to them, admins see everything).
    public static class AccessPolicy
    {
        public static bool CanViewGroup(User user, ProjectGroup group) => user.Role switch
        {
            Roles.Admin => true,
            Roles.Advisor => group.AdvisorID == user.ID,
            Roles.Student => user.GroupID == group.ID,
            _ => false
        };

        public static int GetUserId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : 0;
        }
    }
}
