using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ReportsApp.Controllers
{
    public class Report90DaysController : BaseController
    {
        private readonly IConfiguration _configuration;

        public Report90DaysController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        /* // ✅ GET: Show page with Police Station dropdown
         [HttpGet]
         public IActionResult Index()
         {
             DateTime from = DateTime.Today;
             DateTime to = from.AddDays(90);

             ViewBag.FromDate = from.ToString("yyyy-MM-dd");
             ViewBag.ToDate = to.ToString("yyyy-MM-dd");

             // ✅ Load all police stations into dropdown
             ViewBag.PoliceStations = GetPoliceStations();
             ViewBag.SelectedStation = "ALL POLICE STATIONS";

             return View(new List<Report90DaysModel>());
         }*/

        // ✅ GET: Load the report automatically on first visit
        [HttpGet]
        public IActionResult Index()
        {
            // Default: Current month or last 90 days
            DateTime fromDt = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            DateTime toDt = DateTime.Today;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");
            ViewBag.PoliceStations = GetPoliceStations();
            ViewBag.SelectedStation = "ALL POLICE STATIONS";

            // Permanent table: Fetch data immediately
            return FetchAndRender(fromDt, toDt, "ALL POLICE STATIONS");
        }

        // ✅ POST: When user clicks Generate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(string fromDate, string toDate, string policeStation)
        {
            if (!DateTime.TryParse(fromDate, out var fromDt))
            {
                ViewBag.Error = "Invalid from date.";
                return View(new List<Report90DaysModel>());
            }

            if (!DateTime.TryParse(toDate, out var toDt))
                toDt = fromDt.AddDays(90);

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");
            ViewBag.PoliceStations = GetPoliceStations();
            ViewBag.SelectedStation = policeStation;

            return FetchAndRender(fromDt, toDt, policeStation);
        }

        // ✅ Fetch Police Stations (for dropdown)
        private List<string> GetPoliceStations()
        {
            var psList = new List<string> { "ALL POLICE STATIONS" };
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using (var conn = new SqlConnection(connStr))
                using (var cmd = new SqlCommand("SELECT DISTINCT PS_NAME FROM Puducherry_PS_Name ORDER BY PS_NAME", conn))
                {
                    conn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                            psList.Add(rdr["PS_NAME"].ToString());
                    }
                }
            }
            catch
            {
                psList.Add("Error loading PS");
            }

            return psList;
        }

        // ✅ Fetch and render report (with Police Station filter)
