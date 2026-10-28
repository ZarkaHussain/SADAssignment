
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

    }

    
}
