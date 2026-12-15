using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StudentAdvisorSystem.Data;
using StudentAdvisorSystem.Models;

namespace StudentAdvisorSystem.Services
{
    public class UserService
    {
        public const int MinPasswordLength = 8;

        private readonly ApplicationDbContext _db;
        private readonly IPasswordHasher<User> _hasher;

        public UserService(ApplicationDbContext db, IPasswordHasher<User> hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        public async Task<User?> ValidateCredentialsAsync(string? email, string? password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
                return null;

            var normalized = email.Trim().ToLowerInvariant();
            var user = await _db.Users.SingleOrDefaultAsync(u => u.Email == normalized);
            if (user == null)
                return null;

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
            return result == PasswordVerificationResult.Failed ? null : user;
        }

        public async Task<ServiceResult<User>> CreateUserAsync(string? fullName, string? email, string? password, string? role)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return ServiceResult<User>.Fail("Full name is required.");
            if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email.Trim()))
                return ServiceResult<User>.Fail("A valid e-mail address is required.");
            if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
                return ServiceResult<User>.Fail($"Password must be at least {MinPasswordLength} characters.");
            if (role == null || !Roles.All.Contains(role))
                return ServiceResult<User>.Fail("Role must be Student, Advisor or Admin.");

            var normalized = email.Trim().ToLowerInvariant();
            if (await _db.Users.AnyAsync(u => u.Email == normalized))
                return ServiceResult<User>.Fail("A user with this e-mail address already exists.");

            var user = new User { FullName = fullName.Trim(), Email = normalized, Role = role };
            user.PasswordHash = _hasher.HashPassword(user, password);
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return ServiceResult<User>.Ok(user);
        }
    }
}
