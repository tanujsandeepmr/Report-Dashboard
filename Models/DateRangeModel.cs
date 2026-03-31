using System;

namespace ReportsApp.Models
{
    public class DateRangeModel
    {
        public DateTime FromDate { get; set; } = DateTime.Now.AddMonths(-12);
        public DateTime ToDate { get; set; } = DateTime.Now;
    }
}
