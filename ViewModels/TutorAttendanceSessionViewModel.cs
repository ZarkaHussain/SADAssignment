
namespace SADAssignment.ViewModels
{
    public class TutorAttendanceSessionViewModel
    {
        public int SessionID { get; set; }

        public string ModuleCode { get; set; } = string.Empty;

        public string ModuleName { get; set; } = string.Empty;

        public string SessionType { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public string Location { get; set; } = string.Empty;

        // Students enrolled on the selected session's module occurrence.
        public List<EnrolledStudentViewModel> Students { get; set; }
            = new List<EnrolledStudentViewModel>();
    }
}
