
using Moq;
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services;
using SADAssignment.Services.Interfaces;
using Xunit;

namespace SADAssignment.Tests
{
    public class ReportingServiceTests
    {
        private const string StudentId = "student-1";

        private static Session CreateSession(int id, DateTime start)
        {
            return new Session
            {
                SessionID = id,
                OccurrenceID = 10,
                StartTime = start,
                EndTime = start.AddHours(1),
                ModuleOccurrence = new ModuleOccurrence
                {
                    OccurrenceID = 10,
                    ModuleID = 1,
                    Module = new Module
                    {
                        ModuleID = 1,
                        ModuleCode = "CS101",
                        ModuleName = "Software Engineering"
                    }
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

        private static ReportingService CreateService(
            List<Session> sessions,
            List<AttendanceRecord> records)
        {
            var repositoryMock = new Mock<IAttendanceRepository>();
            var academicDataMock = new Mock<IAcademicDataService>();

            repositoryMock
                .Setup(r => r.GetStudentSessionsAsync(StudentId))
                .ReturnsAsync(sessions);

            repositoryMock
                .Setup(r => r.GetStudentAttendanceRecordsAsync(StudentId))
                .ReturnsAsync(records);

            return new ReportingService(
                repositoryMock.Object,
                academicDataMock.Object);
        }

        // UC021 - Correct attendance percentage.
        [Fact]
        public async Task CalculateAttendancePercentageAsync_ReturnsCorrectPercentage()
        {
            // Arrange: 3 attended, 1 absent = 75%.
            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-4)),
                CreateSession(2, now.AddDays(-3)),
                CreateSession(3, now.AddDays(-2)),
                CreateSession(4, now.AddDays(-1))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.LateArrival),
                CreateRecord(3, AttendanceStatus.LeftEarly),
                CreateRecord(4, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            // Act
            var percentage = await service.CalculateAttendancePercentageAsync(
                StudentId, now.AddDays(-10), now);

            // Assert
            Assert.Equal(75m, percentage);
        }

        // UC021 - Authorised absences are excluded.
        [Fact]
        public async Task CalculateAttendancePercentageAsync_ExcludesAuthorisedAbsences()
        {
            // Arrange: 2 attended, 1 absent, 1 authorised absence.
            // Expected: 2 / (4 - 1) * 100 = 66.7%.
            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-4)),
                CreateSession(2, now.AddDays(-3)),
                CreateSession(3, now.AddDays(-2)),
                CreateSession(4, now.AddDays(-1))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.Present),
                CreateRecord(3, AttendanceStatus.Absent),
                CreateRecord(4, AttendanceStatus.AuthorisedAbsence)
            };

            var service = CreateService(sessions, records);

            // Act
            var percentage = await service.CalculateAttendancePercentageAsync(
                StudentId, now.AddDays(-10), now);

            // Assert
            Assert.Equal(66.7m, percentage);
        }

        // UC021 - Missing attendance records count as absent.
        [Fact]
        public async Task CalculateAttendancePercentageAsync_CountsMissingRecordsAsAbsent()
        {
            // Arrange: 2 sessions, 1 attended, 1 unrecorded.
            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-2)),
                CreateSession(2, now.AddDays(-1))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present)
            };

            var service = CreateService(sessions, records);

            // Act
            var percentage = await service.CalculateAttendancePercentageAsync(
                StudentId, now.AddDays(-10), now);

            // Assert
            Assert.Equal(50m, percentage);
        }

        // UC021 - Attendance of 75% is compliant.
        [Fact]
        public async Task CheckComplianceAsync_WhenAttendanceIs75Percent_ReturnsTrue()
        {
            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-4)),
                CreateSession(2, now.AddDays(-3)),
                CreateSession(3, now.AddDays(-2)),
                CreateSession(4, now.AddDays(-1))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.Present),
                CreateRecord(3, AttendanceStatus.Present),
                CreateRecord(4, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            var result = await service.CheckComplianceAsync(
                StudentId, now.AddDays(-10), now);

            Assert.True(result);
        }

        // UC021 - Attendance below 75% is not compliant.
        [Fact]
        public async Task CheckComplianceAsync_WhenAttendanceBelow75Percent_ReturnsFalse()
        {
            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-4)),
                CreateSession(2, now.AddDays(-3)),
                CreateSession(3, now.AddDays(-2)),
                CreateSession(4, now.AddDays(-1))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.Present),
                CreateRecord(3, AttendanceStatus.Absent),
                CreateRecord(4, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            var result = await service.CheckComplianceAsync(
                StudentId, now.AddDays(-10), now);

            Assert.False(result);
        }

        // UC021 - Two consecutive teaching weeks without engagement.
        [Fact]
        public async Task CheckEscalationAsync_TwoConsecutiveWeeksWithoutEngagement_ReturnsTrue()
        {
            // Use completed Monday sessions in consecutive past weeks.
            var thisMonday = DateTime.Today.AddDays(
                -((int)DateTime.Today.DayOfWeek + 6) % 7);

            var firstWeek = thisMonday.AddDays(-21);
            var secondWeek = thisMonday.AddDays(-14);

            var sessions = new List<Session>
            {
                CreateSession(1, firstWeek.AddHours(9)),
                CreateSession(2, secondWeek.AddHours(9))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Absent),
                CreateRecord(2, AttendanceStatus.Absent)
            };

            var service = CreateService(sessions, records);

            var result = await service.CheckEscalationAsync(
                StudentId, firstWeek, DateTime.Today);

            Assert.True(result);
        }

        // UC021 - Engagement interrupts consecutive absence.
        [Fact]
        public async Task CheckEscalationAsync_EngagementResetsConsecutiveWeeks_ReturnsFalse()
        {
            var thisMonday = DateTime.Today.AddDays(
                -((int)DateTime.Today.DayOfWeek + 6) % 7);

            var firstWeek = thisMonday.AddDays(-21);
            var secondWeek = thisMonday.AddDays(-14);

            var sessions = new List<Session>
            {
                CreateSession(1, firstWeek.AddHours(9)),
                CreateSession(2, secondWeek.AddHours(9))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Absent),
                CreateRecord(2, AttendanceStatus.Present)
            };

            var service = CreateService(sessions, records);

            var result = await service.CheckEscalationAsync(
                StudentId, firstWeek, DateTime.Today);

            Assert.False(result);
        }

        // UC021 - Future sessions are excluded.
        [Fact]
        public async Task CalculateAttendancePercentageAsync_ExcludesFutureSessions()
        {
            var now = DateTime.Now;

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-2)),
                CreateSession(2, now.AddDays(2))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present)
            };

            var service = CreateService(sessions, records);

            var percentage = await service.CalculateAttendancePercentageAsync(
                StudentId, now.AddDays(-10), now.AddDays(5));

            Assert.Equal(100m, percentage);
        }

        // UC021 - Invalid reporting date range is rejected.
        [Fact]
        public async Task CalculateAttendancePercentageAsync_InvalidDateRange_ThrowsException()
        {
            var service = CreateService(
                new List<Session>(),
                new List<AttendanceRecord>());

            var today = DateTime.Today;

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.CalculateAttendancePercentageAsync(
                    StudentId,
                    today,
                    today.AddDays(-1)));
        }


        // UC021 - Generate a report with correct student details and totals.
        [Fact]
        public async Task GenerateIndividualReportAsync_WhenValid_ReturnsCorrectReport()
        {
            // Arrange
            var now = DateTime.Now;

            var student = new ApplicationUser
            {
                Id = StudentId,
                FullName = "Test Student",
                IsActive = true
            };

            var sessions = new List<Session>
            {
                CreateSession(1, now.AddDays(-4)),
                CreateSession(2, now.AddDays(-3)),
                CreateSession(3, now.AddDays(-2)),
                CreateSession(4, now.AddDays(-1))
            };

            var records = new List<AttendanceRecord>
            {
                CreateRecord(1, AttendanceStatus.Present),
                CreateRecord(2, AttendanceStatus.LateArrival),
                CreateRecord(3, AttendanceStatus.LeftEarly),
                CreateRecord(4, AttendanceStatus.Absent)
            };

            var repositoryMock = new Mock<IAttendanceRepository>();
            var academicDataMock = new Mock<IAcademicDataService>();

            repositoryMock
                .Setup(r => r.GetStudentByIdAsync(StudentId))
                .ReturnsAsync(student);

            repositoryMock
                .Setup(r => r.GetStudentSessionsAsync(StudentId))
                .ReturnsAsync(sessions);

            repositoryMock
                .Setup(r => r.GetStudentAttendanceRecordsAsync(StudentId))
                .ReturnsAsync(records);

            var service = new ReportingService(
                repositoryMock.Object,
                academicDataMock.Object);

            // Act
            var report = await service.GenerateIndividualReportAsync(
                StudentId, now.AddDays(-10), now);

            // Assert
            Assert.NotNull(report);
            Assert.Equal(StudentId, report.StudentID);
            Assert.Equal("Test Student", report.StudentName);
            Assert.Equal("Software Engineering", report.ModuleName);

            Assert.Equal(4, report.TotalSessions);
            Assert.Equal(3, report.AttendedSessions);
            Assert.Equal(1, report.AbsentSessions);
            Assert.Equal(1, report.LateArrivals);
            Assert.Equal(1, report.EarlyDepartures);
            Assert.Equal(0, report.AuthorisedAbsences);

            Assert.Equal(75m, report.AttendancePercentage);
            Assert.True(report.IsCompliant);
            Assert.False(report.IsEscalated);
        }

        // UC021 - Inactive students cannot have reports generated.
        [Fact]
        public async Task GenerateIndividualReportAsync_WhenStudentInactive_ReturnsNull()
        {
            var student = new ApplicationUser
            {
                Id = StudentId,
                FullName = "Inactive Student",
                IsActive = false
            };

            var repositoryMock = new Mock<IAttendanceRepository>();
            var academicDataMock = new Mock<IAcademicDataService>();

            repositoryMock
                .Setup(r => r.GetStudentByIdAsync(StudentId))
                .ReturnsAsync(student);

            var service = new ReportingService(
                repositoryMock.Object,
                academicDataMock.Object);

            var report = await service.GenerateIndividualReportAsync(
                StudentId,
                DateTime.Today.AddDays(-30),
                DateTime.Today);

            Assert.Null(report);

            repositoryMock.Verify(
                r => r.GetStudentSessionsAsync(It.IsAny<string>()),
                Times.Never);
        }

        // UC021 - Reports are not generated for nonexistent students.
        [Fact]
        public async Task GenerateIndividualReportAsync_WhenStudentNotFound_ReturnsNull()
        {
            var repositoryMock = new Mock<IAttendanceRepository>();
            var academicDataMock = new Mock<IAcademicDataService>();

            repositoryMock
                .Setup(r => r.GetStudentByIdAsync(StudentId))
                .ReturnsAsync((ApplicationUser?)null);

            var service = new ReportingService(
                repositoryMock.Object,
                academicDataMock.Object);

            var report = await service.GenerateIndividualReportAsync(
                StudentId,
                DateTime.Today.AddDays(-30),
                DateTime.Today);

            Assert.Null(report);
        }

        // UC021 - Reject an empty student identifier.
        [Fact]
        public async Task GenerateIndividualReportAsync_WhenStudentIdEmpty_ThrowsException()
        {
            var service = CreateService(
                new List<Session>(),
                new List<AttendanceRecord>());

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.GenerateIndividualReportAsync(
                    "",
                    DateTime.Today.AddDays(-30),
                    DateTime.Today));
        }

        // UC021 - Reports require at least one completed session.
        [Fact]
        public async Task GenerateIndividualReportAsync_WhenNoCompletedSessions_ReturnsNull()
        {
            var student = new ApplicationUser
            {
                Id = StudentId,
                FullName = "Test Student",
                IsActive = true
            };

            var repositoryMock = new Mock<IAttendanceRepository>();
            var academicDataMock = new Mock<IAcademicDataService>();

            repositoryMock
                .Setup(r => r.GetStudentByIdAsync(StudentId))
                .ReturnsAsync(student);

            repositoryMock
                .Setup(r => r.GetStudentSessionsAsync(StudentId))
                .ReturnsAsync(new List<Session>());

            repositoryMock
                .Setup(r => r.GetStudentAttendanceRecordsAsync(StudentId))
                .ReturnsAsync(new List<AttendanceRecord>());

            var service = new ReportingService(
                repositoryMock.Object,
                academicDataMock.Object);

            var report = await service.GenerateIndividualReportAsync(
                StudentId,
                DateTime.Today.AddDays(-30),
                DateTime.Today);

            Assert.Null(report);
        }

        // UC021 - A module-specific report must not include
        // attendance from the student's other enrolled modules.
        [Fact]
        public async Task GenerateModuleReportAsync_OnlyIncludesSelectedModule()
        {
            // Arrange - student attends two different modules.
            // COMP301: 2 present sessions = 100%.
            // COMP302: 2 absent sessions.
            var now = DateTime.Now;

            var module301Sessions = new List<Session>
            {
                CreateSession(101, now.AddDays(-5)),
                CreateSession(102, now.AddDays(-4))
            };

            var module302Sessions = new List<Session>
            {
                CreateSession(201, now.AddDays(-3)),
                CreateSession(202, now.AddDays(-2))
            };

            foreach (var session in module302Sessions)
            {
                session.OccurrenceID = 20;
                session.ModuleOccurrence = new ModuleOccurrence
                {
                    OccurrenceID = 20,
                    ModuleID = 2,
                    Module = new Module
                    {
                        ModuleID = 2,
                        ModuleCode = "COMP302",
                        ModuleName = "Software Architecture & Design"
                    }
                };
            }

            var allSessions = module301Sessions
                .Concat(module302Sessions)
                .ToList();

            var records = new List<AttendanceRecord>
            {
                CreateRecord(101, AttendanceStatus.Present),
                CreateRecord(102, AttendanceStatus.Present),
                CreateRecord(201, AttendanceStatus.Absent),
                CreateRecord(202, AttendanceStatus.Absent)
            };

            var repositoryMock = new Mock<IAttendanceRepository>();
            var academicDataMock = new Mock<IAcademicDataService>();

            repositoryMock
                .Setup(r => r.GetStudentByIdAsync(StudentId))
                .ReturnsAsync(new ApplicationUser
                {
                    Id = StudentId,
                    FullName = "Test Student",
                    IsActive = true
                });

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(StudentId, 10))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.GetStudentSessionsAsync(StudentId))
                .ReturnsAsync(allSessions);

            repositoryMock
                .Setup(r => r.GetStudentAttendanceRecordsAsync(StudentId))
                .ReturnsAsync(records);

            var service = new ReportingService(
                repositoryMock.Object,
                academicDataMock.Object);

            // Act - generate the report for occurrence 10 only.
            var report = await service.GenerateModuleReportAsync(
                StudentId,
                10,
                now.AddDays(-10),
                now);

            // Assert - COMP302 attendance must not affect the report.
            Assert.NotNull(report);
            Assert.Equal("Software Engineering", report.ModuleName);
            Assert.Equal(2, report.TotalSessions);
            Assert.Equal(2, report.AttendedSessions);
            Assert.Equal(0, report.AbsentSessions);
            Assert.Equal(100m, report.AttendancePercentage);
            Assert.True(report.IsCompliant);
            Assert.False(report.IsEscalated);
        }

    }

    
    
}
