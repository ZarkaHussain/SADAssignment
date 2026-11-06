
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SADAssignment.Models;

namespace SADAssignment.Tests
{
    public class SecurityIntegrationTests
    {
        [Theory]
        [InlineData("/Attendance/Index")]
        [InlineData("/Attendance/ModuleAttendance")]
        [InlineData("/Reporting/Index")]
        [InlineData("/Reporting/IndividualReport?studentId=test-student")]
        public async Task ProtectedPages_RejectUnauthenticatedRequests(
            string url)
        {
            // Arrange - Start the real ASP.NET Core application
            // using the isolated test environment.
            using var factory = new CustomWebApplicationFactory();

            using var client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false
                });

            // Act - Request a protected page without logging in.
            var response = await client.GetAsync(url);

            // Assert - Identity redirects unauthenticated users
            // to the login page.
            Assert.Equal(
                HttpStatusCode.Redirect,
                response.StatusCode);

            Assert.NotNull(response.Headers.Location);

            Assert.Contains(
                "/Account/Login",
                response.Headers.Location!.ToString(),
                StringComparison.OrdinalIgnoreCase);
        }


        [Fact]
        public async Task Student_CannotAccessAcademicReportingPage()
        {
            // Arrange: start the application with its isolated test database.
            using var factory = new CustomWebApplicationFactory();

            using var client = factory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    AllowAutoRedirect = false,
                    HandleCookies = true,
                    BaseAddress = new Uri("https://localhost")
                });

            // Create a fictional student using ASP.NET Core Identity.
            using (var scope = factory.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

                var student = new ApplicationUser
                {
                    UserName = "securitystudent@test.local",
                    Email = "securitystudent@test.local",
                    FullName = "Security Test Student",
                    IsActive = true
                };

                var createResult = await userManager.CreateAsync(
                    student, "TestPassword123!");

                Assert.True(createResult.Succeeded,
                    string.Join("; ", createResult.Errors.Select(e => e.Description)));

                var roleResult = await userManager.AddToRoleAsync(
                    student, "Student");

                Assert.True(roleResult.Succeeded);
            }

            // Retrieve the login page and its antiforgery token.
            var loginPage = await client.GetAsync("/Account/Login");

            Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

            var html = await loginPage.Content.ReadAsStringAsync();

            var match = System.Text.RegularExpressions.Regex.Match(
                html,
                "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

            Assert.True(match.Success, "Antiforgery token was not found.");

            var token = System.Net.WebUtility.HtmlDecode(
                match.Groups[1].Value);

            // Act: log in through the real AccountController.
            var loginResponse = await client.PostAsync(
                "/Account/Login",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["email"] = "securitystudent@test.local",
                    ["password"] = "TestPassword123!",
                    ["__RequestVerificationToken"] = token
                }));

            // Successful login redirects to the student attendance page.
            Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);
            Assert.Contains(
                "/Attendance",
                loginResponse.Headers.Location?.ToString() ?? "");

            // Act: the authenticated student requests an academic staff page.
            var reportingResponse = await client.GetAsync("/Reporting/Index");

            // Assert: Identity denies access to the student role.
            Assert.Equal(HttpStatusCode.Redirect, reportingResponse.StatusCode);
            Assert.Contains(
                "AccessDenied",
                reportingResponse.Headers.Location?.ToString() ?? "",
                StringComparison.OrdinalIgnoreCase);
        }

