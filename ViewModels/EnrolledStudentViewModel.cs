
using SADAssignment.Models;

namespace SADAssignment.ViewModels
{
    public class EnrolledStudentViewModel
    {
        public string StudentID { get; set; } = string.Empty;

        public string StudentName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public AttendanceStatus Status { get; set; }
            = AttendanceStatus.NotRecorded;

        public bool HasAttendanceRecord { get; set; }
    }
}
