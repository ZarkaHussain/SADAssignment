
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SADAssignment.Models;
using SADAssignment.Services.Interfaces;

namespace SADAssignment.Controllers
{
    [Authorize(Roles = "Tutor")]
    public class TutorAttendanceController : Controller
    {
        private readonly IAttendanceService _attendanceService;
        private readonly UserManager<ApplicationUser> _userManager;

        public TutorAttendanceController(
            IAttendanceService attendanceService,
            UserManager<ApplicationUser> userManager)
        {
            _attendanceService = attendanceService;
            _userManager = userManager;
        }

        // UC004 - Display teaching sessions assigned to the Tutor.
        [HttpGet]
        public async Task<IActionResult> Index(string mode = "record")
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            mode = mode == "correct" ? "correct" : "record";
            ViewBag.Mode = mode;

            var sessions = await _attendanceService
                .GetTutorSessionsAsync(tutorId);

            return View(sessions);
        }

        // UC004 - Display enrolled students for a selected session.
        [HttpGet]
        public async Task<IActionResult> RecordAttendance(
            int sessionId,
            string mode = "record")
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            var session = await _attendanceService
                .GetTutorAttendanceSessionAsync(tutorId, sessionId);

            if (session == null)
            {
                return NotFound();
            }

            mode = mode == "correct" ? "correct" : "record";
            ViewBag.Mode = mode;

            // Retrieve the rotating attendance code.
            var registration = await _attendanceService
                .GetRegistrationCodeAsync(tutorId, sessionId);

            ViewBag.IsRegistrationOpen = registration.IsOpen;
            ViewBag.AttendanceCode = registration.Code;

            return View(session);
        }

        // UC004 - Save attendance recorded manually by the Tutor.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordAttendance(
            int sessionId,
            string studentId,
            AttendanceStatus status,
            string mode = "record")
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            var result = await _attendanceService
                .RecordTutorAttendanceAsync(
                    tutorId,
                    studentId,
                    sessionId,
                    status);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(
                nameof(RecordAttendance),
                new { sessionId, mode });
        }

        // UC005 - Correct an existing attendance record.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CorrectAttendance(
            int sessionId,
            int attendanceRecordId,
            AttendanceStatus newStatus,
            string reason,
            string mode = "correct")
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            var result = await _attendanceService
                .CorrectTutorAttendanceAsync(
                    tutorId,
                    attendanceRecordId,
                    newStatus,
                    reason);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(
                nameof(RecordAttendance),
                new { sessionId, mode });
        }

        // Tutor opens attendance registration.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OpenRegistration(int sessionId)
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            var result = await _attendanceService
                .OpenRegistrationAsync(tutorId, sessionId);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(
                nameof(RecordAttendance),
                new { sessionId, mode = "record" });
        }

        // Tutor closes attendance registration.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CloseRegistration(int sessionId)
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            var result = await _attendanceService
                .CloseRegistrationAsync(tutorId, sessionId);

            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            return RedirectToAction(
                nameof(RecordAttendance),
                new { sessionId, mode = "record" });
        }

        // Return the latest rotating code to the authorised Tutor.
        [HttpGet]
        [ResponseCache(
            NoStore = true,
            Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> CurrentRegistrationCode(int sessionId)
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            // Confirm that the selected session belongs to this Tutor.
            var session = await _attendanceService
                .GetTutorAttendanceSessionAsync(tutorId, sessionId);

            if (session == null)
            {
                return NotFound();
            }

            var registration = await _attendanceService
                .GetRegistrationCodeAsync(tutorId, sessionId);

            return Json(new
            {
                isOpen = registration.IsOpen,
                code = registration.Code
            });
        }
    }
}
