
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services.Interfaces;

namespace SADAssignment.Services
{
    public class AcademicDataService : IAcademicDataService
    {
        private readonly IAttendanceRepository _attendanceRepository;

        public AcademicDataService(
            IAttendanceRepository attendanceRepository)
        {
            _attendanceRepository = attendanceRepository;
        }

        public async Task<List<Module>> GetStudentModulesAsync(
            string studentId)
        {
            var sessions = await _attendanceRepository
                .GetStudentSessionsAsync(studentId);

            return sessions
                .Select(s => s.ModuleOccurrence.Module)
                .GroupBy(m => m.ModuleID)
                .Select(g => g.First())
                .ToList();
        }

        public async Task<Session?> GetSessionDetailsAsync(
            int sessionId)
        {
            return await _attendanceRepository
                .GetSessionByIdAsync(sessionId);
        }

        public async Task<List<Session>> GetTutorSessionsAsync(
            string tutorId)
        {
            return await _attendanceRepository
                .GetTutorSessionsAsync(tutorId);
        }
    }
}
