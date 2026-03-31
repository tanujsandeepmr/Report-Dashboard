using System;

namespace ReportsApp.Models
{
    public class NCLSheet8
    {
        public string PoliceStation { get; set; }      // ps.PS
        public string MissingPersonRegNum { get; set; } // mpr.mperson_reg_num
        public DateTime RegistrationDate { get; set; }  // mpr.MPERS_REG_DT
        public string SectionCode { get; set; }         // mpa.SECTION_CD
    }
}
