
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services.Interfaces;
using SADAssignment.ViewModels;
using SADAssignment.Models;

namespace SADAssignment.Services
{
    public class ReportingService : IReportingService
    {
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly IAcademicDataService _academicDataService;

        public ReportingService(
            IAttendanceRepository attendanceRepository,
            IAcademicDataService academicDataService)
        {
            _attendanceRepository = attendanceRepository;
            _academicDataService = academicDataService;
        }

        // UC021 - Generate an overall individual student attendance report.
        public async Task<IndividualStudentAttendanceReportViewModel?>
            GenerateIndividualReportAsync(
                string studentId,
                DateTime periodStart,
                DateTime periodEnd)
        {
            return await GenerateReportAsync(
                studentId,
                periodStart,
                periodEnd,
                null);
        }

        // UC021 - Generate an individual report for a specific module.
        // This overload also matches the four-parameter interface signature.
        public async Task<IndividualStudentAttendanceReportViewModel?>
            GenerateIndividualReportAsync(
                string studentId,
                int occurrenceId,
                DateTime periodStart,
                DateTime periodEnd)
        {
            return await GenerateModuleReportAsync(
                studentId,
                occurrenceId,
                periodStart,
                periodEnd);
        }

        // UC021 - Generate a module-specific report.
        // Controller authorisation must verify the Module Leader's assignment.
        public async Task<IndividualStudentAttendanceReportViewModel?>
            GenerateModuleReportAsync(
                string studentId,
                int occurrenceId,
                DateTime periodStart,
                DateTime periodEnd)
        {
            ValidateReportParameters(
                studentId,
                periodStart,
                periodEnd);

            if (occurrenceId <= 0)
            {
                throw new ArgumentException(
                    "A valid module occurrence ID is required.");
            }

            // Confirm that the student belongs to the selected module.
            bool isEnrolled = await _attendanceRepository
                .IsStudentEnrolledAsync(studentId, occurrenceId);

            if (!isEnrolled)
            {
                return null;
            }

            return await GenerateReportAsync(
                studentId,
                periodStart,
                periodEnd,
                occurrenceId);
        }

        // Shared reporting logic.
        // If occurrenceId is null, all enrolled modules are included.
        // Otherwise, only the selected module occurrence is included.
        private async Task<IndividualStudentAttendanceReportViewModel?>
            GenerateReportAsync(
                string studentId,
                DateTime periodStart,
                DateTime periodEnd,
                int? occurrenceId)
        {
            ValidateReportParameters(
                studentId,
                periodStart,
                periodEnd);

            var student = await _attendanceRepository
                .GetStudentByIdAsync(studentId);

            if (student == null || !student.IsActive)
            {
                return null;
            }

            var completedSessions = await GetCompletedSessionsAsync(
                studentId,
                periodStart,
                periodEnd,
                occurrenceId);

            if (completedSessions.Count == 0)
            {
                return null;
            }

            var attendanceBySession =
                await GetAttendanceBySessionAsync(studentId);

            int attendedSessions = 0;
            int absentSessions = 0;
            int authorisedAbsences = 0;
            int lateArrivals = 0;
            int earlyDepartures = 0;

            foreach (var session in completedSessions)
            {
                if (!attendanceBySession.TryGetValue(
                    session.SessionID, out var status))
                {
                    // BR17 - Unrecorded completed sessions count as absent.
                    absentSessions++;
                    continue;
                }

                switch (status)
                {
                    case AttendanceStatus.Present:
                        attendedSessions++;
                        break;

                    case AttendanceStatus.LateArrival:
                        attendedSessions++;
                        lateArrivals++;
                        break;

                    case AttendanceStatus.LeftEarly:
                        attendedSessions++;
                        earlyDepartures++;
                        break;

                    case AttendanceStatus.AuthorisedAbsence:
                        authorisedAbsences++;
                        break;

                    case AttendanceStatus.Absent:
                    case AttendanceStatus.NotRecorded:
                        absentSessions++;
                        break;
                }
            }

            // BR17-BR20 - Authorised absences are excluded.
            int eligibleSessions =
                completedSessions.Count - authorisedAbsences;

            if (eligibleSessions == 0)
            {
                return null;
            }

            decimal attendancePercentage = Math.Round(
                (decimal)attendedSessions / eligibleSessions * 100m,
                1);

            // BR14 - Attendance of 75% or above is compliant.
            bool isCompliant = attendancePercentage >= 75m;

            bool isEscalated = HasEscalation(
                completedSessions,
                attendanceBySession);

            int consecutiveWeeksWithoutEngagement =
                CountConsecutiveWeeksWithoutEngagement(
                    completedSessions,
                    attendanceBySession);

            var moduleNames = completedSessions
                .Select(s => s.ModuleOccurrence.Module.ModuleName)
                .Distinct()
                .ToList();

            string moduleName = moduleNames.Count == 1
                ? moduleNames[0]
                : "All enrolled modules";

            return new IndividualStudentAttendanceReportViewModel
            {
                StudentID = student.Id,
                StudentName = student.FullName,
                ModuleName = moduleName,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                TotalSessions = completedSessions.Count,
                AttendedSessions = attendedSessions,
                AbsentSessions = absentSessions,
                AuthorisedAbsences = authorisedAbsences,
                LateArrivals = lateArrivals,
                EarlyDepartures = earlyDepartures,
                AttendancePercentage = attendancePercentage,
                IsCompliant = isCompliant,
                IsEscalated = isEscalated,
                ConsecutiveWeeksWithoutEngagement =
                    consecutiveWeeksWithoutEngagement
            };
        }

