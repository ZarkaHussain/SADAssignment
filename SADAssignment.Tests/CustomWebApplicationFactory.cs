
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SADAssignment.Data;

namespace SADAssignment.Tests
{
    public class CustomWebApplicationFactory
        : WebApplicationFactory<Program>
    {
        private SqliteConnection? _connection;

        protected override void ConfigureWebHost(
            IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");

            builder.ConfigureServices(services =>
            {
                // Remove the application's normal database configuration.
                services.RemoveAll<
                    DbContextOptions<ApplicationDbContext>>();

                // Keep a separate in-memory SQLite database open.
                _connection = new SqliteConnection(
                    "Data Source=:memory:");

                _connection.Open();

                services.AddDbContext<ApplicationDbContext>(
                    options => options.UseSqlite(_connection));

                // Create the schema for the isolated test database.
                using var provider = services.BuildServiceProvider();
                using var scope = provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                context.Database.EnsureCreated();
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection?.Dispose();
            }
        }
    }
}
