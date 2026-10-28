
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SADAssignment.Data;
using SADAssignment.Models;
using Xunit;

namespace SADAssignment.Tests
{
    public class AttendanceDatabaseIntegrationTests
    {
        [Fact]
        public async Task AttendanceRecord_CanBeSavedAndRetrievedFromSQLite()
        {
            // Arrange - Use an isolated SQLite database in memory.
            using var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;

            await using var context = new ApplicationDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var student = new ApplicationUser
            {
                Id = "integration-student",
                UserName = "integration-student@test.local",
                FullName = "Integration Test Student",
                IsActive = true
            };

            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var occurrence = new ModuleOccurrence
            {
                OccurrenceID = 10,
                ModuleID = module.ModuleID,
                Module = module
            };

            var session = new Session
            {
                SessionID = 100,
                OccurrenceID = occurrence.OccurrenceID,
                ModuleOccurrence = occurrence,
                SessionType = "Lecture",
                StartTime = DateTime.Now.AddHours(-2),
                EndTime = DateTime.Now.AddHours(-1)
            };

            context.Users.Add(student);
            context.Modules.Add(module);
            context.ModuleOccurrences.Add(occurrence);
            context.Sessions.Add(session);

            await context.SaveChangesAsync();

            var attendance = new AttendanceRecord
            {
                StudentID = student.Id,
                SessionID = session.SessionID,
                Status = AttendanceStatus.Present,
                RecordedAt = DateTime.Now,
                RecordedByUserID = student.Id
            };

            context.AttendanceRecords.Add(attendance);
            await context.SaveChangesAsync();

            // Act - Read the record using a fresh DbContext.
            await using var readContext = new ApplicationDbContext(options);

            var savedRecord = await readContext.AttendanceRecords
                .AsNoTracking()
                .SingleAsync(a =>
                    a.StudentID == student.Id &&
                    a.SessionID == session.SessionID);

            // Assert
            Assert.Equal(AttendanceStatus.Present, savedRecord.Status);
            Assert.Equal(student.Id, savedRecord.RecordedByUserID);
            Assert.NotNull(savedRecord.RecordedAt);
        }

