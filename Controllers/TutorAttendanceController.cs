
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
        public async Task<IActionResult> Index()
        {
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            var sessions = await _attendanceService
                .GetTutorSessionsAsync(tutorId);

            return View(sessions);
        }

        // UC004 - Display enrolled students for a selected session.
        [HttpGet]
        public async Task<IActionResult> RecordAttendance(int sessionId)
        {
            // Identify the currently logged-in Tutor.
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            // Retrieve the session only if assigned to this Tutor.
            var session = await _attendanceService
                .GetTutorAttendanceSessionAsync(tutorId, sessionId);

            if (session == null)
            {
                // Do not expose sessions assigned to other Tutors.
                return NotFound();
            }

            return View(session);
        }


        // UC004 - Save a student's attendance recorded by the Tutor.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RecordAttendance(
            int sessionId,
            string studentId,
            AttendanceStatus status)
        {
            // Identify the logged-in Tutor.
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            // Validate and save attendance through the service layer.
            var result = await _attendanceService.RecordTutorAttendanceAsync(
                tutorId,
                studentId,
                sessionId,
                status);

            // Display feedback after redirecting to the session.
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
                new { sessionId });
        }

    
        // UC005 - Correct an existing student's attendance.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CorrectAttendance(
            int sessionId,
            int attendanceRecordId,
            AttendanceStatus newStatus,
            string reason)
        {
            // Identify the currently logged-in Tutor.
            string? tutorId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(tutorId))
            {
                return Challenge();
            }

            // Validate and save the correction through the service layer.
            var result = await _attendanceService.CorrectTutorAttendanceAsync(
                tutorId,
                attendanceRecordId,
                newStatus,
                reason);

            // Display feedback to the Tutor.
            if (result.Success)
            {
                TempData["SuccessMessage"] = result.Message;
            }
            else
            {
                TempData["ErrorMessage"] = result.Message;
            }

            // Return to the Tutor's attendance page.
            return RedirectToAction(
                nameof(RecordAttendance),
                new { sessionId });
        }


    }
}
