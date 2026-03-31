using System;

namespace ReportsApp.Models
{
    public class FIRChargeSheetBNSModel
    {
        public int IIF1_BNS { get; set; }
        public string IIF5_BNS { get; set; } = string.Empty;
        public string Chargesheet_Completed_Within_60days { get; set; } = string.Empty;
        public string Chargesheet_Completed_Within_90days { get; set; } = string.Empty;
    }
}
