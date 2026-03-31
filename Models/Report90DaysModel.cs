namespace ReportsApp.Models
{
    public class Report90DaysModel
    {
        public string? PS_CODE { get; set; }
        public string? State { get; set; } = string.Empty;

        public string? PoliceStation { get; set; } = string.Empty;

        // ✅ Summary fields for report
        public int  TotalCases { get; set; }
        public int TotalCasesCompleted90Days { get; set; }
        public int ChargesheetWithin90Days { get; set; }
        public int ChargesheetBeyond90Days { get; set; }
        public int TotalChargesheet { get; set; }
        public int IIF6 { get; set; }

        // (Optional) If you also want to show detailed data later:
        public string? FIR_REG_NUM { get; set; }
        public DateTime? REG_DT { get; set; }
        public string? Sections { get; set; }
        public string? CHARGESHEET_NUM { get; set; }
        public DateTime? CHARGESHEET_DT { get; set; }
        public string? Chargesheet_Status { get; set; }
    }
}
