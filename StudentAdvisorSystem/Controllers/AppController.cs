using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Services;

namespace StudentAdvisorSystem.Controllers
{
    // Base class for pages that need a signed-in user loaded from the database.
    [Authorize]
    public abstract class AppController : Controller
    {
        protected readonly ApplicationDbContext Db;

        protected AppController(ApplicationDbContext db) => Db = db;

        protected async Task<User?> CurrentUserAsync() => await Db.Users.FindAsync(User.GetUserId());

        protected void Flash(ServiceResult result, string successMessage)
        {
            if (result.Succeeded)
                TempData["Success"] = successMessage;
            else
                TempData["Error"] = result.Error;
        }
    }
}
