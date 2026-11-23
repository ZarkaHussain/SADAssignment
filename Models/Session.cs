
namespace SADAssignment.Models
{
    public class Session
    {
        public int SessionID { get; set; }
        public int OccurrenceID { get; set; }
        public string SessionType { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string Location { get; set; } = string.Empty;

        // Rotating attendance code configuration.
        // Generated securely when the tutor opens registration.
        public string? AttendanceCodeSecret { get; set; }

        // Students can only use a code when registration is open.
        public bool IsRegistrationOpen { get; set; } = false;

        // Each session belongs to one module occurrence.
        public ModuleOccurrence ModuleOccurrence { get; set; } = null!;
    }
}
