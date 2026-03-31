using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace ReportsApp.Models
{
    [Keyless]
    public class NCLSummary
    {
        public string PoliceStation { get; set; } = string.Empty;
        public int IIF1_BNS { get; set; }
        public int IIF2_BNS { get; set; }
        public int IIF3_BNS { get; set; }
        public int IIF4_BNS { get; set; }
        public int IIF5_BNS { get; set; }
        public int IIF6_BNS { get; set; }
        public int IIF7_BNS { get; set; }
        public int IIF8_BNS { get; set; }
        public int IIF9_BNS { get; set; }
        public int IIF10_BNS { get; set; }
        public int IIF11_BNS { get; set; }
        public int IIF12_BNS { get; set; }
        public int GangProfile { get; set; }
        public int GangMembers { get; set; }
    }
}