[Fact]
public async Task Student_CanOnlyViewOwnModuleAttendance()
{
    // Arrange: use the isolated SQLite test database.
    using var factory = new CustomWebApplicationFactory();

    using var client = factory.CreateClient(
        new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true,
            BaseAddress = new Uri("https://localhost")
        });

    using (var scope = factory.Services.CreateScope())
    {
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var context = scope.ServiceProvider
            .GetRequiredService<SADAssignment.Data.ApplicationDbContext>();

        var studentA = new ApplicationUser
        {
            UserName = "privacy-a@test.local",
            Email = "privacy-a@test.local",
            FullName = "Privacy Student A",
            IsActive = true
        };

        var studentB = new ApplicationUser
        {
            UserName = "privacy-b@test.local",
            Email = "privacy-b@test.local",
            FullName = "Privacy Student B",
            IsActive = true
        };

        foreach (var student in new[] { studentA, studentB })
        {
            var result = await userManager.CreateAsync(
                student, "TestPassword123!");

            Assert.True(result.Succeeded,
                string.Join("; ",
                    result.Errors.Select(e => e.Description)));

            var roleResult = await userManager.AddToRoleAsync(
                student, "Student");

            Assert.True(roleResult.Succeeded);
        }

        var moduleA = new Module
        {
            ModuleCode = "PRIV101",
            ModuleName = "Student A Private Module"
        };

        var moduleB = new Module
        {
            ModuleCode = "PRIV202",
            ModuleName = "Student B Private Module"
        };

        context.Modules.AddRange(moduleA, moduleB);
        await context.SaveChangesAsync();

        var occurrenceA = new ModuleOccurrence
        {
            ModuleID = moduleA.ModuleID,
            AcademicYear = "2026/27",
            Semester = 1
        };

        var occurrenceB = new ModuleOccurrence
        {
            ModuleID = moduleB.ModuleID,
            AcademicYear = "2026/27",
            Semester = 1
        };

        context.ModuleOccurrences.AddRange(
            occurrenceA, occurrenceB);

        await context.SaveChangesAsync();

        context.StudentEnrollments.AddRange(
            new StudentEnrollment
            {
                StudentID = studentA.Id,
                OccurrenceID = occurrenceA.OccurrenceID
            },
            new StudentEnrollment
            {
                StudentID = studentB.Id,
                OccurrenceID = occurrenceB.OccurrenceID
            });

        var sessionA = new Session
        {
            OccurrenceID = occurrenceA.OccurrenceID,
            SessionType = "Lecture",
            StartTime = DateTime.Now.AddDays(-2),
            EndTime = DateTime.Now.AddDays(-2).AddHours(1),
            Location = "Room A"
        };

        var sessionB = new Session
        {
            OccurrenceID = occurrenceB.OccurrenceID,
            SessionType = "Seminar",
            StartTime = DateTime.Now.AddDays(-2),
            EndTime = DateTime.Now.AddDays(-2).AddHours(1),
            Location = "Room B"
        };

        context.Sessions.AddRange(sessionA, sessionB);
        await context.SaveChangesAsync();

        context.AttendanceRecords.AddRange(
            new AttendanceRecord
            {
                StudentID = studentA.Id,
                SessionID = sessionA.SessionID,
                Status = AttendanceStatus.Present
            },
            new AttendanceRecord
            {
                StudentID = studentB.Id,
                SessionID = sessionB.SessionID,
                Status = AttendanceStatus.Absent
            });

        await context.SaveChangesAsync();
    }

    // Log in as Student A through the real login page.
    var loginPage = await client.GetAsync("/Account/Login");

    Assert.Equal(HttpStatusCode.OK, loginPage.StatusCode);

    var html = await loginPage.Content.ReadAsStringAsync();

    var match = System.Text.RegularExpressions.Regex.Match(
        html,
        "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");

    Assert.True(match.Success, "Antiforgery token was not found.");

    var token = System.Net.WebUtility.HtmlDecode(
        match.Groups[1].Value);

    var loginResponse = await client.PostAsync(
        "/Account/Login",
        new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["email"] = "privacy-a@test.local",
            ["password"] = "TestPassword123!",
            ["__RequestVerificationToken"] = token
        }));

    Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

    // Act: Student A requests their module attendance page.
    var response = await client.GetAsync(
        "/Attendance/ModuleAttendance");

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);

    var page = await response.Content.ReadAsStringAsync();

    // Assert: Student A's module is visible.
    Assert.Contains("PRIV101", page);
    Assert.Contains("Student A Private Module", page);

    // Assert: Student B's module is not exposed.
    Assert.DoesNotContain("PRIV202", page);
    Assert.DoesNotContain("Student B Private Module", page);
}


    }

    
}
