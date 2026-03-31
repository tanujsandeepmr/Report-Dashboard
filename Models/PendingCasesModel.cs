namespace ReportsApp.Models
{
    public class PendingCasesModel
    {
        public string District { get; set; } = string.Empty;

        public int Days1_15 { get; set; }
        public int Days16_30 { get; set; }
        public int Days31_45 { get; set; }
        public int Days46_60 { get; set; }
        public int Days61_90 { get; set; }
        public int Days91_120 { get; set; }
        public int Days121_150 { get; set; }
        public int Days151_180 { get; set; }
        public int DaysMore180 { get; set; }

        public int TotalPending { get; set; }
    }
}
