
using Microsoft.EntityFrameworkCore;
using SADAssignment.Data;
using SADAssignment.Models;

namespace SADAssignment.Services
{
    public class AttendanceFinalizationService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AttendanceFinalizationService> _logger;
        private readonly IConfiguration _configuration;

        public AttendanceFinalizationService(
            IServiceScopeFactory scopeFactory,
            ILogger<AttendanceFinalizationService> logger,
            IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            // Disabled until explicitly enabled in configuration.
            if (!_configuration.GetValue<bool>(
                "AttendanceFinalization:Enabled"))
            {
                _logger.LogInformation(
                    "Automatic attendance finalization is disabled.");

                return;
            }

            // Run once at startup, then check every 30 seconds.
            await FinalizeAttendanceAsync(stoppingToken);

            using var timer =
                new PeriodicTimer(TimeSpan.FromSeconds(30));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await FinalizeAttendanceAsync(stoppingToken);
            }
        }

        private async Task FinalizeAttendanceAsync(
            CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var now = DateTime.Now;

                // Only process sessions that have finished.
                var completedSessions = await context.Sessions
                    .AsNoTracking()
                    .Where(s => s.EndTime <= now)
                    .ToListAsync(cancellationToken);

                foreach (var session in completedSessions)
                {
                    // Retrieve students enrolled on this module occurrence.
                    var studentIds = await context.StudentEnrollments
                        .AsNoTracking()
                        .Where(e => e.OccurrenceID == session.OccurrenceID)
                        .Select(e => e.StudentID)
                        .ToListAsync(cancellationToken);

                    // Retrieve attendance already recorded for the session.
                    var existingRecords = await context.AttendanceRecords
                        .Where(a => a.SessionID == session.SessionID)
                        .ToListAsync(cancellationToken);

                    var recordsByStudent = existingRecords
                        .ToDictionary(a => a.StudentID);

                    bool hasChanges = false;

                    foreach (var studentId in studentIds)
                    {
                        if (recordsByStudent.TryGetValue(
                            studentId, out var record))
                        {
                            // Change only temporary NotRecorded entries.
                            if (record.Status == AttendanceStatus.NotRecorded)
                            {
                                record.Status = AttendanceStatus.Absent;
                                record.RecordedAt = now;
                                record.RecordedByUserID = null;

                                hasChanges = true;
                            }

                            // Keep existing Present, LateArrival,
                            // AuthorisedAbsence, LeftEarly and Absent.
                            continue;
                        }

                        // No attendance record exists for this student.
                        context.AttendanceRecords.Add(new AttendanceRecord
                        {
                            StudentID = studentId,
                            SessionID = session.SessionID,
                            Status = AttendanceStatus.Absent,
                            RecordedAt = now,
                            RecordedByUserID = null
                        });

                        hasChanges = true;
                    }

                    if (hasChanges)
                    {
                        await context.SaveChangesAsync(cancellationToken);

                        _logger.LogInformation(
                            "Finalized attendance for session {SessionId}.",
                            session.SessionID);
                    }
                }
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                // Application is shutting down.
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while finalizing completed attendance sessions.");
            }
        }
    }
}
