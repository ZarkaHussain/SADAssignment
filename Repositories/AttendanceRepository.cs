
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

        // UC002 - Retrieve a session by its ID.
        public async Task<Session?> GetSessionByIdAsync(int sessionId)
        {
            return await _context.Sessions
                .FirstOrDefaultAsync(s => s.SessionID == sessionId);
        }

        // UC002 - Check whether a student is enrolled on a module occurrence.
        public async Task<bool> IsStudentEnrolledAsync(
            string studentId,
            int occurrenceId)
        {
            return await _context.StudentEnrollments
                .AnyAsync(e =>
                    e.StudentID == studentId &&
                    e.OccurrenceID == occurrenceId);
        }

        // UC002 - Retrieve an existing attendance record.
        public async Task<AttendanceRecord?> GetAttendanceRecordAsync(
            string studentId,
            int sessionId)
        {
            return await _context.AttendanceRecords
                .FirstOrDefaultAsync(a =>
                    a.StudentID == studentId &&
                    a.SessionID == sessionId);
        }

        // UC002 - Add a new attendance record.
        public async Task AddAttendanceRecordAsync(AttendanceRecord record)
        {
            await _context.AttendanceRecords.AddAsync(record);
        }

        // Save changes to the database.
        public async Task SaveChangesAsync()
        {
            await _context.SaveChangesAsync();
        }

        // UC002 - Retrieve sessions for modules the student is enrolled on.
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

        // UC003 - Retrieve a student's attendance history.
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


        // UC021 - Retrieve student details for reporting.
        public async Task<ApplicationUser?> GetStudentByIdAsync(
            string studentId)
        {
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == studentId);
        }

        // UC021 - Retrieve module occurrences assigned to a Module Leader.
        public async Task<List<int>> GetModuleLeaderOccurrenceIdsAsync(
            string moduleLeaderId)
        {
            return await _context.TeachingAssignments
                .AsNoTracking()
                .Where(a => a.TutorID == moduleLeaderId)
                .Select(a => a.OccurrenceID)
                .ToListAsync();
        }


        // UC004 - Retrieve sessions for modules assigned to the Tutor.
        public async Task<List<Session>> GetTutorSessionsAsync(
            string tutorId)
        {
            // Find module occurrences assigned to this Tutor.
            var assignedOccurrenceIds = _context.TeachingAssignments
                .Where(a => a.TutorID == tutorId)
                .Select(a => a.OccurrenceID);

            // Retrieve only sessions belonging to those occurrences.
            return await _context.Sessions
                .Include(s => s.ModuleOccurrence)
                    .ThenInclude(o => o.Module)
                .Where(s => assignedOccurrenceIds.Contains(s.OccurrenceID))
                .OrderByDescending(s => s.StartTime)
                .ToListAsync();
        }

        // UC004 - Retrieve students enrolled on a module occurrence.
        public async Task<List<StudentEnrollment>> GetEnrolledStudentsAsync(
            int occurrenceId)
        {
            return await _context.StudentEnrollments
                .Include(e => e.Student)
                .Where(e => e.OccurrenceID == occurrenceId)
                .OrderBy(e => e.Student.FullName)
                .ToListAsync();
        }


        // UC004 - Check whether a Tutor is assigned to a module occurrence.
        public async Task<bool> IsTutorAssignedAsync(
            string tutorId,
            int occurrenceId)
        {
            return await _context.TeachingAssignments
                .AnyAsync(a =>
                    a.TutorID == tutorId &&
                    a.OccurrenceID == occurrenceId);
        }


        // UC005 - Retrieve an existing attendance record by its ID.
        public async Task<AttendanceRecord?> GetAttendanceRecordByIdAsync(
            int attendanceRecordId)
        {
            return await _context.AttendanceRecords
                .Include(a => a.Session)
                .FirstOrDefaultAsync(a =>
                    a.AttendanceRecordID == attendanceRecordId);
        }

        // UC005 - Add a correction to the attendance audit history.
        public async Task AddAttendanceCorrectionAsync(
            AttendanceCorrection correction)
        {
            await _context.AttendanceCorrections.AddAsync(correction);
        }


    }
}
