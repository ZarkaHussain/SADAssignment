namespace SADAssignment.Models
{
    public class TeachingAssignment
    {
        public string TutorID { get; set; } = string.Empty;
        public int OccurrenceID { get; set; }

        //tutor assigned to module occurence
        public ApplicationUser Tutor { get; set; } = null!;

        //module occurrence assigned to tutor
        public ModuleOccurrence ModuleOccurrence { get; set; } = null!;
    }
}