
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services.Interfaces;

namespace SADAssignment.Controllers
{
    [Authorize(Roles = "ModuleLeader,CourseLeader,AcademicAdviser")]
    public class ReportingController : Controller
    {
        private readonly IReportingService _reportingService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly IAttendanceRepository? _attendanceRepository;

        public ReportingController(
            IReportingService reportingService,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            IAttendanceRepository? attendanceRepository = null)
        {
            _reportingService = reportingService;
            _userManager = userManager;
            _environment = environment;
            _attendanceRepository = attendanceRepository;
        }

        // UC021 - Determine whether academic staff can access
        // the selected student's attendance report.
        private async Task<bool> CanAccessStudentReportAsync(
            string staffId,
            string studentId)
        {
            // Fictional academic assignments are development-only.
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

            // Module Leaders must have a stored assignment and
            // the student must be enrolled on that occurrence.
            if (await _userManager.IsInRoleAsync(
                staff, "ModuleLeader"))
            {
                if (_attendanceRepository == null)
                {
                    return false;
                }

                var occurrenceIds = await _attendanceRepository
                    .GetModuleLeaderOccurrenceIdsAsync(staffId);

                // The current development data assigns one module
                // occurrence to each Module Leader.
                if (occurrenceIds.Count != 1)
                {
                    return false;
                }

                return await _attendanceRepository
                    .IsStudentEnrolledAsync(
                        studentId,
                        occurrenceIds[0]);
            }

            // Preserve the existing development-only reporting
            // scope for Course Leaders and Academic Advisers.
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

            bool isCourseLeader =
                staff.Email == "courseleader@test.local" &&
                await _userManager.IsInRoleAsync(
                    staff, "CourseLeader");

            bool isAcademicAdviser =
                staff.Email == "academicadviser@test.local" &&
                await _userManager.IsInRoleAsync(
                    staff, "AcademicAdviser");

            return isCourseLeader || isAcademicAdviser;
        }

        // UC021 - Display students available for reporting.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!_environment.IsDevelopment())
            {
                return Forbid();
            }

            string? staffId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(staffId))
            {
                return Challenge();
            }

            var staff = await _userManager.FindByIdAsync(staffId);

            if (staff == null || !staff.IsActive)
            {
                return Forbid();
            }

            var students = new List<ApplicationUser>();

            if (await _userManager.IsInRoleAsync(
                staff, "ModuleLeader"))
            {
                if (_attendanceRepository == null)
                {
                    return Forbid();
                }

                var occurrenceIds = await _attendanceRepository
                    .GetModuleLeaderOccurrenceIdsAsync(staffId);

                if (occurrenceIds.Count != 1)
                {
                    return Forbid();
                }

                var enrollments = await _attendanceRepository
                    .GetEnrolledStudentsAsync(occurrenceIds[0]);

                students = enrollments
                    .Where(e => e.Student.IsActive)
                    .Select(e => e.Student)
                    .DistinctBy(s => s.Id)
                    .OrderBy(s => s.FullName)
                    .ToList();
            }
            else
            {
                // Preserve existing Course Leader and
                // Academic Adviser demonstration students.
                string[] testStudentEmails =
                {
                    "student75@test.local",
                    "student60@test.local",
                    "studentescalation@test.local",
                    "studentabsence@test.local"
                };

                foreach (string email in testStudentEmails)
                {
                    var student = await _userManager
                        .FindByEmailAsync(email);

                    if (student != null &&
                        await CanAccessStudentReportAsync(
                            staffId, student.Id))
                    {
                        students.Add(student);
                    }
                }
            }

            return View(students);
        }

        // UC021 - Generate an individual student's report.
        [HttpGet]
        public async Task<IActionResult> IndividualReport(
            string studentId,
            DateTime? periodStart,
            DateTime? periodEnd)
        {
            string? staffId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(staffId))
            {
                return Challenge();
            }

            // Check the student's academic scope on every request,
            // including direct requests with a changed studentId.
            if (string.IsNullOrWhiteSpace(studentId) ||
                !await CanAccessStudentReportAsync(
                    staffId, studentId))
            {
                return Forbid();
            }

            int year = DateTime.Today.Month >= 9
                ? DateTime.Today.Year
                : DateTime.Today.Year - 1;

            DateTime start = periodStart ??
                new DateTime(year, 9, 1);

            DateTime end = periodEnd ?? DateTime.Today;

            if (start > end)
            {
                return BadRequest(
                    "The reporting period is invalid.");
            }

            var staff = await _userManager.FindByIdAsync(staffId);

            if (staff == null || !staff.IsActive)
            {
                return Forbid();
            }

            SADAssignment.ViewModels
                .IndividualStudentAttendanceReportViewModel? report;

            if (await _userManager.IsInRoleAsync(
                staff, "ModuleLeader"))
            {
                if (_attendanceRepository == null)
                {
                    return Forbid();
                }

                var occurrenceIds = await _attendanceRepository
                    .GetModuleLeaderOccurrenceIdsAsync(staffId);

                if (occurrenceIds.Count != 1)
                {
                    return Forbid();
                }

                // Generate attendance calculations for the
                // Module Leader's authorised occurrence only.
                report = await _reportingService
                    .GenerateModuleReportAsync(
                        studentId,
                        occurrenceIds[0],
                        start,
                        end);
            }
            else
            {
                // Preserve overall reports for authorised
                // Course Leaders and Academic Advisers.
                report = await _reportingService
                    .GenerateIndividualReportAsync(
                        studentId,
                        start,
                        end);
            }

            if (report == null)
            {
                return NotFound(
                    "No attendance report is available for " +
                    "this student and reporting period.");
            }

            return View(report);
        }
    }
}