private IActionResult FetchAndRender(DateTime fromDt, DateTime toDt, string policeStation)
{
    string connStr = _configuration.GetConnectionString("ReportsDB");
    var results = new List<Report90DaysModel>();

            toDt = toDt.Date.AddDays(1).AddMilliseconds(-3);

            string sql = @"
SELECT 
    ps.PS_Code,
    ps.PS_NAME,
    ISNULL(SUM(tab.BNS_cases_registered), 0) AS TotalCases,
    ISNULL(SUM(tab.Cases_90days), 0) AS TotalCasesCompleted90Days,
    ISNULL(SUM(tab.BNS_90days_out_of_column3), 0) AS ChargesheetWithin90Days,
    ISNULL(SUM(tab.BNS_beyond_90days_out_of_column3), 0) AS ChargesheetBeyond90Days,
    ISNULL(SUM(tab.BNS_chargesheet_registered), 0) AS TotalChargesheet,
    ISNULL(SUM(tab.BNS_Court_disposal_registered), 0) AS IIF6
FROM Puducherry_PS_Name ps
LEFT JOIN (
    SELECT 
        fir.PS_CD,
        COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 THEN fir.FIR_REG_NUM END) AS Cases_90days,
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_90days_out_of_column3,
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90 
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_beyond_90days_out_of_column3,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,
        COUNT(DISTINCT tcd.FIR_REG_NUM) AS BNS_Court_disposal_registered
    FROM t_fir_registration fir
    JOIN t_crime_act_section tcas ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT 
        FROM t_final_report 
        GROUP BY fir_reg_num
    ) tfr ON tfr.fir_reg_num = fir.fir_reg_num
    LEFT JOIN t_court_disposal tcd ON tcd.fir_reg_num = fir.fir_reg_num AND tcd.record_status <> 'D'
    WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
      AND fir.FIR_REG_NUM IN (
        SELECT DISTINCT FIR_REG_NUM 
        FROM t_crime_act_section
        WHERE SECTION_CD IN (
            '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
            '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
            '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
            '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)',
            '4375-140(1)','4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)',
            '4375-145','4375-147','4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160',
            '4375-178','4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
            '4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)',
            '4375-317(3)','4375-317(4)','4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)',
            '4375-331(7)','4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343',
            '4375-80(2)','4375-89','4375-90(2)' 
        ) AND RECORD_STATUS <> 'D' AND FIR_REG_NUM IS NOT NULL
      )
    GROUP BY fir.PS_CD
)  tab ON tab.PS_CD = ps.PS_Code
WHERE (@PSName = 'All' OR ps.PS_NAME = @PSName)   -- ✅ Filter by selected police station
GROUP BY ps.PS_Code, ps.PS_NAME
ORDER BY ps.PS_Code, ps.PS_NAME;";

    try
    {
        using (var conn = new SqlConnection(connStr))
        using (var cmd = new SqlCommand(sql, conn))
        {
            cmd.Parameters.AddWithValue("@FromDate", fromDt);
            cmd.Parameters.AddWithValue("@ToDate", toDt);
            if (!string.IsNullOrEmpty(policeStation) && policeStation != "ALL POLICE STATIONS")
                cmd.Parameters.AddWithValue("@PSName", policeStation);
            else
                cmd.Parameters.AddWithValue("@PSName", "All");

            conn.Open();
            using (var rdr = cmd.ExecuteReader())
            {
                while (rdr.Read())
                {
                    results.Add(new Report90DaysModel
                    {
                        PS_CODE = rdr["PS_Code"]?.ToString(),
                        PoliceStation = rdr["PS_NAME"]?.ToString() ?? "",
                        TotalCases = Convert.ToInt32(rdr["TotalCases"]),
                        TotalCasesCompleted90Days = Convert.ToInt32(rdr["TotalCasesCompleted90Days"]),
                        ChargesheetWithin90Days = Convert.ToInt32(rdr["ChargesheetWithin90Days"]),
                        ChargesheetBeyond90Days = Convert.ToInt32(rdr["ChargesheetBeyond90Days"]),
                        TotalChargesheet = Convert.ToInt32(rdr["TotalChargesheet"]),
                        IIF6 = Convert.ToInt32(rdr["IIF6"])
                    });
                }
            }
        }
    }
    catch (Exception ex)
    {
        ViewBag.Error = "Database error: " + ex.Message;
    }

            // ✅ Add TOTAL row
            if (results.Count > 0)
            {
                int psCount = results.Count; // number of police stations

                var total = new Report90DaysModel
                {
                    PS_CODE = "TOTAL",
                    PoliceStation = psCount.ToString(),    // <-- Show count instead of "TOTAL"
                    TotalCases = results.Sum(x => x.TotalCases),
                    TotalCasesCompleted90Days = results.Sum(x => x.TotalCasesCompleted90Days),
                    ChargesheetWithin90Days = results.Sum(x => x.ChargesheetWithin90Days),
                    ChargesheetBeyond90Days = results.Sum(x => x.ChargesheetBeyond90Days),
                    TotalChargesheet = results.Sum(x => x.TotalChargesheet),
                    IIF6 = results.Sum(x => x.IIF6)
                };

                results.Add(total);
            }


            // ✅ Chart Data
            ViewBag.ChartLabels = JsonSerializer.Serialize(results.Select(r => r.PoliceStation).ToList());
    ViewBag.TotalCases = JsonSerializer.Serialize(results.Select(r => r.TotalCases).ToList());
    ViewBag.TotalCasesCompleted90Days = JsonSerializer.Serialize(results.Select(r => r.TotalCasesCompleted90Days).ToList());
    ViewBag.ChargesheetWithin90Days = JsonSerializer.Serialize(results.Select(r => r.ChargesheetWithin90Days).ToList());
    ViewBag.ChargesheetBeyond90Days = JsonSerializer.Serialize(results.Select(r => r.ChargesheetBeyond90Days).ToList());
    ViewBag.TotalChargesheet = JsonSerializer.Serialize(results.Select(r => r.TotalChargesheet).ToList());
    ViewBag.IIF6 = JsonSerializer.Serialize(results.Select(r => r.IIF6).ToList());

    if (!results.Any())
        ViewBag.Message = "No records found for the selected filters.";

    return View("Index", results);
}

    }
}
