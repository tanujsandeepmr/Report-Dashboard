namespace ReportsApp.Models
{
    public class ImportLog
    {
        public int ImportId { get; set; }
        public string SourceFile { get; set; } = string.Empty;
        public DateTime ImportedOn { get; set; }
        public int RowsProcessed { get; set; }
    }
}
