
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SADAssignment.Models;
using SADAssignment.Services.Interfaces;

namespace SADAssignment.Controllers
{
    [Authorize(Roles = "ModuleLeader,CourseLeader,AcademicAdviser")]
    public class ReportingController : Controller
    {
        private readonly IReportingService _reportingService;
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly IWebHostEnvironment _environment;


        public ReportingController(
            IReportingService reportingService,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _reportingService = reportingService;
            _userManager = userManager;
            _environment = environment;
        }


        private async Task<bool> CanAccessStudentReportAsync(
            string staffId,
            string studentId)
        {
            // Sample academic assignments are available
            // only in the development environment.
            if (!_environment.IsDevelopment())
            {
                return false;
            }

            var staff = await _userManager.FindByIdAsync(staffId);
            var student = await _userManager.FindByIdAsync(studentId);

            if (staff == null || student == null ||
                !staff.IsActive || !student.IsActive)
            {
                return false;
            }

// Fictional students assigned to academic staff
// for development-only UC021 reporting tests.
var permittedTestStudents = new HashSet<string>(
    StringComparer.OrdinalIgnoreCase)
{
    "student@test.local",
    "student75@test.local",
    "student60@test.local",
    "studentescalation@test.local",
    "studentabsence@test.local"
};

if (string.IsNullOrEmpty(student.Email) ||
    !permittedTestStudents.Contains(student.Email))
{
    return false;
}

            bool isModuleLeader =
                staff.Email == "moduleleader@test.local" &&
                await _userManager.IsInRoleAsync(staff, "ModuleLeader");

            bool isCourseLeader =
                staff.Email == "courseleader@test.local" &&
                await _userManager.IsInRoleAsync(staff, "CourseLeader");

            bool isAcademicAdviser =
                staff.Email == "academicadviser@test.local" &&
                await _userManager.IsInRoleAsync(staff, "AcademicAdviser");

            return isModuleLeader ||
                   isCourseLeader ||
                   isAcademicAdviser;
        }
[HttpGet]
public async Task<IActionResult> Index()
{
    // UC021 demonstration data is only available in development.
    if (!_environment.IsDevelopment())
    {
        return Forbid();
    }

    string? staffId = _userManager.GetUserId(User);

    if (string.IsNullOrEmpty(staffId))
    {
        return Challenge();
    }

    // These students are used for development-only UC021 testing.
    string[] testStudentEmails =
    {
        "student75@test.local",
        "student60@test.local",
        "studentescalation@test.local",
        "studentabsence@test.local"
    };

    var students = new List<ApplicationUser>();

    foreach (string email in testStudentEmails)
    {
        var student = await _userManager.FindByEmailAsync(email);

        if (student != null &&
            await CanAccessStudentReportAsync(staffId, student.Id))
        {
            students.Add(student);
        }
    }

    return View(students);
}

[HttpGet]
public async Task<IActionResult> IndividualReport(
    string studentId,
    DateTime? periodStart,
    DateTime? periodEnd)
{
    // Identify the currently logged-in academic staff member.
    string? staffId = _userManager.GetUserId(User);

    if (string.IsNullOrEmpty(staffId))
    {
        return Challenge();
    }

    // Check academic scope before generating the report.
    if (string.IsNullOrWhiteSpace(studentId) ||
        !await CanAccessStudentReportAsync(staffId, studentId))
    {
        return Forbid();
    }

    // Default to the current academic year.
    int year = DateTime.Today.Month >= 9
        ? DateTime.Today.Year
        : DateTime.Today.Year - 1;

    DateTime start = periodStart ?? new DateTime(year, 9, 1);
    DateTime end = periodEnd ?? DateTime.Today;

    if (start > end)
    {
        return BadRequest("The reporting period is invalid.");
    }

    // Generate the report through the service layer.
    var report = await _reportingService
        .GenerateIndividualReportAsync(
            studentId,
            start,
            end);

    if (report == null)
    {
        return NotFound(
            "No attendance report is available for this student and period.");
    }

    return View(report);
}

    }
}
