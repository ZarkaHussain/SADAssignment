
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SADAssignment.Data;
using SADAssignment.Models;
using SADAssignment.Services;
using Xunit;

namespace SADAssignment.Tests
{
    public class AttendanceFinalisationTests
    {
        // Create a fresh SQLite database for each test.
        // This does not touch the application's attendance.db file.
        private static async Task<TestDatabase> CreateDatabaseAsync()
        {
            var database = new TestDatabase();
            await database.InitialiseAsync();
            return database;
        }

        private sealed class TestDatabase : IAsyncDisposable
        {
            private readonly SqliteConnection _connection;
            private readonly ServiceProvider _provider;

            public TestDatabase()
            {
                _connection = new SqliteConnection(
                    "Data Source=:memory:;Foreign Keys=False");

                var services = new ServiceCollection();

                services.AddDbContext<ApplicationDbContext>(
                    options => options.UseSqlite(_connection));

                _provider = services.BuildServiceProvider();
            }

            public async Task InitialiseAsync()
            {
                await _connection.OpenAsync();

                using var scope = _provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await context.Database.EnsureCreatedAsync();
            }

            public async Task AddSessionAsync(
                int sessionId,
                int occurrenceId,
                bool hasFinished)
            {
                using var scope = _provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                var now = DateTime.Now;

                context.Sessions.Add(new Session
                {
                    SessionID = sessionId,
                    OccurrenceID = occurrenceId,
                    SessionType = "Lecture",
                    Location = "Room 101",
                    StartTime = hasFinished
                        ? now.AddHours(-2)
                        : now.AddMinutes(-5),
                    EndTime = hasFinished
                        ? now.AddHours(-1)
                        : now.AddMinutes(30)
                });

                await context.SaveChangesAsync();
            }

            public async Task EnrolStudentAsync(
                string studentId,
                int occurrenceId)
            {
                using var scope = _provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO StudentEnrollments (OccurrenceID, StudentID) VALUES ({occurrenceId}, {studentId})");
            }

            public async Task AddAttendanceAsync(
                string studentId,
                int sessionId,
                AttendanceStatus status)
            {
                using var scope = _provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                context.AttendanceRecords.Add(new AttendanceRecord
                {
                    StudentID = studentId,
                    SessionID = sessionId,
                    Status = status,
                    RecordedAt = DateTime.Now
                });

                await context.SaveChangesAsync();
            }

            public async Task<List<AttendanceRecord>>
                GetAttendanceAsync(int sessionId)
            {
                using var scope = _provider.CreateScope();

                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                return await context.AttendanceRecords
                    .AsNoTracking()
                    .Where(r => r.SessionID == sessionId)
                    .ToListAsync();
            }

            public async Task RunFinalisationAsync()
            {
                var configuration =
                    new ConfigurationBuilder().Build();

                var service = new AttendanceFinalizationService(
                    _provider.GetRequiredService<IServiceScopeFactory>(),
                    NullLogger<AttendanceFinalizationService>.Instance,
                    configuration);

                await service.FinalizeAttendanceAsync(
                    CancellationToken.None);
            }

            public async ValueTask DisposeAsync()
            {
                await _provider.DisposeAsync();
                await _connection.DisposeAsync();
            }
        }

        // US022 - Missing attendance becomes Absent.
        [Fact]
        public async Task CompletedSession_MissingAttendance_CreatesAbsentRecord()
        {
            await using var database = await CreateDatabaseAsync();

            await database.AddSessionAsync(1, 10, true);
            await database.EnrolStudentAsync("student-1", 10);

            await database.RunFinalisationAsync();

            var records = await database.GetAttendanceAsync(1);
            var record = Assert.Single(records);

            Assert.Equal("student-1", record.StudentID);
            Assert.Equal(AttendanceStatus.Absent, record.Status);
            Assert.NotNull(record.RecordedAt);
            Assert.Null(record.RecordedByUserID);
        }

        // US022 - Existing attendance is preserved.
        [Theory]
        [InlineData(AttendanceStatus.Present)]
        [InlineData(AttendanceStatus.LateArrival)]
        [InlineData(AttendanceStatus.LeftEarly)]
        [InlineData(AttendanceStatus.AuthorisedAbsence)]
        [InlineData(AttendanceStatus.Absent)]
        public async Task CompletedSession_ExistingAttendance_IsPreserved(
            AttendanceStatus originalStatus)
        {
            await using var database = await CreateDatabaseAsync();

            await database.AddSessionAsync(1, 10, true);
            await database.EnrolStudentAsync("student-1", 10);

            await database.AddAttendanceAsync(
                "student-1", 1, originalStatus);

            await database.RunFinalisationAsync();

            var records = await database.GetAttendanceAsync(1);
            var record = Assert.Single(records);

            Assert.Equal(originalStatus, record.Status);
        }

        // US022 - NotRecorded becomes Absent.
        [Fact]
        public async Task CompletedSession_NotRecorded_ChangesToAbsent()
        {
            await using var database = await CreateDatabaseAsync();

            await database.AddSessionAsync(1, 10, true);
            await database.EnrolStudentAsync("student-1", 10);

            await database.AddAttendanceAsync(
                "student-1", 1, AttendanceStatus.NotRecorded);

            await database.RunFinalisationAsync();

            var records = await database.GetAttendanceAsync(1);
            var record = Assert.Single(records);

            Assert.Equal(AttendanceStatus.Absent, record.Status);
            Assert.Null(record.RecordedByUserID);
        }

        // US022 - Finalisation must not create duplicates.
        [Fact]
        public async Task RunningFinalisationTwice_DoesNotCreateDuplicates()
        {
            await using var database = await CreateDatabaseAsync();

            await database.AddSessionAsync(1, 10, true);
            await database.EnrolStudentAsync("student-1", 10);

            await database.RunFinalisationAsync();
            await database.RunFinalisationAsync();

            var records = await database.GetAttendanceAsync(1);

            Assert.Single(records);
            Assert.Equal(AttendanceStatus.Absent, records[0].Status);
        }

        // US022 - Active sessions must not be finalised.
        [Fact]
        public async Task SessionStillInProgress_DoesNotCreateAbsentRecord()
        {
            await using var database = await CreateDatabaseAsync();

            await database.AddSessionAsync(1, 10, false);
            await database.EnrolStudentAsync("student-1", 10);

            await database.RunFinalisationAsync();

            var records = await database.GetAttendanceAsync(1);

            Assert.Empty(records);
        }
    }
}
