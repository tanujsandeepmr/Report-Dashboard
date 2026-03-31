namespace ReportsApp.Models
{

    public class Tracker
    {
        // Police Station
        public string? PSName { get; set; }
        public string? PSCode { get; set; }
        public string? District { get; set; }  // Nullable
        public int TotalFIR { get; set; }
        public int FIRCompletedTimeline { get; set; }
        public int CSWithinTimeline { get; set; }
        public int CSBeyondTimeline { get; set; }
        public int CSPending { get; set; }
        public int FIRWithinTimeline { get; set; }
        public int CSWithinTimeline2 { get; set; }
        public int CSBeyondTimeline2 { get; set; }
        public int CSPending2 { get; set; }
        public int TotalCS { get; set; }
        public decimal DisposalRate { get; set; }
        public decimal ComplianceRate { get; set; }

       


    }
}