
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services.Interfaces;
using SADAssignment.ViewModels;

namespace SADAssignment.Services
{
    public class AttendanceService : IAttendanceService
    {


private readonly IAttendanceRepository _attendanceRepository;
private readonly AttendanceCodeService _attendanceCodeService;
private readonly AttendanceAttemptLimiter _attemptLimiter;

public AttendanceService(
    IAttendanceRepository attendanceRepository,
    AttendanceCodeService attendanceCodeService,
    AttendanceAttemptLimiter? attemptLimiter = null)
{
    _attendanceRepository = attendanceRepository;
    _attendanceCodeService = attendanceCodeService;

    _attemptLimiter = attemptLimiter ??
        new AttendanceAttemptLimiter(
            new Microsoft.Extensions.Caching.Memory.MemoryCache(
                new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions()));
}



        // UC002 - Student registers attendance.

public async Task<(bool Success, string Message)> RegisterAttendanceAsync(
    string studentId,
    int sessionId,
    string attendanceCode)
{
    // Check that the session exists.
    var session = await _attendanceRepository
        .GetSessionByIdAsync(sessionId);

    if (session == null)
    {
        return (false, "Session not found.");
    }

    // Confirm the student is enrolled.
    bool isEnrolled = await _attendanceRepository
        .IsStudentEnrolledAsync(studentId, session.OccurrenceID);

    if (!isEnrolled)
    {
        return (false, "You are not enrolled on this module.");
    }

    var now = DateTime.Now;

    // Registration is only available during the session.
    if (now < session.StartTime || now >= session.EndTime)
    {
        return (false,
            "Attendance registration is only available while the session is in progress.");
    }

    // Tutor must have opened registration.
    if (!session.IsRegistrationOpen ||
        string.IsNullOrEmpty(session.AttendanceCodeSecret))
    {
        return (false,
            "Your tutor has not opened attendance registration.");
    }

    // Prevent duplicate attendance records.
    var existingRecord = await _attendanceRepository
        .GetAttendanceRecordAsync(studentId, sessionId);

    if (existingRecord != null)
    {
        return (false,
            "Attendance has already been recorded for this session.");
    }

    // Check whether the student is temporarily locked out.
    if (_attemptLimiter.IsLockedOut(
        studentId,
        sessionId,
        out int remainingSeconds))
    {
        int remainingMinutes =
            (int)Math.Ceiling(remainingSeconds / 60.0);

        return (false,
            $"Too many incorrect attempts. Please try again in {remainingMinutes} minute(s).");
    }

    // Validate the rotating six-digit attendance code.
    if (string.IsNullOrWhiteSpace(attendanceCode) ||
        !_attendanceCodeService.ValidateCode(
            session.AttendanceCodeSecret,
            attendanceCode))
    {
        // Count an incorrect or expired code as a failed attempt.
        int attemptsRemaining =
            _attemptLimiter.RecordFailedAttempt(studentId, sessionId);

        if (attemptsRemaining == 0)
        {
            return (false,
                "Too many incorrect attendance codes. Registration has been temporarily locked for 5 minutes.");
        }

        return (false,
            $"Invalid or expired attendance code. You have {attemptsRemaining} attempt(s) remaining.");
    }

    // Determine whether the student is on time or late.
    var lateThreshold = session.StartTime.AddMinutes(10);

    AttendanceStatus status = now > lateThreshold
        ? AttendanceStatus.LateArrival
        : AttendanceStatus.Present;

    // Save the student's attendance.
    var attendanceRecord = new AttendanceRecord
    {
        StudentID = studentId,
        SessionID = sessionId,
        Status = status,
        RecordedAt = now,
        RecordedByUserID = studentId
    };

    await _attendanceRepository
        .AddAttendanceRecordAsync(attendanceRecord);

    await _attendanceRepository.SaveChangesAsync();

    // Clear failed attempts after successful registration.
    _attemptLimiter.ResetAttempts(studentId, sessionId);

    string message = status == AttendanceStatus.LateArrival
        ? "Your attendance has been recorded as Late Arrival."
        : "Your attendance has been recorded as Present.";

    return (true, message);
}

// UC002 - Student registers attendance using a rotating code.


