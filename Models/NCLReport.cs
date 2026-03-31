using System;

namespace ReportsApp.Models
{
    public class NCLReport
    {
        // --- Primary Key ---
        public int Id { get; set; }

        // --- Basic Information ---
        public string? PSCode { get; set; }
        public string? PoliceStation { get; set; }
        public string? District { get; set; }
        public string? OfficeType { get; set; }

        // --- Report Date (used for generating daily or periodic reports) ---
        public DateTime? ReportDate { get; set; }

        // --- IIF Report Counts ---
        public int IIF1_FIR_Case_Count { get; set; }
        public int IIF2_Crime_Details_Case_Count { get; set; }
        public int IIF3_Arrest_Count { get; set; }
        public int IIF4_Seizure_Count { get; set; }
        public int IIF5_Final_Form_Count { get; set; }
        public int IIF6_Forms_Court_Disposal { get; set; }
        public int IIF7_Forms_Missing_Person { get; set; }
        public int IIF8_Unidentified_Person { get; set; }
        public int IIF9_Unidentified_Deadbody { get; set; }
        public int IIF10_Unnatural_Death { get; set; }
        public int IIF11_Unclaimed_Property { get; set; }
        public int IIF12_Preventive_Action { get; set; }

        // --- Gang-related Data ---
        public int Gang_Profile_Forms { get; set; }
        public int Gang_Member_Forms { get; set; }

        // --- Helper Display Property ---
        // Automatically formats ReportDate to "dd-MM-yyyy" for reports.
        // This is a READ-ONLY calculated field, so you don’t need to assign it in the controller.
        public string DisplayDate => ReportDate?.ToString("dd-MM-yyyy") ?? string.Empty;

        // --- Optional: Computed total for convenience (sum of all IIF forms) ---
        public int TotalIIFForms =>
            IIF1_FIR_Case_Count +
            IIF2_Crime_Details_Case_Count +
            IIF3_Arrest_Count +
            IIF4_Seizure_Count +
            IIF5_Final_Form_Count +
            IIF6_Forms_Court_Disposal +
            IIF7_Forms_Missing_Person +
            IIF8_Unidentified_Person +
            IIF9_Unidentified_Deadbody +
            IIF10_Unnatural_Death +
            IIF11_Unclaimed_Property +
            IIF12_Preventive_Action;

        // --- Optional: Total Gang Entries ---
        public int TotalGangEntries => Gang_Profile_Forms + Gang_Member_Forms;
    }
}