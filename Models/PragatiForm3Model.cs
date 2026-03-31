namespace ReportsApp.Models
{
    public class PragatiForm3Model
    {
        // ✅ FORM 1 – FIR Registration (IIF-1)
        public int TotalFIRRegistered { get; set; }
        public int TotalFIREnteredInCAS { get; set; }

        // ✅ FORM 2 – Crime Detail (IIF-2)
        public int TotalCrimeFormsFilled { get; set; }
        public int TotalCrimeFormsEnteredCAS { get; set; }

        // ✅ FORM 3 – Arrest Memo (IIF-3)
        public int TotalArrestFormsFilled { get; set; }
        public int TotalArrestFormsEnteredCAS { get; set; }
        public int TotalArrestPhotosUploaded { get; set; }

        // ✅ FORM 4 – Seizure Memo (IIF-4)
        public int TotalCasePropertyFormsFilled { get; set; }
        public int TotalCasePropertyFormsEnteredCAS { get; set; }

        // ✅ FORM 5 – Final Report (IIF-5)
        public int TotalFinalReportFormsFilled { get; set; }
        public int TotalFinalReportFormsEnteredCAS { get; set; }

        // ✅ FORM 6 – Court Disposal (IIF-6)
        public int TotalCourtDisposalFormsFilled { get; set; }
        public int TotalCourtDisposalFormsEnteredCAS { get; set; }

        // ✅ FORM 7 – Result of Appeal (IIF-7)
        public int TotalResultOfAppealFormsFilled { get; set; }
        public int TotalResultOfAppealFormsEnteredCAS { get; set; }

        // ✅ FORM 8 – Missing Person (IIF-8)
        public int TotalMissingPersonFormsFilled { get; set; }
        public int TotalMissingPersonFormsEnteredCAS { get; set; }
        public int TotalMissingPersonPhotosUploaded { get; set; }

        // ✅ FORM 9 – Unidentified Person (IIF-9)
        public int TotalUnidentifiedPersonFormsFilled { get; set; }
        public int TotalUnidentifiedPersonFormsEnteredCAS { get; set; }

        // ✅ FORM 10 – Unidentified Dead Body (IIF-10)
        public int TotalUnidentifiedDeadBodyFormsFilled { get; set; }
        public int TotalUnidentifiedDeadBodyFormsEnteredCAS { get; set; }
        public int TotalUnidentifiedDeadBodyPhotosUploaded { get; set; }

        // ✅ FORM 11 – Unnatural Death (IIF-11)
        public int TotalUnnaturalDeathFormsFilled { get; set; }
        public int TotalUnnaturalDeathFormsEnteredCAS { get; set; }

        // ✅ OCIS-1 – Gang Profile
        public int TotalGangProfileFormsFilled { get; set; }
        public int TotalGangProfileFormsEnteredCAS { get; set; }

        // ✅ OCIS-2 – Gang / Organization Criminal Activity
        public int TotalGangActivityFormsFilled { get; set; }
        public int TotalGangActivityFormsEnteredCAS { get; set; }

        // ✅ OCIS-3 – Member Details
        public int TotalMemberDetailsFormsFilled { get; set; }
        public int TotalMemberDetailsFormsEnteredCAS { get; set; }

        // ✅ Unclaimed / Abandoned Property
        public int TotalUnclaimedPropertyFormsFilled { get; set; }
        public int TotalUnclaimedPropertyFormsEnteredCAS { get; set; }

        // ✅ Preventive Action Registration
        public int TotalPreventiveActionFormsFilled { get; set; }
        public int TotalPreventiveActionFormsEnteredCAS { get; set; }
    }
}
