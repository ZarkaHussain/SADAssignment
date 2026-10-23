namespace SADAssignment.Models
{
    public class AttendanceRecord
    {
        public int AttendanceRecordID { get; set; }
        public string StudentID { get; set; } = string.Empty;
        public int SessionID { get; set; }
        public AttendanceStatus Status { get; set; } = AttendanceStatus.NotRecorded;
        public DateTime? RecordedAt { get; set; }
        public string? RecordedByUserID { get; set; }

        // the student this attendace record belongs to
        public ApplicationUser Student { get; set; } = null!;

        //the session this record belongs to 
        public Session Session { get; set; } = null!;

        //the user who recorded the attendace if applicable
        public ApplicationUser? RecordedByUser { get; set; }

        //a record can have multiple corrections 
        public ICollection<AttendanceCorrection> Corrections { get; set; } = new List<AttendanceCorrection>();
    }
}