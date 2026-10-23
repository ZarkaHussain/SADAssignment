
using SADAssignment.ViewModels;

namespace SADAssignment.Services.Interfaces
{
    public interface IAttendanceService
    {
        Task<(bool Success, string Message)> RegisterAttendanceAsync(
            string studentId,
            int sessionId);

        Task<List<StudentSessionViewModel>> GetStudentSessionsAsync(
            string studentId);
        

        Task<List<ModuleAttendanceViewModel>> GetStudentModuleAttendanceAsync(
        string studentId);

    }
}
