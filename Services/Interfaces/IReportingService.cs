
using SADAssignment.ViewModels;

namespace SADAssignment.Services.Interfaces
{
    public interface IReportingService
    {
        // UC021 - Generate an overall individual student attendance report.
        Task<IndividualStudentAttendanceReportViewModel?>
            GenerateIndividualReportAsync(
                string studentId,
                DateTime periodStart,
                DateTime periodEnd);

        // UC021 - Generate a report restricted to one module occurrence.
        Task<IndividualStudentAttendanceReportViewModel?>
            GenerateModuleReportAsync(
                string studentId,
                int occurrenceId,
                DateTime periodStart,
                DateTime periodEnd);

        // Calculate the student's overall attendance percentage.
        Task<decimal> CalculateAttendancePercentageAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd);

        // Check whether attendance meets the compliance threshold.
        Task<bool> CheckComplianceAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd);

        // Check whether the student's attendance requires escalation.
        Task<bool> CheckEscalationAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd);
    }
}
