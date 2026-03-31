using Microsoft.AspNetCore.Mvc;
using ReportsApp.Data;
using ReportsApp.Models;
using System;
using System.Linq;

namespace ReportsApp.Controllers
{
    public class DashboardController : BaseController
    {
        private readonly ReportDbContext _context;

        public DashboardController(ReportDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(DateTime? fromDate, DateTime? toDate)
        {
            if (!fromDate.HasValue || !toDate.HasValue)
            {
                ViewBag.TotalFIRs = 0;
                ViewBag.StationFIRs = Enumerable.Empty<dynamic>()!;
                return View();
            }

            var firs = _context.FIRs
                .Where(f => f.REG_DT >= fromDate && f.REG_DT <= toDate)
                .ToList();

            var totalFIRs = firs.Count;
            var stationFIRs = firs
                .GroupBy(f => f.PS_CD)
                .Select(g => new { StationName = g.Key, TotalFIRs = g.Count() })
                .ToList();

            ViewBag.TotalFIRs = totalFIRs;
            ViewBag.StationFIRs = stationFIRs!;

            return View();
        }
    }
}