        [Fact]
        public async Task AttendanceRecord_DuplicateStudentAndSession_IsRejectedBySQLite()
        {
            // Arrange
            using var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;

            await using var context = new ApplicationDbContext(options);
            await context.Database.EnsureCreatedAsync();

            var student = new ApplicationUser
            {
                Id = "integration-student",
                UserName = "integration-student@test.local",
                FullName = "Integration Test Student"
            };

            var module = new Module
            {
                ModuleID = 1,
                ModuleCode = "CS101",
                ModuleName = "Software Engineering"
            };

            var occurrence = new ModuleOccurrence
            {
                OccurrenceID = 10,
                ModuleID = 1,
                Module = module
            };

            var session = new Session
            {
                SessionID = 100,
                OccurrenceID = 10,
                ModuleOccurrence = occurrence,
                SessionType = "Lecture",
                StartTime = DateTime.Now.AddHours(-2),
                EndTime = DateTime.Now.AddHours(-1)
            };

            context.Users.Add(student);
            context.Modules.Add(module);
            context.ModuleOccurrences.Add(occurrence);
            context.Sessions.Add(session);

            await context.SaveChangesAsync();

            context.AttendanceRecords.Add(new AttendanceRecord
            {
                StudentID = student.Id,
                SessionID = session.SessionID,
                Status = AttendanceStatus.Present,
                RecordedByUserID = student.Id
            });

            await context.SaveChangesAsync();

            // Act - Attempt to insert a second record for the same student/session.
            context.AttendanceRecords.Add(new AttendanceRecord
            {
                StudentID = student.Id,
                SessionID = session.SessionID,
                Status = AttendanceStatus.Absent,
                RecordedByUserID = student.Id
            });

            // Assert - SQLite's unique index must reject the duplicate.
            await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());
        }

[Fact]
public async Task AttendanceCorrection_SavesAndRetrievesAuditHistoryFromSQLite()
{
    // Arrange - Create an isolated SQLite database.
    using var connection = new Microsoft.Data.Sqlite.SqliteConnection(
        "Data Source=:memory:");

    await connection.OpenAsync();

    var options = new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseSqlite(connection)
        .Options;

    int attendanceRecordId;
    DateTime correctionTime = DateTime.Now;

    await using (var context = new ApplicationDbContext(options))
    {
        await context.Database.EnsureCreatedAsync();

        // Create a student and a tutor.
        var student = new ApplicationUser
        {
            Id = "audit-student",
            UserName = "audit-student@test.local",
            FullName = "Audit Test Student"
        };

        var tutor = new ApplicationUser
        {
            Id = "audit-tutor",
            UserName = "audit-tutor@test.local",
            FullName = "Audit Test Tutor"
        };

        var module = new Module
        {
            ModuleID = 1,
            ModuleCode = "CS101",
            ModuleName = "Software Engineering"
        };

        var occurrence = new ModuleOccurrence
        {
            OccurrenceID = 10,
            ModuleID = module.ModuleID,
            Module = module
        };

        var session = new Session
        {
            SessionID = 100,
            OccurrenceID = occurrence.OccurrenceID,
            ModuleOccurrence = occurrence,
            SessionType = "Lecture",
            StartTime = DateTime.Now.AddHours(-2),
            EndTime = DateTime.Now.AddHours(-1)
        };

        context.Users.AddRange(student, tutor);
        context.Modules.Add(module);
        context.ModuleOccurrences.Add(occurrence);
        context.Sessions.Add(session);

        await context.SaveChangesAsync();

        // Create the original attendance record.
        var attendanceRecord = new AttendanceRecord
        {
            StudentID = student.Id,
            SessionID = session.SessionID,
            Status = AttendanceStatus.Absent,
            RecordedAt = DateTime.Now.AddHours(-1),
            RecordedByUserID = tutor.Id
        };

        context.AttendanceRecords.Add(attendanceRecord);
        await context.SaveChangesAsync();

        attendanceRecordId = attendanceRecord.AttendanceRecordID;

        // Update attendance and create an audit entry.
        attendanceRecord.Status = AttendanceStatus.Present;

        var correction = new AttendanceCorrection
        {
            AttendanceRecordID = attendanceRecordId,
            PreviousStatus = AttendanceStatus.Absent,
            NewStatus = AttendanceStatus.Present,
            Reason = "Tutor verified the student's attendance.",
            CorrectedByUserID = tutor.Id,
            CorrectedAt = correctionTime
        };

        context.AttendanceCorrections.Add(correction);
        await context.SaveChangesAsync();
    }

    // Act - Retrieve data using a fresh DbContext.
    await using var readContext = new ApplicationDbContext(options);

    var savedAttendance = await readContext.AttendanceRecords
        .AsNoTracking()
        .SingleAsync(a => a.AttendanceRecordID == attendanceRecordId);

    var savedCorrection = await readContext.AttendanceCorrections
        .AsNoTracking()
        .SingleAsync(c => c.AttendanceRecordID == attendanceRecordId);

    // Assert - The attendance status was updated.
    Assert.Equal(
        AttendanceStatus.Present,
        savedAttendance.Status);

    // The original and corrected statuses were retained.
    Assert.Equal(
        AttendanceStatus.Absent,
        savedCorrection.PreviousStatus);

    Assert.Equal(
        AttendanceStatus.Present,
        savedCorrection.NewStatus);

    // The correction reason was saved.
    Assert.Equal(
        "Tutor verified the student's attendance.",
        savedCorrection.Reason);

    // The responsible tutor was recorded.
    Assert.Equal(
        "audit-tutor",
        savedCorrection.CorrectedByUserID);

    // The correction timestamp was persisted.
    Assert.True(
        Math.Abs((savedCorrection.CorrectedAt - correctionTime)
            .TotalSeconds) < 1);

    // The correction references the correct attendance record.
    Assert.Equal(
        attendanceRecordId,
        savedCorrection.AttendanceRecordID);
}

    }

    
}
