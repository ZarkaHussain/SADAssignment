
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using SADAssignment.Models;

namespace SADAssignment.Data.Seed
{
    public static class AcademicDataSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            // Find or create the module.
            var module = await context.Modules
                .FirstOrDefaultAsync(m => m.ModuleCode == "COMP301");

            if (module == null)
            {
                module = new Module
                {
                    ModuleCode = "COMP301",
                    ModuleName = "Software Engineering"
                };

                context.Modules.Add(module);
                await context.SaveChangesAsync();
            }

            // Find or create the module occurrence.
            var occurrence = await context.ModuleOccurrences
                .FirstOrDefaultAsync(o =>
                    o.ModuleID == module.ModuleID &&
                    o.AcademicYear == "2026/27" &&
                    o.Semester == 1);

            if (occurrence == null)
            {
                occurrence = new ModuleOccurrence
                {
                    ModuleID = module.ModuleID,
                    AcademicYear = "2026/27",
                    Semester = 1
                };

                context.ModuleOccurrences.Add(occurrence);
                await context.SaveChangesAsync();
            }

            // Create the original example sessions if none exist.
            if (!await context.Sessions
                .AnyAsync(s => s.OccurrenceID == occurrence.OccurrenceID))
            {
                var sessions = new List<Session>
                {
                    new Session
                    {
                        OccurrenceID = occurrence.OccurrenceID,
                        SessionType = "Lecture",
                        StartTime = DateTime.Today.AddDays(-7).AddHours(10),
                        EndTime = DateTime.Today.AddDays(-7).AddHours(12),
                        Location = "Room A101"
                    },
                    new Session
                    {
                        OccurrenceID = occurrence.OccurrenceID,
                        SessionType = "Seminar",
                        StartTime = DateTime.Today.AddDays(-3).AddHours(14),
                        EndTime = DateTime.Today.AddDays(-3).AddHours(16),
                        Location = "Room B202"
                    },
                    new Session
                    {
                        OccurrenceID = occurrence.OccurrenceID,
                        SessionType = "Workshop",
                        StartTime = DateTime.Today.AddHours(9),
                        EndTime = DateTime.Today.AddHours(11),
                        Location = "Computer Lab C303"
                    }
                };

                context.Sessions.AddRange(sessions);
                await context.SaveChangesAsync();
            }

            // Create fixed historical sessions for UC021 reporting tests.
            var reportingSessionDates = new[]
            {
                new DateTime(2026, 9, 14, 10, 0, 0),
                new DateTime(2026, 9, 21, 10, 0, 0),
                new DateTime(2026, 9, 28, 10, 0, 0),
                new DateTime(2026, 10, 5, 10, 0, 0)
            };

            foreach (var sessionDate in reportingSessionDates)
            {
                bool sessionExists = await context.Sessions
                    .AnyAsync(s =>
                        s.OccurrenceID == occurrence.OccurrenceID &&
                        s.SessionType == "UC021 Reporting Test" &&
                        s.StartTime == sessionDate);

                if (!sessionExists)
                {
                    context.Sessions.Add(new Session
                    {
                        OccurrenceID = occurrence.OccurrenceID,
                        SessionType = "UC021 Reporting Test",
                        StartTime = sessionDate,
                        EndTime = sessionDate.AddHours(2),
                        Location = "Reporting Test Room"
                    });
                }
            }

            await context.SaveChangesAsync();

            // Development-only session for testing UC002.
            // Refresh the session time whenever the application starts.
            var testSession = await context.Sessions
                .FirstOrDefaultAsync(s =>
                    s.OccurrenceID == occurrence.OccurrenceID &&
                    s.SessionType == "UC002 Test Session");

            if (testSession == null)
            {
                testSession = new Session
                {
                    OccurrenceID = occurrence.OccurrenceID,
                    SessionType = "UC002 Test Session",
                    Location = "Test Room",
                    StartTime = DateTime.Now.AddMinutes(-10),
                    EndTime = DateTime.Now.AddHours(1)
                };

                context.Sessions.Add(testSession);
            }
            else
            {
                testSession.StartTime = DateTime.Now.AddMinutes(-10);
                testSession.EndTime = DateTime.Now.AddHours(1);
            }

            await context.SaveChangesAsync();


            // Development-only session for demonstrating UC002.
            // This is separate from the existing registered test session.
            var demoSession = await context.Sessions
                .FirstOrDefaultAsync(s =>
                    s.OccurrenceID == occurrence.OccurrenceID &&
                    s.SessionType == "UC002 Demo Session");

            if (demoSession == null)
            {
                demoSession = new Session
                {
                    OccurrenceID = occurrence.OccurrenceID,
                    SessionType = "UC002 Demo Session",
                    Location = "Demo Teaching Room",
                    StartTime = DateTime.Now.AddMinutes(-10),
                    EndTime = DateTime.Now.AddHours(1)
                };

                context.Sessions.Add(demoSession);
            }
            else
            {
                // Keep the demo session available after restarting.
                demoSession.StartTime = DateTime.Now.AddMinutes(-10);
                demoSession.EndTime = DateTime.Now.AddHours(1);
            }

