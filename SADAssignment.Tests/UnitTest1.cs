
using Moq;
using SADAssignment.Models;
using SADAssignment.Repositories.Interfaces;
using SADAssignment.Services;
using Xunit;

namespace SADAssignment.Tests
{
    public class TutorAttendanceTests
    {
        [Fact]
        public async Task RecordTutorAttendanceAsync_WhenRecordAlreadyExists_RejectsDuplicate()
        {
            // Arrange - Set up the test data.
            string tutorId = "tutor-1";
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId
            };

            var existingRecord = new AttendanceRecord
            {
                AttendanceRecordID = 1,
                StudentID = studentId,
                SessionID = sessionId,
                Status = AttendanceStatus.Present
            };

            // Create a mock repository.
            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsTutorAssignedAsync(tutorId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
                .ReturnsAsync(existingRecord);

            var attendanceService = new AttendanceService(repositoryMock.Object);

            // Act - Try to record attendance again.
            var result = await attendanceService.RecordTutorAttendanceAsync(
                tutorId,
                studentId,
                sessionId,
                AttendanceStatus.Absent);

            // Assert - The duplicate should be rejected.
            Assert.False(result.Success);
            Assert.Contains("already been recorded", result.Message);

            // Verify that no new record was added.
            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            // Verify that nothing was saved.
            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }


        [Fact]
        public async Task RecordTutorAttendanceAsync_WhenTutorNotAssigned_RejectsRequest()
        {
            // Arrange - Set up a Tutor who is not assigned to the module.
            string tutorId = "unauthorised-tutor";
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            // The Tutor is NOT assigned to this module.
            repositoryMock
                .Setup(r => r.IsTutorAssignedAsync(tutorId, occurrenceId))
                .ReturnsAsync(false);

            var attendanceService = new AttendanceService(repositoryMock.Object);

            // Act - Attempt to record student attendance.
            var result = await attendanceService.RecordTutorAttendanceAsync(
                tutorId,
                studentId,
                sessionId,
                AttendanceStatus.Present);

            // Assert - The request must be rejected.
            Assert.False(result.Success);
            Assert.Contains("not authorised", result.Message);

            // The service must not add or save attendance.
            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);

            // The service should stop before checking student enrolment.
            repositoryMock.Verify(
                r => r.IsStudentEnrolledAsync(
                    It.IsAny<string>(),
                    It.IsAny<int>()),
                Times.Never);
        }

        [Fact]
        public async Task RecordTutorAttendanceAsync_WhenStudentNotEnrolled_RejectsRequest()
        {
            // Arrange - Tutor is assigned, but student is not enrolled.
            string tutorId = "tutor-1";
            string studentId = "unenrolled-student";
            int sessionId = 1;
            int occurrenceId = 10;

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            // Tutor is assigned to the module.
            repositoryMock
                .Setup(r => r.IsTutorAssignedAsync(tutorId, occurrenceId))
                .ReturnsAsync(true);

            // Student is NOT enrolled on the module.
            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(false);

            var attendanceService = new AttendanceService(repositoryMock.Object);

            // Act - Tutor attempts to record attendance.
            var result = await attendanceService.RecordTutorAttendanceAsync(
                tutorId,
                studentId,
                sessionId,
                AttendanceStatus.Present);

            // Assert - Request must be rejected.
            Assert.False(result.Success);
            Assert.Contains("not enrolled", result.Message);

            // No attendance record should be created.
            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            // No changes should be saved.
            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }

        [Fact]
        public async Task RecordTutorAttendanceAsync_WhenValidRequest_RecordsAttendanceSuccessfully()
        {
            // Arrange - Tutor is assigned and student is enrolled.
            string tutorId = "tutor-1";
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var session = new Session
            {
                SessionID = sessionId,
                OccurrenceID = occurrenceId
            };

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(session);

            repositoryMock
                .Setup(r => r.IsTutorAssignedAsync(tutorId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            // No attendance record exists yet.
            repositoryMock
                .Setup(r => r.GetAttendanceRecordAsync(studentId, sessionId))
                .ReturnsAsync((AttendanceRecord?)null);

            var attendanceService = new AttendanceService(repositoryMock.Object);

            var beforeRecording = DateTime.Now;

            // Act - Tutor records the student as Present.
            var result = await attendanceService.RecordTutorAttendanceAsync(
                tutorId,
                studentId,
                sessionId,
                AttendanceStatus.Present);

            var afterRecording = DateTime.Now;

            // Assert - The operation succeeds.
            Assert.True(result.Success);
            Assert.Contains("successfully", result.Message);

            // Verify the correct attendance record was created.
            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(
                    It.Is<AttendanceRecord>(record =>
                        record.StudentID == studentId &&
                        record.SessionID == sessionId &&
                        record.Status == AttendanceStatus.Present &&
                        record.RecordedByUserID == tutorId &&
                        record.RecordedAt >= beforeRecording &&
                        record.RecordedAt <= afterRecording)),
                Times.Once);

            // Verify changes were saved exactly once.
            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Once);
        }
        

        [Fact]
        public async Task RecordTutorAttendanceAsync_WhenStatusIsNotRecorded_RejectsRequest()
        {
            // Arrange - Tutor is assigned and student is enrolled.
            string tutorId = "tutor-1";
            string studentId = "student-1";
            int sessionId = 1;
            int occurrenceId = 10;

            var repositoryMock = new Mock<IAttendanceRepository>();

            repositoryMock
                .Setup(r => r.GetSessionByIdAsync(sessionId))
                .ReturnsAsync(new Session
                {
                    SessionID = sessionId,
                    OccurrenceID = occurrenceId
                });

            repositoryMock
                .Setup(r => r.IsTutorAssignedAsync(tutorId, occurrenceId))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(r => r.IsStudentEnrolledAsync(studentId, occurrenceId))
                .ReturnsAsync(true);

            var attendanceService = new AttendanceService(repositoryMock.Object);

            // Act - Attempt to record an invalid attendance status.
            var result = await attendanceService.RecordTutorAttendanceAsync(
                tutorId,
                studentId,
                sessionId,
                AttendanceStatus.NotRecorded);

            // Assert - Invalid status must be rejected.
            Assert.False(result.Success);
            Assert.Contains("valid attendance status", result.Message);

            // Verify no attendance record was created or saved.
            repositoryMock.Verify(
                r => r.AddAttendanceRecordAsync(It.IsAny<AttendanceRecord>()),
                Times.Never);

            repositoryMock.Verify(
                r => r.SaveChangesAsync(),
                Times.Never);
        }



    }
}
