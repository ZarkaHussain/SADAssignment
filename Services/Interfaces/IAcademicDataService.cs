
using SADAssignment.Models;

namespace SADAssignment.Services.Interfaces
{
    public interface IAcademicDataService
    {
        Task<List<Module>> GetStudentModulesAsync(
            string studentId);

        Task<Session?> GetSessionDetailsAsync(
            int sessionId);

        Task<List<Session>> GetTutorSessionsAsync(
            string tutorId);
    }
}
