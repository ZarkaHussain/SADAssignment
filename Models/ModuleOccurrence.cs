namespace SADAssignment.Models
{
    public class ModuleOccurrence
    {
        public int OccurrenceID { get; set; }
        public int ModuleID { get; set; }
        public string AcademicYear { get; set; } = string.Empty;
        public int Semester { get; set; }

        //each occurrence belongs to onee module.
        public Module Module { get; set; } = null!;

        //each occurrence can have multiple sessions.
        public ICollection<Session> Sessions { get; set; } = new List<Session>();
        
    }
}