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

        //each session belongs to one module occurence
        public ModuleOccurrence ModuleOccurrence { get; set; } = null!;
    }
}