            await context.SaveChangesAsync();



            // Find the original development student and tutor.
            var student = await userManager.FindByEmailAsync(
                "student@test.local");

            var tutor = await userManager.FindByEmailAsync(
                "tutor@test.local");

            if (student == null || tutor == null)
            {
                throw new InvalidOperationException(
                    "Development student or tutor account was not found.");
            }

            // Enrol the original student.
            bool studentEnrolled = await context.StudentEnrollments
                .AnyAsync(e =>
                    e.StudentID == student.Id &&
                    e.OccurrenceID == occurrence.OccurrenceID);

            if (!studentEnrolled)
            {
                context.StudentEnrollments.Add(new StudentEnrollment
                {
                    StudentID = student.Id,
                    OccurrenceID = occurrence.OccurrenceID
                });
            }

            // Assign the tutor to the module occurrence.
            bool tutorAssigned = await context.TeachingAssignments
                .AnyAsync(a =>
                    a.TutorID == tutor.Id &&
                    a.OccurrenceID == occurrence.OccurrenceID);

            if (!tutorAssigned)
            {
                context.TeachingAssignments.Add(new TeachingAssignment
                {
                    TutorID = tutor.Id,
                    OccurrenceID = occurrence.OccurrenceID
                });
            }

            // Enrol additional fictional students for attendance testing.
            var testStudentEmails = new[]
            {
                "student75@test.local",
                "student60@test.local",
                "studentescalation@test.local",
                "studentabsence@test.local"
            };

            foreach (var email in testStudentEmails)
            {
                var testStudent = await userManager.FindByEmailAsync(email);

                if (testStudent == null)
                {
                    throw new InvalidOperationException(
                        $"Test student not found: {email}");
                }

                bool alreadyEnrolled = await context.StudentEnrollments
                    .AnyAsync(e =>
                        e.StudentID == testStudent.Id &&
                        e.OccurrenceID == occurrence.OccurrenceID);

                if (!alreadyEnrolled)
                {
                    context.StudentEnrollments.Add(new StudentEnrollment
                    {
                        StudentID = testStudent.Id,
                        OccurrenceID = occurrence.OccurrenceID
                    });
                }
            }

            await context.SaveChangesAsync();

            // UC021: Create attendance records for the 75% test student.
            var student75 = await userManager.FindByEmailAsync(
                "student75@test.local");

            if (student75 == null)
            {
                throw new InvalidOperationException(
                    "75% test student was not found.");
            }

            var reportingSessions = await context.Sessions
                .Where(s =>
                    s.OccurrenceID == occurrence.OccurrenceID &&
                    s.SessionType == "UC021 Reporting Test")
                .OrderBy(s => s.StartTime)
                .ToListAsync();

            if (reportingSessions.Count != 4)
            {
                throw new InvalidOperationException(
                    "Expected four UC021 reporting test sessions.");
            }

            for (int i = 0; i < reportingSessions.Count; i++)
            {
                var session = reportingSessions[i];

                bool recordExists = await context.AttendanceRecords
                    .AnyAsync(a =>
                        a.StudentID == student75.Id &&
                        a.SessionID == session.SessionID);

                if (!recordExists)
                {
                    context.AttendanceRecords.Add(new AttendanceRecord
                    {
                        StudentID = student75.Id,
                        SessionID = session.SessionID,
                        Status = i < 3
                            ? AttendanceStatus.Present
                            : AttendanceStatus.Absent,
                        RecordedAt = session.EndTime,
                        RecordedByUserID = tutor.Id
                    });
                }
            }

            await context.SaveChangesAsync();

            // UC021 - Seed additional attendance scenarios.
            var attendanceScenarios = new Dictionary<string, AttendanceStatus[]>
            {
                ["student60@test.local"] = new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.Absent,
                    AttendanceStatus.Present,
                    AttendanceStatus.Absent
                },
                ["studentescalation@test.local"] = new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.Absent,
                    AttendanceStatus.Absent,
                    AttendanceStatus.Present
                },
                ["studentabsence@test.local"] = new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.AuthorisedAbsence,
                    AttendanceStatus.Present,
                    AttendanceStatus.AuthorisedAbsence
                }
            };

            foreach (var scenario in attendanceScenarios)
            {
                var testStudent = await userManager.FindByEmailAsync(
                    scenario.Key);

                if (testStudent == null)
                {
                    throw new InvalidOperationException(
                        $"Test student not found: {scenario.Key}");
                }

                for (int i = 0; i < reportingSessions.Count; i++)
                {
                    var session = reportingSessions[i];

                    bool recordExists = await context.AttendanceRecords
                        .AnyAsync(a =>
                            a.StudentID == testStudent.Id &&
                            a.SessionID == session.SessionID);

                    if (!recordExists)
                    {
                        context.AttendanceRecords.Add(new AttendanceRecord
                        {
                            StudentID = testStudent.Id,
                            SessionID = session.SessionID,
                            Status = scenario.Value[i],
                            RecordedAt = session.EndTime,
                            RecordedByUserID = tutor.Id
                        });
                    }
                }
            }

            await context.SaveChangesAsync();

        }

    }
    
    
}
