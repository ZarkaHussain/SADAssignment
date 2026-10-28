
namespace SADAssignment.ViewModels
{
    public class IndividualStudentAttendanceReportViewModel
    {
        public string StudentID { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;

        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }

        public int TotalSessions { get; set; }
        public int AttendedSessions { get; set; }
        public int AbsentSessions { get; set; }
        public int AuthorisedAbsences { get; set; }
        public int LateArrivals { get; set; }
        public int EarlyDepartures { get; set; }

        public decimal AttendancePercentage { get; set; }

        public bool IsCompliant { get; set; }
        public bool IsEscalated { get; set; }
        public int ConsecutiveWeeksWithoutEngagement { get; set; }
    }
}
