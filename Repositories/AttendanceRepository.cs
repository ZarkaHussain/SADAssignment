
using Microsoft.EntityFrameworkCore;
using SADAssignment.Data;
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;

namespace SADAssignment.Repositories
{
    public class AttendanceRepository : IAttendanceRepository
    {
        private readonly ApplicationDbContext _context;

        public AttendanceRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Session?> GetSessionByIdAsync(int sessionId)
        {
            return await _context.Sessions
                .FirstOrDefaultAsync(s => s.SessionID == sessionId);
        }

        public async Task<bool> IsStudentEnrolledAsync(
            string studentId,
            int occurrenceId)
        {
            return await _context.StudentEnrollments
                .AnyAsync(e =>
                    e.StudentID == studentId &&
                    e.OccurrenceID == occurrenceId);
        }

        public async Task<AttendanceRecord?> GetAttendanceRecordAsync(
            string studentId,
            int sessionId)
        {
            return await _context.AttendanceRecords
                .FirstOrDefaultAsync(a =>
                    a.StudentID == studentId &&
                    a.SessionID == sessionId);
        }

        public async Task AddAttendanceRecordAsync(AttendanceRecord record)
        {
            await _context.AttendanceRecords.AddAsync(record);
        }

        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        public async Task<List<Session>> GetStudentSessionsAsync(
            string studentId)
        {
            // Find the module occurrences the student is enrolled on.
            var enrolledOccurrenceIds = _context.StudentEnrollments
                .Where(e => e.StudentID == studentId)
                .Select(e => e.OccurrenceID);

            // Retrieve sessions belonging to those module occurrences.
            return await _context.Sessions
                .Include(s => s.ModuleOccurrence)
                    .ThenInclude(o => o.Module)
                .Where(s => enrolledOccurrenceIds.Contains(s.OccurrenceID))
                .OrderByDescending(s => s.StartTime)
                .ToListAsync();
        }


        public async Task<List<AttendanceRecord>> GetStudentAttendanceRecordsAsync(
            string studentId)
        {
            // Retrieve attendance records for the specified student,
            // restricted to module occurrences they are enrolled on.
            return await _context.AttendanceRecords
                .Include(a => a.Session)
                    .ThenInclude(s => s.ModuleOccurrence)
                        .ThenInclude(o => o.Module)
                .Where(a =>
                    a.StudentID == studentId &&
                    _context.StudentEnrollments.Any(e =>
                        e.StudentID == studentId &&
                        e.OccurrenceID == a.Session.OccurrenceID))
                .OrderByDescending(a => a.Session.StartTime)
                .ToListAsync();
        }

    }
}
