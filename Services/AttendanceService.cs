
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services.Interfaces;
using SADAssignment.ViewModels;

namespace SADAssignment.Services
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IAttendanceRepository _attendanceRepository;

        public AttendanceService(
            IAttendanceRepository attendanceRepository)
        {
            _attendanceRepository = attendanceRepository;
        }

        public async Task<(bool Success, string Message)> RegisterAttendanceAsync(
            string studentId,
            int sessionId)
        {
            // Check that the session exists.
            var session = await _attendanceRepository
                .GetSessionByIdAsync(sessionId);

            if (session == null)
            {
                return (false, "Session not found.");
            }

            // Check that the student is enrolled on the module occurrence.
            bool isEnrolled = await _attendanceRepository
                .IsStudentEnrolledAsync(studentId, session.OccurrenceID);

            if (!isEnrolled)
            {
                return (false, "You are not enrolled on this module.");
            }

            // Attendance can only be registered while the session is in progress.
            var now = DateTime.Now;

            if (now < session.StartTime || now > session.EndTime)
            {
                return (false, "Attendance registration is only available while the session is in progress.");
            }

            // Prevent duplicate attendance registration.
            var existingRecord = await _attendanceRepository
                .GetAttendanceRecordAsync(studentId, sessionId);

            if (existingRecord != null)
            {
                return (false, "Attendance has already been recorded for this session.");
            }

            // Create a new attendance record.
            var attendanceRecord = new AttendanceRecord
            {
                StudentID = studentId,
                SessionID = sessionId,
                Status = AttendanceStatus.Present,
                RecordedAt = now,
                RecordedByUserID = studentId
            };

            await _attendanceRepository
                .AddAttendanceRecordAsync(attendanceRecord);

            await _attendanceRepository.SaveChangesAsync();

            return (true, "Your attendance has been registered successfully.");
        }


public async Task<List<StudentSessionViewModel>> GetStudentSessionsAsync(
    string studentId)
{
    // Retrieve sessions for the student's enrolled modules.
    var sessions = await _attendanceRepository
        .GetStudentSessionsAsync(studentId);

    var now = DateTime.Now;
    var studentSessions = new List<StudentSessionViewModel>();

    foreach (var session in sessions)
    {
        // Check whether attendance already exists.
        var existingRecord = await _attendanceRepository
            .GetAttendanceRecordAsync(studentId, session.SessionID);

        studentSessions.Add(new StudentSessionViewModel
        {
            SessionID = session.SessionID,
            ModuleCode = session.ModuleOccurrence.Module.ModuleCode,
            ModuleName = session.ModuleOccurrence.Module.ModuleName,
            SessionType = session.SessionType,
            StartTime = session.StartTime,
            EndTime = session.EndTime,
            Location = session.Location,
            IsInProgress = now >= session.StartTime &&
                           now <= session.EndTime,
            HasRegistered = existingRecord != null
        });
    }


    return studentSessions;
}

// UC003 - Retrieve module attendance summaries and history.
public async Task<List<ModuleAttendanceViewModel>> GetStudentModuleAttendanceAsync(
    string studentId)
{
    var sessions = await _attendanceRepository
        .GetStudentSessionsAsync(studentId);


var attendanceRecords = await _attendanceRepository
    .GetStudentAttendanceRecordsAsync(studentId);


var now = DateTime.Now;

    var moduleSummaries = new List<ModuleAttendanceViewModel>();

    // Keep different module occurrences separate.
    var moduleGroups = sessions.GroupBy(s => s.OccurrenceID);

    foreach (var group in moduleGroups)
    {
        var module = group.First().ModuleOccurrence.Module;

        var summary = new ModuleAttendanceViewModel
        {
            ModuleCode = module.ModuleCode,
            ModuleName = module.ModuleName
        };

        foreach (var session in group.OrderByDescending(s => s.StartTime))
        {
            var record = attendanceRecords.FirstOrDefault(a =>
                a.SessionID == session.SessionID);

            var status = record?.Status ?? AttendanceStatus.NotRecorded;

            summary.AttendanceHistory.Add(new AttendanceHistoryViewModel
            {
                SessionID = session.SessionID,
                ModuleCode = module.ModuleCode,
                ModuleName = module.ModuleName,
                SessionType = session.SessionType,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                Status = status
            });

            // Only completed sessions contribute to totals.
            if (session.EndTime > now)
            {
                continue;
            }

            summary.TotalSessions++;

            switch (status)
            {
                case AttendanceStatus.Present:
                case AttendanceStatus.LateArrival:
                case AttendanceStatus.LeftEarly:
                    summary.AttendedSessions++;
                    break;

                case AttendanceStatus.AuthorisedAbsence:
                    summary.AuthorisedAbsences++;
                    break;

                case AttendanceStatus.Absent:
                    summary.AbsentSessions++;
                    break;

                case AttendanceStatus.NotRecorded:
                    summary.NotRecordedSessions++;
                    break;
            }
        }

        // Exclude authorised absences and unfinalised records.
        int eligibleSessions = summary.TotalSessions
            - summary.AuthorisedAbsences
            - summary.NotRecordedSessions;

        summary.AttendancePercentage = eligibleSessions > 0
            ? Math.Round(
                (double)summary.AttendedSessions / eligibleSessions * 100,
                1)
            : 0;

        moduleSummaries.Add(summary);
    }

    return moduleSummaries;
}

    }
}
