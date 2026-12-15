using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StudentAdvisorSystem.Data;

namespace StudentAdvisorSystem.Tests.Integration
{
    // Runs the real application (routing, auth cookies, MVC, EF Core) on a temporary SQLite file
    // seeded with the same demo data the application creates on first start.
    public class AppFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"sas-test-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("ConnectionStrings:SqliteConnection", $"Data Source={_dbPath}");
            builder.UseSetting("Database:SeedDemoData", "true");
        }

        public HttpClient Client() => CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        public T Query<T>(Func<ApplicationDbContext, T> query)
        {
            using var scope = Services.CreateScope();
            return query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { File.Delete(_dbPath); } catch (IOException) { }
        }
    }

    public static class HttpHelpers
    {
        private static readonly Regex TokenRegex = new("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");

        public static async Task<string> TokenFrom(HttpClient client, string url)
        {
            var html = await client.GetStringAsync(url);
            var m = TokenRegex.Match(html);
            if (!m.Success)
                throw new InvalidOperationException($"No anti-forgery token on {url}");
            return m.Groups[1].Value;
        }

        public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password = DbSeeder.DemoPassword)
        {
            var token = await TokenFrom(client, "/Account/Login");
            return await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = password,
                ["__RequestVerificationToken"] = token
            }));
        }

        public static async Task<HttpClient> SignedIn(AppFactory factory, string email)
        {
            var client = factory.Client();
            var response = await LoginAsync(client, email);
            if (response.StatusCode != HttpStatusCode.Redirect)
                throw new InvalidOperationException($"Login failed for {email}: {response.StatusCode}");
            return client;
        }
    }
}
