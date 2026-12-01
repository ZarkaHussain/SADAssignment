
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
            // Additional fictional modules for development and demonstration.
            var additionalModules = new[]
            {
                ("COMP302", "Software Architecture & Design"),
                ("COMP303", "Database Systems"),
                ("COMP304", "Web Application Development"),
                ("COMP305", "Cybersecurity"),
                ("COMP306", "Cloud Computing")
            };

            foreach (var (moduleCode, moduleName) in additionalModules)
            {
                bool moduleExists = await context.Modules
                    .AnyAsync(m => m.ModuleCode == moduleCode);

                if (!moduleExists)
                {
                    context.Modules.Add(new Module
                    {
                        ModuleCode = moduleCode,
                        ModuleName = moduleName
                    });
                }
            }

            await context.SaveChangesAsync();

            // Create academic-year occurrences for additional modules.
            foreach (var (moduleCode, _) in additionalModules)
            {
                var existingModule = await context.Modules
                    .FirstAsync(m => m.ModuleCode == moduleCode);

                bool occurrenceExists = await context.ModuleOccurrences
                    .AnyAsync(o =>
                        o.ModuleID == existingModule.ModuleID &&
                        o.AcademicYear == "2026/27" &&
                        o.Semester == 1);

                if (!occurrenceExists)
                {
                    context.ModuleOccurrences.Add(new ModuleOccurrence
                    {
                        ModuleID = existingModule.ModuleID,
                        AcademicYear = "2026/27",
                        Semester = 1
                    });
                }
            }

            await context.SaveChangesAsync();

            // Additional development-only teaching assignments and enrolments.
            var demoAssignments = new[]
            {
                ("COMP302", "tutor01@test.local",
                    new[] {
                        "student@test.local",
                        "student01@test.local",
                        "student02@test.local",
                        "student03@test.local",
                        "student04@test.local",
                        "student05@test.local"
                    }),

                ("COMP303", "tutor02@test.local",
                    new[] {
                        "student@test.local",
                        "student03@test.local",
                        "student04@test.local",
                        "student06@test.local",
                        "student07@test.local",
                        "student08@test.local"
                    }),

                ("COMP304", "tutor03@test.local",
                    new[] {
                        "student@test.local",
                        "student01@test.local",
                        "student05@test.local",
                        "student06@test.local",
                        "student09@test.local",
                        "student75@test.local"
                    }),

                ("COMP305", "tutor01@test.local",
                    new[] {
                        "student02@test.local",
                        "student04@test.local",
                        "student07@test.local",
                        "student08@test.local",
                        "student09@test.local",
                        "student60@test.local"
                    }),

                ("COMP306", "tutor02@test.local",
                    new[] {
                        "student01@test.local",
                        "student03@test.local",
                        "student05@test.local",
                        "student07@test.local",
                        "student09@test.local",
                        "studentabsence@test.local"
                    })
            };

            foreach (var (moduleCode, tutorEmail, studentEmails) in demoAssignments)
            {
                var moduleOccurrence = await context.ModuleOccurrences
                    .Include(o => o.Module)
                    .FirstAsync(o =>
                        o.Module.ModuleCode == moduleCode &&
                        o.AcademicYear == "2026/27" &&
                        o.Semester == 1);

                var assignedTutor = await userManager.FindByEmailAsync(tutorEmail)
                    ?? throw new InvalidOperationException(
                        $"Demo tutor not found: {tutorEmail}");

                bool assignmentExists = await context.TeachingAssignments
                    .AnyAsync(a =>
                        a.TutorID == assignedTutor.Id &&
                        a.OccurrenceID == moduleOccurrence.OccurrenceID);

                if (!assignmentExists)
                {
                    context.TeachingAssignments.Add(new TeachingAssignment
                    {
                        TutorID = assignedTutor.Id,
                        OccurrenceID = moduleOccurrence.OccurrenceID
                    });
                }

                foreach (var studentEmail in studentEmails)
                {
                    var demoStudent = await userManager.FindByEmailAsync(studentEmail)
                        ?? throw new InvalidOperationException(
                            $"Demo student not found: {studentEmail}");

                    bool enrolled = await context.StudentEnrollments
                        .AnyAsync(e =>
                            e.StudentID == demoStudent.Id &&
                            e.OccurrenceID == moduleOccurrence.OccurrenceID);

                    if (!enrolled)
                    {
                        context.StudentEnrollments.Add(new StudentEnrollment
                        {
                            StudentID = demoStudent.Id,
                            OccurrenceID = moduleOccurrence.OccurrenceID
                        });
                    }
                }
            }

            await context.SaveChangesAsync();

            // Development-only Module Leader assignments.
            // Reuses TeachingAssignments without changing the database schema.
            // Reporting authorisation must separately check ModuleLeader roles.
            var moduleLeaderAssignments = new[]
            {
                ("COMP301", "moduleleader@test.local"),
                ("COMP302", "moduleleader01@test.local"),
                ("COMP303", "moduleleader02@test.local"),
                ("COMP304", "moduleleader03@test.local"),
                ("COMP305", "moduleleader04@test.local"),
                ("COMP306", "moduleleader05@test.local")
            };

            // Find or create the original COMP301 module.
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

            // Find or create the original COMP301 module occurrence.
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

            foreach (var (moduleCode, leaderEmail) in moduleLeaderAssignments)
            {
                var leader = await userManager.FindByEmailAsync(leaderEmail)
                    ?? throw new InvalidOperationException(
                        $"Module Leader not found: {leaderEmail}");

                if (!await userManager.IsInRoleAsync(leader, "ModuleLeader"))
                {
                    throw new InvalidOperationException(
                        $"User {leaderEmail} does not have the ModuleLeader role.");
                }

                var leaderOccurrence = await context.ModuleOccurrences
                    .Include(o => o.Module)
                    .FirstAsync(o =>
                        o.Module.ModuleCode == moduleCode &&
                        o.AcademicYear == "2026/27" &&
                        o.Semester == 1);

                bool leaderAssignmentExists = await context.TeachingAssignments
                    .AnyAsync(a =>
                        a.TutorID == leader.Id &&
                        a.OccurrenceID == leaderOccurrence.OccurrenceID);

                if (!leaderAssignmentExists)
                {
                    context.TeachingAssignments.Add(new TeachingAssignment
                    {
                        TutorID = leader.Id,
                        OccurrenceID = leaderOccurrence.OccurrenceID
                    });
                }
            }

            await context.SaveChangesAsync();



            // Create original example sessions if none exist.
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
            // Refresh its time whenever the application starts.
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
                demoSession.StartTime = DateTime.Now.AddMinutes(-10);
                demoSession.EndTime = DateTime.Now.AddHours(1);
            }

            await context.SaveChangesAsync();

            // Fresh demo session for testing student attendance registration.
            // Keep existing attendance records and historical sessions unchanged.
            var registrationDemo = await context.Sessions
                .FirstOrDefaultAsync(s =>
                    s.OccurrenceID == occurrence.OccurrenceID &&
                    s.SessionType == "UC002 Registration Demo 2");

            if (registrationDemo == null)
            {
                registrationDemo = new Session
                {
                    OccurrenceID = occurrence.OccurrenceID,
                    SessionType = "UC002 Registration Demo 2",
                    Location = "Demo Teaching Room",
                    StartTime = DateTime.Now.AddMinutes(-2),
                    EndTime = DateTime.Now.AddMinutes(45),
                    IsRegistrationOpen = false
                };

                context.Sessions.Add(registrationDemo);
            }
            else
            {
                // Keep the demo session available while testing.
                registrationDemo.StartTime = DateTime.Now.AddMinutes(-2);
                registrationDemo.EndTime = DateTime.Now.AddMinutes(45);
            }

            await context.SaveChangesAsync();


            // Development-only session for demonstrating UC004.
            // Students initially have no attendance records for this session.
            var uc004Occurrence = await context.ModuleOccurrences
                .Include(o => o.Module)
                .FirstAsync(o =>
                    o.Module.ModuleCode == "COMP302" &&
                    o.AcademicYear == "2026/27" &&
                    o.Semester == 1);

            var uc004Session = await context.Sessions
                .FirstOrDefaultAsync(s =>
                    s.OccurrenceID == uc004Occurrence.OccurrenceID &&
                    s.SessionType == "UC004 Demo Session");

            if (uc004Session == null)
            {
                uc004Session = new Session
                {
                    OccurrenceID = uc004Occurrence.OccurrenceID,
                    SessionType = "UC004 Demo Session",
                    Location = "Demo Teaching Room",
                    StartTime = DateTime.Now.AddMinutes(-10),
                    EndTime = DateTime.Now.AddHours(1)
                };

                context.Sessions.Add(uc004Session);
            }
            else
            {
                // Keep the demonstration session in progress.
                uc004Session.StartTime = DateTime.Now.AddMinutes(-10);
                uc004Session.EndTime = DateTime.Now.AddHours(1);
            }

            await context.SaveChangesAsync();


            // Find original development student and tutor.
            var student = await userManager.FindByEmailAsync(
                "student@test.local");

            var tutor = await userManager.FindByEmailAsync(
                "tutor@test.local");

            if (student == null || tutor == null)
            {
                throw new InvalidOperationException(
                    "Development student or tutor account was not found.");
            }

            // Enrol the original student in COMP301.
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

            // Assign original tutor to COMP301.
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

            // Enrol additional fictional students for UC021 testing.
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

            // UC021: Seed 75% attendance scenario.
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

            // UC021: Additional attendance scenarios.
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
            

            // Development-only historical attendance for COMP302–COMP306.
            // Reuse existing modules, tutors and student enrolments.
            // Check for existing sessions and records to avoid duplicates.

            var historicalDates = new[]
            {
                new DateTime(2026, 10, 5, 10, 0, 0),
                new DateTime(2026, 10, 12, 10, 0, 0),
                new DateTime(2026, 10, 19, 10, 0, 0),
                new DateTime(2026, 10, 26, 10, 0, 0)
            };

            foreach (var (moduleCode, tutorEmail, studentEmails) in demoAssignments)
            {
                var historicalOccurrence = await context.ModuleOccurrences
                    .Include(o => o.Module)
                    .FirstAsync(o =>
                        o.Module.ModuleCode == moduleCode &&
                        o.AcademicYear == "2026/27" &&
                        o.Semester == 1);

                var historicalTutor = await userManager.FindByEmailAsync(tutorEmail)
                    ?? throw new InvalidOperationException(
                        $"Historical attendance tutor not found: {tutorEmail}");

                // Create four completed sessions for each module.
                foreach (var sessionStart in historicalDates)
                {
                    bool sessionExists = await context.Sessions
                        .AnyAsync(s =>
                            s.OccurrenceID == historicalOccurrence.OccurrenceID &&
                            s.SessionType == "Demo Historical Lecture" &&
                            s.StartTime == sessionStart);

                    if (!sessionExists)
                    {
                        context.Sessions.Add(new Session
                        {
                            OccurrenceID = historicalOccurrence.OccurrenceID,
                            SessionType = "Demo Historical Lecture",
                            StartTime = sessionStart,
                            EndTime = sessionStart.AddHours(1),
                            Location = "Demo Teaching Room"
                        });
                    }
                }

                await context.SaveChangesAsync();

                var historicalSessions = await context.Sessions
                    .Where(s =>
                        s.OccurrenceID == historicalOccurrence.OccurrenceID &&
                        s.SessionType == "Demo Historical Lecture")
                    .OrderBy(s => s.StartTime)
                    .ToListAsync();

                // Give each enrolled student a varied attendance history.
                for (int studentIndex = 0;
                     studentIndex < studentEmails.Length;
                     studentIndex++)
                {
                    var historicalStudent = await userManager.FindByEmailAsync(
                        studentEmails[studentIndex])
                        ?? throw new InvalidOperationException(
                            $"Historical attendance student not found: {studentEmails[studentIndex]}");

                    for (int sessionIndex = 0;
                         sessionIndex < historicalSessions.Count;
                         sessionIndex++)
                    {
                        var historicalSession = historicalSessions[sessionIndex];

                        bool attendanceExists = await context.AttendanceRecords
                            .AnyAsync(a =>
                                a.StudentID == historicalStudent.Id &&
                                a.SessionID == historicalSession.SessionID);

                        if (attendanceExists)
                        {
                            continue;
                        }

                        int pattern = (studentIndex + sessionIndex) % 5;

                        var status = pattern switch
                        {
                            0 => AttendanceStatus.Present,
                            1 => AttendanceStatus.Present,
                            2 => AttendanceStatus.Present,
                            3 => AttendanceStatus.Absent,
                            _ => AttendanceStatus.AuthorisedAbsence
                        };

                        context.AttendanceRecords.Add(new AttendanceRecord
                        {
                            StudentID = historicalStudent.Id,
                            SessionID = historicalSession.SessionID,
                            Status = status,
                            RecordedAt = historicalSession.EndTime,
                            RecordedByUserID = historicalTutor.Id
                        });
                    }
                }

                await context.SaveChangesAsync();
            }

        }
    }
}


