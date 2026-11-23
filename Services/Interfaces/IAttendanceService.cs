
using SADAssignment.Models;
using SADAssignment.ViewModels;

namespace SADAssignment.Services.Interfaces
{
    public interface IAttendanceService
    {
        // UC002 - Student registers attendance.
        Task<(bool Success, string Message)> RegisterAttendanceAsync(
            string studentId,
            int sessionId,
            string attendanceCode);
        // UC002 - Retrieve sessions for a student.
        Task<List<StudentSessionViewModel>> GetStudentSessionsAsync(
            string studentId);

        // UC003 - Retrieve student module attendance.
        Task<List<ModuleAttendanceViewModel>> GetStudentModuleAttendanceAsync(
            string studentId);

        // UC004 - Retrieve sessions assigned to a Tutor.
        Task<List<TutorSessionViewModel>> GetTutorSessionsAsync(
            string tutorId);

        // UC004 - Retrieve a selected session and its enrolled students.
        Task<TutorAttendanceSessionViewModel?> GetTutorAttendanceSessionAsync(
            string tutorId,
            int sessionId);

        // UC004 - Tutor manually records attendance.
        Task<(bool Success, string Message)> RecordTutorAttendanceAsync(
            string tutorId,
            string studentId,
            int sessionId,
            AttendanceStatus status);

        // Tutor opens attendance registration.
        Task<(bool Success, string Message)> OpenRegistrationAsync(
            string tutorId,
            int sessionId);

        // Tutor closes attendance registration.
        Task<(bool Success, string Message)> CloseRegistrationAsync(
            string tutorId,
            int sessionId);

        // Retrieve the current rotating code for an authorised tutor.
        Task<(bool IsOpen, string? Code)> GetRegistrationCodeAsync(
            string tutorId,
            int sessionId);

        // UC005 - Tutor corrects an existing attendance record.
        Task<(bool Success, string Message)> CorrectTutorAttendanceAsync(
            string tutorId,
            int attendanceRecordId,
            AttendanceStatus newStatus,
            string reason);
    }
}
