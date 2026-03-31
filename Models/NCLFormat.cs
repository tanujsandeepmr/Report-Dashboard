using System;

namespace ReportsApp.Models
{
    public class NCLFormat
    {
        // Unique ID or serial number for each record
        public int Id { get; set; }

        // Example columns — rename according to your database/report
        public string FIRNumber { get; set; }
        public DateTime FIRDate { get; set; }
        public string PoliceStation { get; set; }
        public string ActSection { get; set; }
        public string ComplainantName { get; set; }
        public string AccusedName { get; set; }

        // Status columns
        public string Status { get; set; }
        public DateTime? ChargesheetDate { get; set; }

        // Additional columns for reporting purposes
        public string Remarks { get; set; }
        public int SheetNumber { get; set; } // Optional: track sheet if needed
    }
}
