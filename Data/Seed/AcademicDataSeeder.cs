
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
            // Find the module or create it if it does not exist.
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

            // Find the module occurrence or create it.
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

            // Only add the example sessions if they do not exist.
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


            // Development-only session for testing UC002.
            // Keep one test session and refresh its time on startup.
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


            // Find the development student and tutor accounts.
            var student = await userManager.FindByEmailAsync("student@test.local");
            var tutor = await userManager.FindByEmailAsync("tutor@test.local");

            if (student == null || tutor == null)
            {
                throw new InvalidOperationException(
                    "Development student or tutor account was not found.");
            }

            // Enrol the student on the module occurrence.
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

            await context.SaveChangesAsync();
        }
    }
}

            
