
using SADAssignment.Models;

namespace SADAssignment.Repositories.Interfaces
{
    public interface IAttendanceRepository
    {
        Task<Session?> GetSessionByIdAsync(int sessionId);

        Task<bool> IsStudentEnrolledAsync(
            string studentId,
            int occurrenceId);

        Task<AttendanceRecord?> GetAttendanceRecordAsync(
            string studentId,
            int sessionId);

        Task AddAttendanceRecordAsync(AttendanceRecord record);

        Task SaveChangesAsync();

        // Retrieve sessions for modules the student is enrolled on.
        Task<List<Session>> GetStudentSessionsAsync(
            string studentId);
        

Task<List<AttendanceRecord>> GetStudentAttendanceRecordsAsync(
    string studentId);

    }
}
