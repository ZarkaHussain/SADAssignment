namespace SADAssignment.Models
{
    public class StudentEnrollment
    {
        public string StudentID { get; set; } = string.Empty;
        public int OccurrenceID { get; set; }

        //student enrolled on the module occurrence
        public ApplicationUser Student { get; set; } = null!;

        //module occurence the student is enrolled on
        public ModuleOccurrence ModuleOccurrence { get; set; } = null!;

    }
}