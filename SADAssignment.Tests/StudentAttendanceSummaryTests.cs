
using Moq;
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services;
using Xunit;

namespace SADAssignment.Tests
{
    public class StudentAttendanceSummaryTests
    {
        private const string StudentId = "student-1";

        // Create a session linked to a module occurrence.
        private static Session CreateSession(
            int sessionId,
            int occurrenceId,
            DateTime startTime,
            DateTime endTime,
            Module module)
        {
            return new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                SessionType = "Lecture",
                StartTime = startTime,
                EndTime = endTime,
                ModuleOccurrence = new ModuleOccurrence
                {
                    OccurrenceID = occurrenceId,
                    ModuleID = module.ModuleID,
                    Module = module
                }
            };
        }

        private static AttendanceRecord CreateRecord(
            int sessionId,
            AttendanceStatus status)
        {
            return new AttendanceRecord
            {
                StudentID = StudentId,
                SessionID = sessionId,
                Status = status
            };
        }

        private static AttendanceService CreateService(
            List<Session> sessions,
            List<AttendanceRecord> records)
        {
            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetStudentSessionsAsync(StudentId))
                .ReturnsAsync(sessions);

            repositoryMock
                .Setup(r => r.GetStudentAttendanceRecordsAsync(StudentId))
                .ReturnsAsync(records);


            return new AttendanceService(
                repositoryMock.Object,
                new AttendanceCodeService());
            }

        // UC003 - Calculate the attendance percentage.
        [Fact]
        public async Task GetStudentModuleAttendanceAsync_CalculatesPercentageCorrectly()
        {
            // Arrange - 3 attended out of 4 completed sessions.
            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, 10, now.AddDays(-4), now.AddDays(-4).AddHours(1), module),
                CreateSession(2, 10, now.AddDays(-3), now.AddDays(-3).AddHours(1), module),
                CreateSession(3, 10, now.AddDays(-2), now.AddDays(-2).AddHours(1), module),
                CreateSession(4, 10, now.AddDays(-1), now.AddDays(-1).AddHours(1), module)
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.Present),
                CreateRecord(3, AttendanceStatus.LateArrival),
                CreateRecord(4, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            // Act
            var result = await service.GetStudentModuleAttendanceAsync(StudentId);

            // Assert
            var summary = Assert.Single(result);

            Assert.Equal("CS101", summary.ModuleCode);
            Assert.Equal(4, summary.TotalSessions);
            Assert.Equal(3, summary.AttendedSessions);
            Assert.Equal(1, summary.AbsentSessions);
            Assert.Equal(75.0, summary.AttendancePercentage);
        }

        // UC003 - Exclude authorised absences from the denominator.
        [Fact]
        public async Task GetStudentModuleAttendanceAsync_ExcludesAuthorisedAbsences()
        {
            // Arrange - 3 attended, 2 absent, 1 authorised absence.
            // Expected: 3 / (6 - 1) * 100 = 60%.
            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var now = DateTime.Now;
            var sessions = new List<Session>();

            for (int i = 1; i <= 6; i++)
            {
                sessions.Add(CreateSession(
                    i,
                    10,
                    now.AddDays(-i),
                    now.AddDays(-i).AddHours(1),
                    module));
            }

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.LateArrival),
                CreateRecord(3, AttendanceStatus.LeftEarly),
                CreateRecord(4, AttendanceStatus.Absent),
                CreateRecord(5, AttendanceStatus.Absent),
                CreateRecord(6, AttendanceStatus.AuthorisedAbsence)
            };

            var service = CreateService(sessions, records);

            // Act
            var result = await service.GetStudentModuleAttendanceAsync(StudentId);

            // Assert
            var summary = Assert.Single(result);

            Assert.Equal(6, summary.TotalSessions);
            Assert.Equal(3, summary.AttendedSessions);
            Assert.Equal(2, summary.AbsentSessions);
            Assert.Equal(1, summary.AuthorisedAbsences);
            Assert.Equal(60.0, summary.AttendancePercentage);
        }

        // UC003 - Future sessions do not affect attendance totals.
        [Fact]
        public async Task GetStudentModuleAttendanceAsync_ExcludesFutureSessionsFromTotals()
        {
            // Arrange - 1 completed session and 1 future session.
            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(
                    1, 10,
                    now.AddDays(-1),
                    now.AddDays(-1).AddHours(1),
                    module),

                CreateSession(
                    2, 10,
                    now.AddDays(1),
                    now.AddDays(1).AddHours(1),
                    module)
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present)
            };

            var service = CreateService(sessions, records);

            // Act
            var result = await service.GetStudentModuleAttendanceAsync(StudentId);

            // Assert
            var summary = Assert.Single(result);

            Assert.Equal(1, summary.TotalSessions);
            Assert.Equal(1, summary.AttendedSessions);
            Assert.Equal(100.0, summary.AttendancePercentage);

            // Both sessions remain visible in the history.
            Assert.Equal(2, summary.AttendanceHistory.Count);
        }

        // UC003 - Missing records count as non-attendance.
        [Fact]
        public async Task GetStudentModuleAttendanceAsync_TreatsMissingCompletedRecordsAsAbsent()
        {
            // Arrange - 2 completed sessions, only one attended.
            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, 10, now.AddDays(-2), now.AddDays(-2).AddHours(1), module),
                CreateSession(2, 10, now.AddDays(-1), now.AddDays(-1).AddHours(1), module)
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present)
            };

            var service = CreateService(sessions, records);

            // Act
            var result = await service.GetStudentModuleAttendanceAsync(StudentId);

            // Assert
            var summary = Assert.Single(result);

           Assert.Equal(2, summary.TotalSessions);
