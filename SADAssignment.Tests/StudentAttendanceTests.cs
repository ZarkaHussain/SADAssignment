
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

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-30),
                EndTime = DateTime.Now.AddMinutes(30)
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

            var service = new AttendanceService(repositoryMock.Object);

            // Act
            var result = await service.RegisterAttendanceAsync(studentId, sessionId);

            // Assert
            Assert.True(result.Success);
            Assert.Contains("successfully", result.Message);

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

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-30),
                EndTime = DateTime.Now.AddMinutes(30)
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

            var service = new AttendanceService(repositoryMock.Object);

            // Act
            var result = await service.RegisterAttendanceAsync(studentId, sessionId);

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

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = DateTime.Now.AddMinutes(-30),
                EndTime = DateTime.Now.AddMinutes(30)
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(false);

            var service = new AttendanceService(repositoryMock.Object);

            // Act
            var result = await service.RegisterAttendanceAsync(studentId, sessionId);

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
        // The two InlineData values create two separate test cases.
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

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId,
                StartTime = now.AddMinutes(startOffsetMinutes),
                EndTime = now.AddMinutes(endOffsetMinutes)
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            var service = new AttendanceService(repositoryMock.Object);

            // Act
            var result = await service.RegisterAttendanceAsync(studentId, sessionId);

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

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync((Session?)null);

            var service = new AttendanceService(repositoryMock.Object);

            // Act
            var result = await service.RegisterAttendanceAsync(studentId, sessionId);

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
    }
}