        // UC002 - Retrieve sessions for enrolled students.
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
                                now < session.EndTime,

                    HasRegistered = existingRecord != null,

                    // Pass the student's actual attendance status to the view.
                    AttendanceStatus = existingRecord?.Status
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

                    // Completed sessions must display Absent rather than Not Recorded.
                    if (session.EndTime <= now && status == AttendanceStatus.NotRecorded)
                    {
                        status = AttendanceStatus.Absent;
                    }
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

                // BR17-BR20: Completed sessions without an attendance record
                // count as non-attendance. Authorised absences are excluded.
                int eligibleSessions = summary.TotalSessions
                - summary.AuthorisedAbsences;

                summary.AttendancePercentage = eligibleSessions > 0
                    ? Math.Round(
                        (double)summary.AttendedSessions / eligibleSessions * 100,
                        1)
                    : 0;

                moduleSummaries.Add(summary);
            }

            return moduleSummaries;
        }

        // UC004 - Retrieve teaching sessions assigned to a Tutor.
        public async Task<List<TutorSessionViewModel>> GetTutorSessionsAsync(
            string tutorId)
        {
            // Retrieve the Tutor's assigned sessions from the repository.
            var sessions = await _attendanceRepository
                .GetTutorSessionsAsync(tutorId);

            // Convert session entities into ViewModels.
            return sessions.Select(session => new TutorSessionViewModel
            {
                SessionID = session.SessionID,
                ModuleCode = session.ModuleOccurrence.Module.ModuleCode,
                ModuleName = session.ModuleOccurrence.Module.ModuleName,
                SessionType = session.SessionType,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                Location = session.Location
            }).ToList();
        }

        // UC004 - Retrieve a selected session and its enrolled students.
        public async Task<TutorAttendanceSessionViewModel?>
            GetTutorAttendanceSessionAsync(
                string tutorId,
                int sessionId)
        {
            // Retrieve only sessions assigned to the logged-in Tutor.
            var tutorSessions = await _attendanceRepository
                .GetTutorSessionsAsync(tutorId);

            // Check whether the selected session belongs to this Tutor.
            var session = tutorSessions.FirstOrDefault(s =>
                s.SessionID == sessionId);

            if (session == null)
            {
                // Prevent access to sessions not assigned to this Tutor.
                return null;
            }

            // Retrieve students enrolled on the session's module occurrence.
            var enrollments = await _attendanceRepository
                .GetEnrolledStudentsAsync(session.OccurrenceID);

            var students = new List<EnrolledStudentViewModel>();

            foreach (var enrollment in enrollments)
            {
                // Retrieve any existing attendance record.
                var attendanceRecord = await _attendanceRepository
                    .GetAttendanceRecordAsync(
                        enrollment.StudentID,
                        sessionId);


                students.Add(new EnrolledStudentViewModel
                {
                    StudentID = enrollment.StudentID,
                    StudentName = enrollment.Student.FullName,
                    Email = enrollment.Student.Email ?? string.Empty,
                    Status = attendanceRecord?.Status
                        ?? AttendanceStatus.NotRecorded,
                    HasAttendanceRecord = attendanceRecord != null,

                    // UC005 - Pass the existing attendance record ID to the view.
                    AttendanceRecordID = attendanceRecord?.AttendanceRecordID
                });

            }

            // Return the session details and enrolled students.
            return new TutorAttendanceSessionViewModel
            {
                SessionID = session.SessionID,
                ModuleCode = session.ModuleOccurrence.Module.ModuleCode,
                ModuleName = session.ModuleOccurrence.Module.ModuleName,
                SessionType = session.SessionType,
                StartTime = session.StartTime,
                EndTime = session.EndTime,
                Location = session.Location,
                Students = students
            };
        }

        // UC004 - Tutor manually records a student's attendance.
        public async Task<(bool Success, string Message)> RecordTutorAttendanceAsync(
            string tutorId,
            string studentId,
            int sessionId,
            AttendanceStatus status)
        {
            // Check that the session exists.
            var session = await _attendanceRepository
                .GetSessionByIdAsync(sessionId);

            if (session == null)
            {
                return (false, "Session not found.");
            }

            // Check that the Tutor is assigned to this module occurrence.
            bool isAssigned = await _attendanceRepository
                .IsTutorAssignedAsync(tutorId, session.OccurrenceID);

            if (!isAssigned)
            {
                return (false, "You are not authorised to record attendance for this session.");
            }

            // Check that the student is enrolled on this module occurrence.
            bool isEnrolled = await _attendanceRepository
                .IsStudentEnrolledAsync(studentId, session.OccurrenceID);

            if (!isEnrolled)
            {
                return (false, "The student is not enrolled on this module.");
            }

            // Only allow valid attendance statuses for manual recording.
            bool isValidStatus = status == AttendanceStatus.Present ||
                                 status == AttendanceStatus.Absent ||
                                 status == AttendanceStatus.AuthorisedAbsence ||
                                 status == AttendanceStatus.LateArrival ||
                                 status == AttendanceStatus.LeftEarly;

            if (!isValidStatus)
            {
                return (false, "Please select a valid attendance status.");
            }

            // Prevent existing records from being overwritten through UC004.
            var existingRecord = await _attendanceRepository
                .GetAttendanceRecordAsync(studentId, sessionId);

            if (existingRecord != null)
            {
                return (false, "Attendance has already been recorded. Use the correction process to make changes.");
            }

            // Create a new attendance record.
            var attendanceRecord = new AttendanceRecord
            {
                StudentID = studentId,
                SessionID = sessionId,
                Status = status,
                RecordedAt = DateTime.Now,
                RecordedByUserID = tutorId
            };

            await _attendanceRepository
                .AddAttendanceRecordAsync(attendanceRecord);

            await _attendanceRepository.SaveChangesAsync();

            return (true, "Student attendance recorded successfully.");
        }


        // UC005 - Tutor corrects an existing attendance record.
        public async Task<(bool Success, string Message)> CorrectTutorAttendanceAsync(
            string tutorId,
            int attendanceRecordId,
            AttendanceStatus newStatus,
            string reason)
        {
            // Check that the attendance record exists.
            var attendanceRecord = await _attendanceRepository
                .GetAttendanceRecordByIdAsync(attendanceRecordId);

            if (attendanceRecord == null)
            {
                return (false, "Attendance record not found.");
            }

            // Check that the Tutor is assigned to the relevant module.
            bool isAssigned = await _attendanceRepository
                .IsTutorAssignedAsync(
                    tutorId,
                    attendanceRecord.Session.OccurrenceID);

            if (!isAssigned)
            {
                return (false, "You are not authorised to correct attendance for this session.");
            }

            // Confirm that the student is enrolled on the module.
            bool isEnrolled = await _attendanceRepository
                .IsStudentEnrolledAsync(
                    attendanceRecord.StudentID,
                    attendanceRecord.Session.OccurrenceID);

            if (!isEnrolled)
            {
                return (false, "The student is not enrolled on this module.");
            }

            // Only allow valid attendance statuses.
            bool isValidStatus =
                newStatus == AttendanceStatus.Present ||
                newStatus == AttendanceStatus.Absent ||
                newStatus == AttendanceStatus.AuthorisedAbsence ||
                newStatus == AttendanceStatus.LateArrival ||
                newStatus == AttendanceStatus.LeftEarly;

            if (!isValidStatus)
            {
                return (false, "Please select a valid attendance status.");
            }

            // A correction must include a meaningful reason.
            if (string.IsNullOrWhiteSpace(reason))
            {
                return (false, "Please provide a reason for the correction.");
            }

            reason = reason.Trim();

            // Prevent corrections that do not change the attendance status.
            if (attendanceRecord.Status == newStatus)
            {
                return (false, "The new attendance status must be different from the existing status.");
            }

            // Preserve the original status for the audit history.
            var previousStatus = attendanceRecord.Status;

            // Create the correction audit record.
            var correction = new AttendanceCorrection
            {
                AttendanceRecordID = attendanceRecord.AttendanceRecordID,
                PreviousStatus = previousStatus,
                NewStatus = newStatus,
                Reason = reason,
                CorrectedByUserID = tutorId,
                CorrectedAt = DateTime.Now
            };

            // Update the current attendance status.
            attendanceRecord.Status = newStatus;

            // Add the correction to the audit history.
            await _attendanceRepository
                .AddAttendanceCorrectionAsync(correction);

            // Save the updated attendance and correction together.
            await _attendanceRepository.SaveChangesAsync();

            return (true, "Student attendance corrected successfully.");
        }


        // Tutor opens attendance registration for their session.
        public async Task<(bool Success, string Message)>
            OpenRegistrationAsync(string tutorId, int sessionId)
        {
            var session = await _attendanceRepository
                .GetSessionByIdAsync(sessionId);

            if (session == null)
                return (false, "Session not found.");

            bool isAssigned = await _attendanceRepository
                .IsTutorAssignedAsync(tutorId, session.OccurrenceID);

            if (!isAssigned)
                return (false, "You are not authorised for this session.");

            var now = DateTime.Now;

            if (now < session.StartTime || now >= session.EndTime)
                return (false, "The session is not currently in progress.");

            if (session.IsRegistrationOpen)
                return (false, "Registration is already open.");

            session.AttendanceCodeSecret =
                _attendanceCodeService.GenerateSecret();

            session.IsRegistrationOpen = true;

            await _attendanceRepository.SaveChangesAsync();

            return (true, "Attendance registration is now open.");
        }

        // Tutor closes registration and invalidates the codes.
        public async Task<(bool Success, string Message)>
            CloseRegistrationAsync(string tutorId, int sessionId)
        {
            var session = await _attendanceRepository
                .GetSessionByIdAsync(sessionId);

            if (session == null)
                return (false, "Session not found.");

            bool isAssigned = await _attendanceRepository
                .IsTutorAssignedAsync(tutorId, session.OccurrenceID);

            if (!isAssigned)
                return (false, "You are not authorised for this session.");

            if (!session.IsRegistrationOpen)
                return (false, "Registration is already closed.");

            session.IsRegistrationOpen = false;
            session.AttendanceCodeSecret = null;

            await _attendanceRepository.SaveChangesAsync();

            return (true, "Attendance registration is now closed.");
        }
        

        // Retrieve the rotating attendance code for an authorised tutor.
        public async Task<(bool IsOpen, string? Code)>
            GetRegistrationCodeAsync(string tutorId, int sessionId)
        {
            var session = await _attendanceRepository
                .GetSessionByIdAsync(sessionId);

            if (session == null)
            {
                return (false, null);
            }

            // Check that the tutor is assigned to this session.
            bool isAssigned = await _attendanceRepository
                .IsTutorAssignedAsync(tutorId, session.OccurrenceID);

            if (!isAssigned)
            {
                return (false, null);
            }

            var now = DateTime.Now;

            // Only display a code during an active registration window.
            if (!session.IsRegistrationOpen ||
                string.IsNullOrEmpty(session.AttendanceCodeSecret) ||
                now < session.StartTime ||
                now >= session.EndTime)
            {
                return (false, null);
            }

            // Generate the current six-digit code.
            string code = _attendanceCodeService
                .GenerateCode(session.AttendanceCodeSecret);

            return (true, code);
        }



    }
}
