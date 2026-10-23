
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SADAssignment.Models;

namespace SADAssignment.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Database tables
        public DbSet<Module> Modules { get; set; }
        public DbSet<ModuleOccurrence> ModuleOccurrences { get; set; }
        public DbSet<Session> Sessions { get; set; }
        public DbSet<StudentEnrollment> StudentEnrollments { get; set; }
        public DbSet<TeachingAssignment> TeachingAssignments { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<AttendanceCorrection> AttendanceCorrections { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configure ASP.NET Core Identity tables
            base.OnModelCreating(modelBuilder);

            // 1. Primary keys
            modelBuilder.Entity<Module>()
                .HasKey(m => m.ModuleID);

            modelBuilder.Entity<ModuleOccurrence>()
                .HasKey(m => m.OccurrenceID);

            modelBuilder.Entity<Session>()
                .HasKey(s => s.SessionID);

            modelBuilder.Entity<AttendanceRecord>()
                .HasKey(a => a.AttendanceRecordID);

            modelBuilder.Entity<AttendanceCorrection>()
                .HasKey(c => c.CorrectionID);

            // 2. Composite primary keys
            modelBuilder.Entity<StudentEnrollment>()
                .HasKey(e => new { e.StudentID, e.OccurrenceID });

            modelBuilder.Entity<TeachingAssignment>()
                .HasKey(t => new { t.TutorID, t.OccurrenceID });

            // 3. Module and session relationships
            modelBuilder.Entity<ModuleOccurrence>()
                .HasOne(m => m.Module)
                .WithMany(m => m.ModuleOccurrences)
                .HasForeignKey(m => m.ModuleID);

            modelBuilder.Entity<Session>()
                .HasOne(s => s.ModuleOccurrence)
                .WithMany(m => m.Sessions)
                .HasForeignKey(s => s.OccurrenceID);

            // 4. Student enrolment relationships
            modelBuilder.Entity<StudentEnrollment>()
                .HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StudentEnrollment>()
                .HasOne(e => e.ModuleOccurrence)
                .WithMany()
                .HasForeignKey(e => e.OccurrenceID);

            // 5. Tutor assignment relationships
            modelBuilder.Entity<TeachingAssignment>()
                .HasOne(t => t.Tutor)
                .WithMany()
                .HasForeignKey(t => t.TutorID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TeachingAssignment>()
                .HasOne(t => t.ModuleOccurrence)
                .WithMany()
                .HasForeignKey(t => t.OccurrenceID);

            // 6. Attendance record relationships
            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(a => a.Student)
                .WithMany()
                .HasForeignKey(a => a.StudentID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(a => a.Session)
                .WithMany()
                .HasForeignKey(a => a.SessionID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(a => a.RecordedByUser)
                .WithMany()
                .HasForeignKey(a => a.RecordedByUserID)
                .OnDelete(DeleteBehavior.Restrict);

            // One attendance record per student per session
            modelBuilder.Entity<AttendanceRecord>()
                .HasIndex(a => new { a.StudentID, a.SessionID })
                .IsUnique();

            // 7. Attendance correction relationships
            modelBuilder.Entity<AttendanceCorrection>()
                .HasOne(c => c.AttendanceRecord)
                .WithMany(a => a.Corrections)
                .HasForeignKey(c => c.AttendanceRecordID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AttendanceCorrection>()
                .HasOne(c => c.CorrectedByUser)
                .WithMany()
                .HasForeignKey(c => c.CorrectedByUserID)
                .OnDelete(DeleteBehavior.Restrict);

            // 8. Store attendance statuses as TEXT in SQLite
            modelBuilder.Entity<AttendanceRecord>()
                .Property(a => a.Status)
                .HasConversion<string>();

            modelBuilder.Entity<AttendanceCorrection>()
                .Property(c => c.PreviousStatus)
                .HasConversion<string>();

            modelBuilder.Entity<AttendanceCorrection>()
                .Property(c => c.NewStatus)
                .HasConversion<string>();
        }
    }
}


//ApplicationDbContext manages how your application interacts with the database.
// IdentityDbContext<ApplicationUser> provides the database configuration for ASP.NET Core Identity, including users and roles.
// DbContextOptions allows us to configure SQLite as the database provider.