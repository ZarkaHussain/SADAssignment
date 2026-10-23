
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SADAssignment.Models;
using SADAssignment.Services.Interfaces;

namespace SADAssignment.Controllers
{
    [Authorize(Roles = "Student")]
    public class AttendanceController : Controller
    {
        private readonly IAttendanceService _attendanceService;
        private readonly UserManager<ApplicationUser> _userManager;

        public AttendanceController(
            IAttendanceService attendanceService,
            UserManager<ApplicationUser> userManager)
        {
            _attendanceService = attendanceService;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Identify the currently logged-in student.
            string? studentId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(studentId))
            {
                return Challenge();
            }

            // Retrieve sessions through the service layer.
            var sessions = await _attendanceService
                .GetStudentSessionsAsync(studentId);

            return View(sessions);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(int sessionId)
        {
            // Identify the currently logged-in student.
            string? studentId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(studentId))
            {
                return Challenge();
            }

            // Ask the service to register attendance.
            var result = await _attendanceService
                .RegisterAttendanceAsync(studentId, sessionId);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction("Index", "Attendance");
        }

        // UC003 - Student views their own module attendance.
        [HttpGet]
        public async Task<IActionResult> ModuleAttendance()
        {
            // Get the currently authenticated student's ID.
            string? studentId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(studentId))
            {
                return Challenge();
            }

            // Retrieve attendance summaries and history.
            var moduleAttendance = await _attendanceService
                .GetStudentModuleAttendanceAsync(studentId);

            return View(moduleAttendance);
        }
    }
}
