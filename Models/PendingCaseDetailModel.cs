namespace ReportsApp.Models
{
    public class PendingCaseDetailModel
    {
        public string FIR_REG_NUM { get; set; } = string.Empty;
        public DateTime REG_DT { get; set; }
        public string PS_NAME { get; set; } = string.Empty;
        public string ACT_CD { get; set; } = string.Empty;
        public string SECTION_CD { get; set; } = string.Empty;
    }
}
