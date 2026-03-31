using System;

namespace ReportsApp.Models
{
    public class NCLSheet7
    {
        public string PoliceStation { get; set; }       // ps.PS
        public string AccusedName { get; set; }         // am.First_name
        public DateTime RecordCreatedOn { get; set; }   // am.RECORD_CREATED_ON
        public string FirRegNum { get; set; }           // am.fir_reg_num
        public string SectionCodes { get; set; }        // aggregated section codes
        public string FileNameStatus { get; set; }      // 'Y' or 'N'
    }
}
