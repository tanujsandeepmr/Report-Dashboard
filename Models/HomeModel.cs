namespace ReportsApp.Models
{
    public class HomeModel
    {
        public string? PSCode { get; set; }
        public string? PSName { get; set; }

        // IIF Indicators
        public int IIF1_FIR { get; set; }
        public int IIF2_CrimeDetails { get; set; }
        public int IIF3_Arrest { get; set; }
        public int IIF4_Seizure { get; set; }
        public int IIF5_FinalForm { get; set; }

        // 60-Days Columns
        // 60-Days Columns
        public int TotalCases60Days { get; set; }
        public int TotalCasesCompleted60Days { get; set; }
        public int ChargesheetWithin60Days { get; set; }
        public int ChargesheetBeyond60Days { get; set; }
        public int TotalChargesheet60Days { get; set; }
        public int PendingCases60Days { get; set; }

        // 90-Days Columns
        public int TotalCases90Days { get; set; }
        public int TotalCasesCompleted90Days { get; set; }
        public int ChargesheetWithin90Days { get; set; }
        public int ChargesheetBeyond90Days { get; set; }
        public int TotalChargesheet90Days { get; set; }
        public int PendingCases90Days { get; set; }

    }
}
