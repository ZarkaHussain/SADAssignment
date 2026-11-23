
using SADAssignment.Models;

namespace SADAssignment.ViewModels
{
    public class StudentSessionViewModel
    {
        public int SessionID { get; set; }

        public string ModuleCode { get; set; } = string.Empty;

        public string ModuleName { get; set; } = string.Empty;

        public string SessionType { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public string Location { get; set; } = string.Empty;

        public bool IsInProgress { get; set; }

        public bool HasRegistered { get; set; }

        public AttendanceStatus? AttendanceStatus { get; set; }
    }
}