        // Retrieve completed sessions in the selected reporting period.
        private async Task<List<Session>> GetCompletedSessionsAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd,
            int? occurrenceId = null)
        {
            var sessions = await _attendanceRepository
                .GetStudentSessionsAsync(studentId);

            return sessions
                .Where(s =>
                    s.StartTime >= periodStart.Date &&
                    s.StartTime < periodEnd.Date.AddDays(1) &&
                    s.EndTime <= DateTime.Now &&
                    (!occurrenceId.HasValue ||
                     s.OccurrenceID == occurrenceId.Value))
                .ToList();
        }

        // Retrieve attendance records for the selected student.
        private async Task<Dictionary<int, AttendanceStatus>>
            GetAttendanceBySessionAsync(string studentId)
        {
            var records = await _attendanceRepository
                .GetStudentAttendanceRecordsAsync(studentId);

            return records.ToDictionary(
                r => r.SessionID,
                r => r.Status);
        }

        // Calculate the overall attendance percentage.
        public async Task<decimal> CalculateAttendancePercentageAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd)
        {
            ValidateReportParameters(
                studentId,
                periodStart,
                periodEnd);

            var completedSessions = await GetCompletedSessionsAsync(
                studentId,
                periodStart,
                periodEnd);

            var attendanceBySession =
                await GetAttendanceBySessionAsync(studentId);

            int attended = 0;
            int authorisedAbsences = 0;

            foreach (var session in completedSessions)
            {
                if (!attendanceBySession.TryGetValue(
                    session.SessionID, out var status))
                {
                    continue;
                }

                if (status == AttendanceStatus.Present ||
                    status == AttendanceStatus.LateArrival ||
                    status == AttendanceStatus.LeftEarly)
                {
                    attended++;
                }
                else if (status == AttendanceStatus.AuthorisedAbsence)
                {
                    authorisedAbsences++;
                }
            }

            int eligibleSessions =
                completedSessions.Count - authorisedAbsences;

            if (eligibleSessions == 0)
            {
                return 0m;
            }

            return Math.Round(
                (decimal)attended / eligibleSessions * 100m,
                1);
        }

        // Check compliance using the 75% attendance threshold.
        public async Task<bool> CheckComplianceAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd)
        {
            decimal attendancePercentage =
                await CalculateAttendancePercentageAsync(
                    studentId,
                    periodStart,
                    periodEnd);

            return attendancePercentage >= 75m;
        }

        // Check whether an overall student report requires escalation.
        public async Task<bool> CheckEscalationAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd)
        {
            ValidateReportParameters(
                studentId,
                periodStart,
                periodEnd);

            var completedSessions = await GetCompletedSessionsAsync(
                studentId,
                periodStart,
                periodEnd);

            var attendanceBySession =
                await GetAttendanceBySessionAsync(studentId);

            return HasEscalation(
                completedSessions,
                attendanceBySession);
        }

        // Escalation occurs after two consecutive completed teaching
        // weeks without recorded student engagement.
        private static bool HasEscalation(
            List<Session> completedSessions,
            Dictionary<int, AttendanceStatus> attendanceBySession)
        {
            var teachingWeeks = GetTeachingWeeks(completedSessions);

            int consecutiveWeeksWithoutEngagement = 0;
            DateTime? previousWeek = null;

            foreach (var week in teachingWeeks)
            {
                // Ignore the current incomplete teaching week.
                if (week.Key.AddDays(7) > DateTime.Today)
                {
                    continue;
                }

                if (previousWeek.HasValue &&
                    (week.Key - previousWeek.Value).TotalDays != 7)
                {
                    consecutiveWeeksWithoutEngagement = 0;
                }

                bool hasEngagement = WeekHasEngagement(
                    week,
                    attendanceBySession);

                if (hasEngagement)
                {
                    consecutiveWeeksWithoutEngagement = 0;
                }
                else
                {
                    consecutiveWeeksWithoutEngagement++;
                }

                if (consecutiveWeeksWithoutEngagement >= 2)
                {
                    return true;
                }

                previousWeek = week.Key;
            }

            return false;
        }

        // Calculate consecutive completed teaching weeks
        // without student engagement.
        private static int CountConsecutiveWeeksWithoutEngagement(
            List<Session> completedSessions,
            Dictionary<int, AttendanceStatus> attendanceBySession)
        {
            var teachingWeeks = GetTeachingWeeks(completedSessions);

            int consecutiveWeeks = 0;
            DateTime? previousWeek = null;

            foreach (var week in teachingWeeks)
            {
                if (week.Key.AddDays(7) > DateTime.Today)
                {
                    continue;
                }

                if (previousWeek.HasValue &&
                    (week.Key - previousWeek.Value).TotalDays != 7)
                {
                    consecutiveWeeks = 0;
                }

                bool hasEngagement = WeekHasEngagement(
                    week,
                    attendanceBySession);

                if (hasEngagement)
                {
                    consecutiveWeeks = 0;
                }
                else
                {
                    consecutiveWeeks++;
                }

                previousWeek = week.Key;
            }

            return consecutiveWeeks;
        }

        // Group sessions by teaching week, beginning on Monday.
        private static List<IGrouping<DateTime, Session>> GetTeachingWeeks(
            List<Session> completedSessions)
        {
            return completedSessions
                .GroupBy(s =>
                    s.StartTime.Date.AddDays(
                        -((int)s.StartTime.DayOfWeek + 6) % 7))
                .OrderBy(g => g.Key)
                .ToList();
        }

        // Determine whether a student attended at least one
        // session during a teaching week.
        private static bool WeekHasEngagement(
            IGrouping<DateTime, Session> week,
            Dictionary<int, AttendanceStatus> attendanceBySession)
        {
            return week.Any(session =>
            {
                if (!attendanceBySession.TryGetValue(
                    session.SessionID, out var status))
                {
                    return false;
                }

                return status == AttendanceStatus.Present ||
                       status == AttendanceStatus.LateArrival ||
                       status == AttendanceStatus.LeftEarly;
            });
        }

        // Validate parameters shared by the reporting methods.
        private static void ValidateReportParameters(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd)
        {
            if (string.IsNullOrWhiteSpace(studentId))
            {
                throw new ArgumentException(
                    "A student ID must be provided.");
            }

            if (periodStart > periodEnd)
            {
                throw new ArgumentException(
                    "The reporting start date must not be after the end date.");
            }
        }
    }
}
