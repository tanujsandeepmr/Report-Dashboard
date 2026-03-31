using System;

namespace ReportsApp.Models
{
    public class NCLSheet2
    {
        public string PoliceStation { get; set; }
        public string FIRRegNum { get; set; }
        public DateTime RegDate { get; set; }
        public string Sections { get; set; }
        public string CaseStatus { get; set; }
        public DateTime? ChargesheetDate { get; set; }
    }
}
