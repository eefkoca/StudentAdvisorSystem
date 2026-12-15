using StudentAdvisorSystem.Models;
using StudentAdvisorSystem.Tests.Support;

namespace StudentAdvisorSystem.Tests.Unit
{
    // FR-01 Authentication and user management. Techniques: equivalence partitioning, boundary values.
    public class UserServiceTests
    {
        [Fact(DisplayName = "TC-U01 Valid e-mail and password log the user in")]
        public async Task ValidCredentials()
        {
            using var t = new TestDb();
            var user = await t.Users.ValidateCredentialsAsync("s1@test.edu", TestDb.Password);
            Assert.NotNull(user);
            Assert.Equal(t.Student1.ID, user!.ID);
        }

        [Fact(DisplayName = "TC-U02 Wrong password is rejected")]
        public async Task WrongPassword()
        {
            using var t = new TestDb();
            Assert.Null(await t.Users.ValidateCredentialsAsync("s1@test.edu", "wrong-pass"));
        }

        [Fact(DisplayName = "TC-U03 Unknown e-mail is rejected")]
        public async Task UnknownEmail()
        {
            using var t = new TestDb();
            Assert.Null(await t.Users.ValidateCredentialsAsync("nobody@test.edu", TestDb.Password));
        }

        [Theory(DisplayName = "TC-U04 Login e-mail is case-insensitive and trimmed")]
        [InlineData("S1@TEST.EDU")]
        [InlineData("  s1@test.edu ")]
        public async Task EmailNormalised(string email)
        {
            using var t = new TestDb();
            Assert.NotNull(await t.Users.ValidateCredentialsAsync(email, TestDb.Password));
        }

        [Theory(DisplayName = "TC-U05 Empty e-mail or password is rejected")]
        [InlineData(null, "x")]
        [InlineData("", "x")]
        [InlineData("s1@test.edu", "")]
        public async Task EmptyInput(string? email, string? password)
        {
            using var t = new TestDb();
            Assert.Null(await t.Users.ValidateCredentialsAsync(email, password));
        }

        [Fact(DisplayName = "TC-U06 Password of 7 characters is rejected (boundary)")]
        public async Task PasswordTooShort()
        {
            using var t = new TestDb();
            var r = await t.Users.CreateUserAsync("New", "new@test.edu", "1234567", Roles.Student);
            Assert.False(r.Succeeded);
        }

        [Fact(DisplayName = "TC-U07 Password of 8 characters is accepted (boundary)")]
        public async Task PasswordMinLength()
        {
            using var t = new TestDb();
            var r = await t.Users.CreateUserAsync("New", "new@test.edu", "12345678", Roles.Student);
            Assert.True(r.Succeeded, r.Error);
            Assert.NotEqual("12345678", r.Value!.PasswordHash);
        }

        [Fact(DisplayName = "TC-U08 Duplicate e-mail is rejected regardless of case")]
        public async Task DuplicateEmail()
        {
            using var t = new TestDb();
            var r = await t.Users.CreateUserAsync("Copy", "S1@Test.edu", "12345678", Roles.Student);
            Assert.False(r.Succeeded);
        }

        [Theory(DisplayName = "TC-U09 Unknown role or invalid e-mail is rejected")]
        [InlineData("x@test.edu", "Teacher")]
        [InlineData("not-an-email", "Student")]
        public async Task InvalidRoleOrEmail(string email, string role)
        {
            using var t = new TestDb();
            Assert.False((await t.Users.CreateUserAsync("X", email, "12345678", role)).Succeeded);
        }
    }
}
