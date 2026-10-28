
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

        public async Task<IndividualStudentAttendanceReportViewModel?>
            GenerateIndividualReportAsync(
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

            // Retrieve the student.
            var student = await _attendanceRepository
                .GetStudentByIdAsync(studentId);

            if (student == null || !student.IsActive)
            {
                return null;
            }

            // Retrieve sessions and attendance records.
            var sessions = await _attendanceRepository
                .GetStudentSessionsAsync(studentId);

            var records = await _attendanceRepository
                .GetStudentAttendanceRecordsAsync(studentId);

            // Include only completed sessions in the reporting period.
            var completedSessions = sessions
                .Where(s =>
                    s.StartTime >= periodStart.Date &&
                    s.StartTime < periodEnd.Date.AddDays(1) &&
                    s.EndTime <= DateTime.Now)
                .ToList();

            if (completedSessions.Count == 0)
            {
                return null;
            }
             // Identify the modules included in this report.
            var moduleNames = completedSessions
                .Select(s => s.ModuleOccurrence.Module.ModuleName)
                .Distinct()
                .ToList();

string moduleName = moduleNames.Count == 1
    ? moduleNames[0]
    : "All enrolled modules";

            var attendanceBySession = records
                .ToDictionary(r => r.SessionID, r => r.Status);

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
                    // BR17: Unrecorded completed sessions count as absent.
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

            // Authorised absences are excluded from the calculation.
            int eligibleSessions =
                completedSessions.Count - authorisedAbsences;

            if (eligibleSessions == 0)
            {
                return null;
            }

            decimal attendancePercentage =
                await CalculateAttendancePercentageAsync(
                    studentId,
                    periodStart,
                    periodEnd);

            bool isCompliant =
                await CheckComplianceAsync(
                    studentId,
                    periodStart,
                    periodEnd);

            bool isEscalated =
                await CheckEscalationAsync(
                    studentId,
                    periodStart,
                    periodEnd);
            int consecutiveWeeksWithoutEngagement =
                await GetConsecutiveWeeksWithoutEngagementAsync(
                    studentId,
                    periodStart,
                    periodEnd);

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
                ConsecutiveWeeksWithoutEngagement = consecutiveWeeksWithoutEngagement
            };
        }

        public async Task<decimal> CalculateAttendancePercentageAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd)
        {
            if (periodStart > periodEnd)
            {
                throw new ArgumentException(
                    "The reporting start date must not be after the end date.");
            }

            var sessions = await _attendanceRepository
                .GetStudentSessionsAsync(studentId);

            var records = await _attendanceRepository
                .GetStudentAttendanceRecordsAsync(studentId);

            // Include only completed sessions in the reporting period.
            var completedSessions = sessions
                .Where(s =>
                    s.StartTime >= periodStart.Date &&
                    s.StartTime < periodEnd.Date.AddDays(1) &&
                    s.EndTime <= DateTime.Now)
                .ToList();

            var attendanceBySession = records
                .ToDictionary(r => r.SessionID, r => r.Status);

            int attended = 0;
            int authorisedAbsences = 0;

            foreach (var session in completedSessions)
            {
                if (!attendanceBySession.TryGetValue(
                    session.SessionID, out var status))
                {
                    // Unrecorded sessions count against attendance.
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

            // BR17-BR20: Authorised absences are excluded.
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

            // BR14: Attendance of 75% or above is compliant.
            return attendancePercentage >= 75m;
        }
private async Task<int> GetConsecutiveWeeksWithoutEngagementAsync(
    string studentId,
    DateTime periodStart,
    DateTime periodEnd)
{
    var sessions = await _attendanceRepository
        .GetStudentSessionsAsync(studentId);

    var records = await _attendanceRepository
        .GetStudentAttendanceRecordsAsync(studentId);

    var attendanceBySession = records
        .ToDictionary(r => r.SessionID, r => r.Status);

    var completedSessions = sessions
        .Where(s =>
            s.StartTime >= periodStart.Date &&
            s.StartTime < periodEnd.Date.AddDays(1) &&
            s.EndTime <= DateTime.Now)
        .ToList();

    var teachingWeeks = completedSessions
        .GroupBy(s =>
            s.StartTime.Date.AddDays(
                -((int)s.StartTime.DayOfWeek + 6) % 7))
        .OrderBy(g => g.Key)
        .ToList();

    int consecutiveWeeks = 0;
    DateTime? previousWeek = null;

    foreach (var week in teachingWeeks)
    {
        // Ignore the current incomplete teaching week.
        if (week.Key.AddDays(7) > DateTime.Today)
        {
            continue;
        }

        // A gap between teaching weeks resets the count.
        if (previousWeek.HasValue &&
            (week.Key - previousWeek.Value).TotalDays != 7)
        {
            consecutiveWeeks = 0;
        }

        bool hasEngagement = week.Any(session =>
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
        public async Task<bool> CheckEscalationAsync(
            string studentId,
            DateTime periodStart,
            DateTime periodEnd)
        {
            if (periodStart > periodEnd)
            {
                throw new ArgumentException(
                    "The reporting start date must not be after the end date.");
            }

            var sessions = await _attendanceRepository
                .GetStudentSessionsAsync(studentId);

            var records = await _attendanceRepository
                .GetStudentAttendanceRecordsAsync(studentId);

            var attendanceBySession = records
                .ToDictionary(r => r.SessionID, r => r.Status);

            // Only consider sessions that have already finished.
            var completedSessions = sessions
                .Where(s =>
                    s.StartTime >= periodStart.Date &&
                    s.StartTime < periodEnd.Date.AddDays(1) &&
                    s.EndTime <= DateTime.Now)
                .ToList();

            // Group sessions into teaching weeks starting on Monday.
            var teachingWeeks = completedSessions
                .GroupBy(s =>
                    s.StartTime.Date.AddDays(
                        -((int)s.StartTime.DayOfWeek + 6) % 7))
                .OrderBy(g => g.Key)
                .ToList();

            int consecutiveWeeksWithoutEngagement = 0;
            DateTime? previousWeek = null;

            foreach (var week in teachingWeeks)
            {
                // Ignore the current week until it is complete.
                if (week.Key.AddDays(7) > DateTime.Today)
                {
                    continue;
                }

                // A gap between teaching weeks breaks the sequence.
                if (previousWeek.HasValue &&
                    (week.Key - previousWeek.Value).TotalDays != 7)
                {
                    consecutiveWeeksWithoutEngagement = 0;
                }

                bool hasEngagement = week.Any(session =>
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
    }
}
