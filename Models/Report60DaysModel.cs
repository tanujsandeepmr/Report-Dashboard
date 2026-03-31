namespace ReportsApp.Models
{
    public class Report60DaysModel
    {
        public string? PS_CODE { get; set; }
        public string? PoliceStation { get; set; } = string.Empty;

        public int TotalCases { get; set; }
        public int TotalCasesCompleted60Days { get; set; }
        public int ChargesheetWithin60Days { get; set; }
        public int ChargesheetBeyond60Days { get; set; }
        public int TotalChargesheet { get; set; }
        public int IIF6 { get; set; }
    }
}
