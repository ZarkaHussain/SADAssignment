
using SADAssignment.Models;

namespace SADAssignment.Repositories.Interfaces
{
    public interface IAttendanceRepository
    {
        // UC002 - Student registers attendance.
        Task<Session?> GetSessionByIdAsync(int sessionId);

        Task<bool> IsStudentEnrolledAsync(
            string studentId,
            int occurrenceId);

        Task<AttendanceRecord?> GetAttendanceRecordAsync(
            string studentId,
            int sessionId);

        Task AddAttendanceRecordAsync(AttendanceRecord record);

        Task SaveChangesAsync();

        // UC002 - Retrieve sessions for enrolled students.
        Task<List<Session>> GetStudentSessionsAsync(
            string studentId);

        // UC003 - Retrieve student attendance history.
        Task<List<AttendanceRecord>> GetStudentAttendanceRecordsAsync(
            string studentId);

        // UC004 - Retrieve sessions for modules assigned to a Tutor.
        Task<List<Session>> GetTutorSessionsAsync(
            string tutorId);

        // UC004 - Retrieve students enrolled on a module occurrence.
        Task<List<StudentEnrollment>> GetEnrolledStudentsAsync(
            int occurrenceId);

        // UC004 - Check whether a Tutor is assigned to a module occurrence.
        Task<bool> IsTutorAssignedAsync(
            string tutorId,
            int occurrenceId);

        // UC005 - Retrieve an attendance record by its ID.
        Task<AttendanceRecord?> GetAttendanceRecordByIdAsync(
            int attendanceRecordId);

        // UC005 - Store a correction in the audit history.
        Task AddAttendanceCorrectionAsync(
            AttendanceCorrection correction);

        // UC021 - Retrieve student details for reporting.
        // UC021 - Retrieve student details for reporting.
        Task<ApplicationUser?> GetStudentByIdAsync(
            string studentId);

        // UC021 - Retrieve module occurrences assigned to a Module Leader.
        Task<List<int>> GetModuleLeaderOccurrenceIdsAsync(
            string moduleLeaderId);
            }
}
