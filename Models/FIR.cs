using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReportsApp.Models
{
    [Table("t_fir_registration")] // ✅ map to your existing SQL table
    public class SessionAuthorizeAttribute
    {
        [Key]
        [Column("FIR_REG_NUM")]
        public string? FIR_REG_NUM { get; set; } = string.Empty;

        [Column("REG_DT")]
        public DateTime REG_DT { get; set; }

        [Column("DISTRICT_CD")]
        public string? DISTRICT_CD { get; set; } = string.Empty;

        [Column("PS_CD")]
        public string? PS_CD { get; set; } = string.Empty;

        [Column("OFFICE_TYPE_CD")]
        public int? OFFICE_TYPE_CD { get; set; }
    }
}
