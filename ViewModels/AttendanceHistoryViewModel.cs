
using SADAssignment.Models;

namespace SADAssignment.ViewModels
{
    public class AttendanceHistoryViewModel
    {
        public int SessionID { get; set; }

        public string ModuleCode { get; set; } = string.Empty;

        public string ModuleName { get; set; } = string.Empty;

        public string SessionType { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public AttendanceStatus Status { get; set; } =
            AttendanceStatus.NotRecorded;
    }
}
