
namespace SADAssignment.ViewModels
{
    public class ModuleAttendanceViewModel
    {
        public string ModuleCode { get; set; } = string.Empty;

        public string ModuleName { get; set; } = string.Empty;

        public int TotalSessions { get; set; }

        public int AttendedSessions { get; set; }

        public int AuthorisedAbsences { get; set; }

        public int AbsentSessions { get; set; }

        public int NotRecordedSessions { get; set; }

        public double AttendancePercentage { get; set; }

        public List<AttendanceHistoryViewModel> AttendanceHistory { get; set; }
            = new List<AttendanceHistoryViewModel>();
    }
}
