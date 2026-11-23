
using Moq;
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services;
using Xunit;

namespace SADAssignment.Tests
{
    public class StudentAttendanceTests
    {
        // UC002 - Successful attendance registration.
        [Fact]
        public async Task RegisterAttendanceAsync_WhenValid_RecordsAttendanceSuccessfully()
        {
            // Arrange
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var codeService = new AttendanceCodeService();
            string secret = codeService.GenerateSecret();

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-5),
                EndTime = DateTime.Now.AddMinutes(30),
                IsRegistrationOpen = true,
                AttendanceCodeSecret = secret
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
                .ReturnsAsync((AttendanceRecord?)null);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            string attendanceCode = codeService.GenerateCode(secret);

            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                attendanceCode);

            // Assert
            Assert.True(result.Success);
            Assert.Contains("Your attendance has been recorded as Present", result.Message);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(
                    It.Is<AttendanceRecord>(record =>
                        record.StudentID == studentId &&
                        record.SessionID == sessionId &&
                        record.Status == AttendanceStatus.Present &&
                        record.RecordedByUserID == studentId)),
                Times.Once);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Once);
        }

        // UC002 - Prevent duplicate attendance registration.
        [Fact]
        public async Task RegisterAttendanceAsync_WhenRecordAlreadyExists_RejectsDuplicate()
        {
            // Arrange
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var codeService = new AttendanceCodeService();
            string secret = codeService.GenerateSecret();

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-5),
                EndTime = DateTime.Now.AddMinutes(30),
                IsRegistrationOpen = true,
                AttendanceCodeSecret = secret
            };

            var existingRecord = new AttendanceRecord
            {
                AttendanceRecordID = 1,
                StudentID = studentId,
                SessionID = sessionId,
                Status = AttendanceStatus.Present
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
                .ReturnsAsync(existingRecord);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            string attendanceCode = codeService.GenerateCode(secret);

            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                attendanceCode);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("already been recorded", result.Message);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }

        // UC002 - Reject students who are not enrolled.
        [Fact]
        public async Task RegisterAttendanceAsync_WhenStudentNotEnrolled_RejectsRequest()
        {
            // Arrange
            string studentId = "unenrolled-student";
            int sessionId = 1;
            int occurrenceId = 10;

            var codeService = new AttendanceCodeService();
            string secret = codeService.GenerateSecret();

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-5),
                EndTime = DateTime.Now.AddMinutes(30),
                IsRegistrationOpen = true,
                AttendanceCodeSecret = secret
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(false);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            string attendanceCode = codeService.GenerateCode(secret);

            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                attendanceCode);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("not enrolled", result.Message);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }

        // UC002 - Reject attendance outside session hours.
        // The InlineData values create two separate test cases.
        [Theory]
        [InlineData(-60, -30)] // Session has finished.
        [InlineData(30, 60)]   // Session has not started.
        public async Task RegisterAttendanceAsync_WhenSessionNotInProgress_RejectsRequest(
            int startOffsetMinutes,
            int endOffsetMinutes)
        {
            // Arrange
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var now = DateTime.Now;

            var codeService = new AttendanceCodeService();
            string secret = codeService.GenerateSecret();

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = now.AddMinutes(startOffsetMinutes),
                EndTime = now.AddMinutes(endOffsetMinutes),
                IsRegistrationOpen = true,
                AttendanceCodeSecret = secret
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            string attendanceCode = codeService.GenerateCode(secret);

            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                attendanceCode);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("only available while", result.Message);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }

        // UC002 - Reject attendance for a session that does not exist.
        [Fact]
        public async Task RegisterAttendanceAsync_WhenSessionNotFound_RejectsRequest()
        {
            // Arrange
            string studentId = "student-1";
            int sessionId = 999;

            var codeService = new AttendanceCodeService();

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync((Session?)null);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                "123456");

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Session not found", result.Message);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }

        // UC002 - Reject an incorrect classroom attendance code.
        [Fact]
        public async Task RegisterAttendanceAsync_WhenCodeInvalid_RejectsRequest()
        {
            // Arrange
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var codeService = new AttendanceCodeService();
            string secret = codeService.GenerateSecret();

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-5),
                EndTime = DateTime.Now.AddMinutes(30),
                IsRegistrationOpen = true,
                AttendanceCodeSecret = secret
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
                .ReturnsAsync((AttendanceRecord?)null);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            // Letters are invalid because a classroom code must be six digits.
            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                "ABCDEF");

            // Assert
            Assert.False(result.Success);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }

        // UC002 - Reject registration when the tutor has not opened it.
        [Fact]
        public async Task RegisterAttendanceAsync_WhenRegistrationClosed_RejectsRequest()
        {
            // Arrange
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var codeService = new AttendanceCodeService();
            string secret = codeService.GenerateSecret();

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-5),
                EndTime = DateTime.Now.AddMinutes(30),
                IsRegistrationOpen = false,
                AttendanceCodeSecret = secret
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
                .ReturnsAsync((AttendanceRecord?)null);

            var service = new AttendanceService(
                repositoryMock.Object,
                codeService);

            // Act
            string attendanceCode = codeService.GenerateCode(secret);

            var result = await service.RegisterAttendanceAsync(
                studentId,
                sessionId,
                attendanceCode);

            // Assert
            Assert.False(result.Success);

            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }


[Fact]
public async Task RegisterAttendanceAsync_AfterFiveInvalidCodes_RejectsValidCodeDuringLockout()
{
    // Arrange
    string studentId = "student-lockout";
    int sessionId = 101;
    int occurrenceId = 10;

    var codeService = new AttendanceCodeService();
    string secret = codeService.GenerateSecret();

    var session = new Session
    {
        SessionID = sessionId,
        OccurrenceID = occurrenceId,
        StartTime = DateTime.Now.AddMinutes(-5),
        EndTime = DateTime.Now.AddMinutes(30),
        IsRegistrationOpen = true,
        AttendanceCodeSecret = secret
    };

    var repositoryMock = new Mock<IAttendanceRepository>();

    repositoryMock
        .Setup(r => r.GetSessionByIdAsync(sessionId))
        .ReturnsAsync(session);

    repositoryMock
        .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
        .ReturnsAsync(true);

    repositoryMock
        .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
        .ReturnsAsync((AttendanceRecord?)null);

    // Use a dedicated limiter so this test does not affect other tests.
    var cache = new Microsoft.Extensions.Caching.Memory.MemoryCache(
        new Microsoft.Extensions.Caching.Memory.MemoryCacheOptions());

    var limiter = new AttendanceAttemptLimiter(cache);

    var service = new AttendanceService(
        repositoryMock.Object,
        codeService,
        limiter);

    // Act - Submit five invalid codes.
    for (int i = 0; i < 5; i++)
    {
        var failedResult = await service.RegisterAttendanceAsync(
            studentId,
            sessionId,
            "ABCDEF");

        Assert.False(failedResult.Success);
    }

    // Attempt registration using the genuinely correct rotating code.
    string validCode = codeService.GenerateCode(secret);

    var result = await service.RegisterAttendanceAsync(
        studentId,
        sessionId,
        validCode);

    // Assert - The student must remain locked out.
    Assert.False(result.Success);
    Assert.Contains("Too many incorrect attempts", result.Message);

    repositoryMock.Verify(
        r => r.AddAttendanceRecordAsync(
            It.IsAny<AttendanceRecord>()),
        Times.Never);

    repositoryMock.Verify(
        r => r.SaveChangesAsync(),
        Times.Never);
}

    }

    
}
