namespace SADAssignment.Models
{
    public class Module
    {
        public int ModuleID { get; set; }
        public string ModuleCode { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;

        //one Module can have multiplee occurrences
        public ICollection<ModuleOccurrence> ModuleOccurrences
        { get; set; } = new List<ModuleOccurrence>();
    }
}