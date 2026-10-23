namespace SADAssignment.Models
{
    public class AttendanceCorrection
    {
        public int CorrectionID { get; set; }
        public int AttendanceRecordID { get; set; }
        public AttendanceStatus PreviousStatus { get; set; }
        public AttendanceStatus NewStatus { get; set; }

        public string Reason { get; set; } = string.Empty;
        public string CorrectedByUserID { get; set; } = string.Empty;
        public DateTime CorrectedAt { get; set; }

        // the attendace record being corrected
        public AttendanceRecord AttendanceRecord { get; set; } = null!;

        //the tutor/authorised user who made correction
        public ApplicationUser CorrectedByUser { get; set; } = null!;

    }
}