Assert.Equal(1, summary.AttendedSessions);
Assert.Equal(1, summary.AbsentSessions);
Assert.Equal(0, summary.NotRecordedSessions);
Assert.Equal(50.0, summary.AttendancePercentage);

// The completed session without a record is displayed as Absent.
Assert.Contains(
    summary.AttendanceHistory,
    h => h.SessionID == 2 &&
         h.Status == AttendanceStatus.Absent);
        }

        // UC003 - Attendance history contains correct session statuses.
        [Fact]
        public async Task GetStudentModuleAttendanceAsync_ReturnsAttendanceHistory()
        {
            // Arrange
            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, 10, now.AddDays(-2), now.AddDays(-2).AddHours(1), module),
                CreateSession(2, 10, now.AddDays(-1), now.AddDays(-1).AddHours(1), module)
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            // Act
            var result = await service.GetStudentModuleAttendanceAsync(StudentId);

            // Assert
            var summary = Assert.Single(result);

            Assert.Equal(2, summary.AttendanceHistory.Count);

            Assert.Contains(
                summary.AttendanceHistory,
                h => h.SessionID == 1 &&
                     h.Status == AttendanceStatus.Present);

            Assert.Contains(
                summary.AttendanceHistory,
                h => h.SessionID == 2 &&
                     h.Status == AttendanceStatus.Absent);

            // History is ordered from newest to oldest.
            Assert.Equal(2, summary.AttendanceHistory[0].SessionID);
            Assert.Equal(1, summary.AttendanceHistory[1].SessionID);
        }

        // UC003 - Different module occurrences have separate summaries.
        [Fact]
        public async Task GetStudentModuleAttendanceAsync_SeparatesModuleOccurrences()
        {
            // Arrange
            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, 10, now.AddDays(-2), now.AddDays(-2).AddHours(1), module),
                CreateSession(2, 20, now.AddDays(-1), now.AddDays(-1).AddHours(1), module)
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            // Act
            var result = await service.GetStudentModuleAttendanceAsync(StudentId);

            // Assert - Two separate summaries, not one combined percentage.
            Assert.Equal(2, result.Count);

            Assert.Contains(result, s =>
                s.AttendancePercentage == 100.0 &&
                s.AttendedSessions == 1);

            Assert.Contains(result, s =>
                s.AttendancePercentage == 0.0 &&
                s.AbsentSessions == 1);
        }
    }
}
