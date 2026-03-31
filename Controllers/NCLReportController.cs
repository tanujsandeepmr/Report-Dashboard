using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ReportsApp.Controllers
{
    public class NCLReportController : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLReportController(IConfiguration configuration)
        {
            _configuration = configuration;
            EnsurePoliceStationsUpToDate();
        }

        // 🔹 SESSION CHECK
        public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
        {
            if (string.IsNullOrEmpty(HttpContext.Session.GetString("Username")))
            {
                context.Result = RedirectToAction("Login", "Account");
            }
            base.OnActionExecuting(context);
        }

        /*     // 🔹 DEFAULT (NCL REPORT)

             [HttpGet]
             public IActionResult Index()
             {
                 DateTime today = DateTime.Today;

                 ViewBag.FromDate = today.ToString("yyyy-MM-dd");
                 ViewBag.ToDate = today.ToString("yyyy-MM-dd");
                 ViewBag.PoliceStations = GetPoliceStations();
                 ViewBag.SelectedStation = "ALL POLICE STATIONS";

                 // ✅ Do NOT fetch data yet — just show the filter form
                 return View(new List<NCLReport>());
             }*/


        // 🔹 DEFAULT (NCL REPORT) - Loads with current date data by default
        [HttpGet]
        public IActionResult Index()
        {
            DateTime today = DateTime.Today;

            ViewBag.FromDate = today.ToString("yyyy-MM-dd");
            ViewBag.ToDate = today.ToString("yyyy-MM-dd");
            ViewBag.PoliceStations = GetPoliceStations();
            ViewBag.SelectedStation = "ALL POLICE STATIONS";

            // ✅ Fetch data immediately for "Today" so table is not empty on load
            return FetchReports(today, today, "ALL POLICE STATIONS");
        }


        /*        [HttpPost]
                [ValidateAntiForgeryToken]
                public IActionResult Index(string fromDate, string toDate, string policeStation)
                {
                    DateTime fromDt = DateTime.TryParse(fromDate, out var tmpFrom) ? tmpFrom : DateTime.MinValue;
                    DateTime toDt = DateTime.TryParse(toDate, out var tmpTo) ? tmpTo : DateTime.Now;

                    ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
                    ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");
                    ViewBag.PoliceStations = GetPoliceStations();
                    ViewBag.SelectedStation = policeStation ?? "ALL POLICE STATIONS";

                    return FetchReports(fromDt, toDt, policeStation);
                }*/

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(string fromDate, string toDate, string policeStation)
        {
            DateTime fromDt = DateTime.TryParse(fromDate, out var tmpFrom) ? tmpFrom : DateTime.Today;
            DateTime toDt = DateTime.TryParse(toDate, out var tmpTo) ? tmpTo : DateTime.Today;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");
            ViewBag.PoliceStations = GetPoliceStations();
            ViewBag.SelectedStation = policeStation ?? "ALL POLICE STATIONS";

            return FetchReports(fromDt, toDt, policeStation);
        }


        // 🔹 CENTRAL FETCH LOGIC WITH TOTALS
        private IActionResult FetchReports(DateTime fromDt, DateTime toDt, string policeStation)
        {
            string connectionString = _configuration.GetConnectionString("ReportsDB");
            var reports = new List<NCLReport>();
            toDt = toDt.Date.AddDays(1).AddMilliseconds(-3);
            string query = @"
SELECT 
     ps.PS_Code,
     ps.ps_name AS PoliceStation,

     COALESCE(iif1.case_count, 0) AS IIF1_FIR_Case_Count,
     COALESCE(iif2.case_count, 0) AS IIF2_Crime_Details_Case_Count,
     COALESCE(iif3.number_of_cases, 0) AS IIF3_Arrest_Count,
     COALESCE(iif4.number_of_cases, 0) AS IIF4_Seizure_Count,
     COALESCE(iif5.number_of_forms_filled, 0) AS IIF5_Final_Form_Count

FROM Puducherry_PS_Name ps

/* ---------------------------------------------
   IIF1 – FIR (ACT 4375)
----------------------------------------------*/
LEFT JOIN (
     SELECT 
         fir.PS_CD,
         COUNT(DISTINCT fir.FIR_REG_NUM) AS case_count
     FROM t_fir_registration fir
     INNER JOIN t_crime_act_section tca
         ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tca.RECORD_STATUS <> 'D'
     WHERE fir.reg_dt BETWEEN @FromDate AND @ToDate
       AND tca.act_cd = 4375
     GROUP BY fir.PS_CD
) iif1 ON iif1.PS_CD = ps.PS_Code

/* ---------------------------------------------
   IIF2 – Crime Details
----------------------------------------------*/
LEFT JOIN (
     SELECT 
         fir.PS_CD,
         COUNT(DISTINCT tc.FIR_REG_NUM) AS case_count
     FROM t_fir_registration fir
     INNER JOIN t_crime_act_section tca
         ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tca.RECORD_STATUS <> 'D'
     INNER JOIN t_crime_detail tc
         ON tc.fir_reg_num = fir.fir_reg_num
        AND tc.record_status <> 'D'
        AND RIGHT(CAST(tc.crm_detail_srno AS CHAR), 3) <> '000'
     WHERE fir.reg_dt BETWEEN @FromDate AND @ToDate
       AND tca.act_cd = 4375
     GROUP BY fir.PS_CD
) iif2 ON iif2.PS_CD = ps.PS_Code

/* ---------------------------------------------
   IIF3 – Arrest Memo
----------------------------------------------*/
LEFT JOIN (
     SELECT 
         fir.PS_CD,
         COUNT(DISTINCT tam.accused_srno) AS number_of_cases
     FROM t_fir_registration fir
     INNER JOIN t_crime_act_section tca 
         ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tca.RECORD_STATUS <> 'D'
     INNER JOIN t_arrest_memo tam
         ON tam.fir_reg_num = fir.fir_reg_num
        AND tam.record_status <> 'D'
     WHERE fir.reg_dt BETWEEN @FromDate AND @ToDate
       AND tca.act_cd = 4375
     GROUP BY fir.PS_CD
) iif3 ON iif3.PS_CD = ps.PS_Code

/* ---------------------------------------------
   IIF4 – Seizure Memo
----------------------------------------------*/
LEFT JOIN (
     SELECT 
         fir.PS_CD,
         COUNT(DISTINCT tsm.seizure_num) AS number_of_cases
     FROM t_fir_registration fir
     INNER JOIN t_crime_act_section tca
         ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tca.RECORD_STATUS <> 'D'
     INNER JOIN t_seizure_memo tsm
         ON tsm.fir_reg_num = fir.fir_reg_num
        AND tsm.record_status <> 'D'
     WHERE fir.reg_dt BETWEEN @FromDate AND @ToDate
       AND tca.act_cd = 4375
     GROUP BY fir.PS_CD
) iif4 ON iif4.PS_CD = ps.PS_Code

/* ---------------------------------------------
   IIF5 – Final Report
----------------------------------------------*/
LEFT JOIN (
     SELECT 
         fir.PS_CD,
         COUNT(DISTINCT tfr.fir_reg_num) AS number_of_forms_filled
     FROM t_fir_registration fir
     INNER JOIN t_crime_act_section tca 
         ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tca.RECORD_STATUS <> 'D'
     INNER JOIN t_final_report tfr
         ON tfr.fir_reg_num = fir.fir_reg_num
        AND tfr.record_status <> 'D'
     WHERE fir.reg_dt BETWEEN @FromDate AND @ToDate
       AND tca.act_cd = 4375
     GROUP BY fir.PS_CD
) iif5 ON iif5.PS_CD = ps.PS_Code
";

            if (!string.IsNullOrEmpty(policeStation) && policeStation != "ALL POLICE STATIONS")
            {
                query += " WHERE ps.ps_name = @PSName ";
            }

            query += " ORDER BY ps.PS_Code;";


            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.CommandTimeout = 180;
                    cmd.Parameters.AddWithValue("@FromDate", fromDt);
                    cmd.Parameters.AddWithValue("@ToDate", toDt);

                    if (!string.IsNullOrEmpty(policeStation) && policeStation != "ALL POLICE STATIONS")
                        cmd.Parameters.AddWithValue("@PSName", policeStation);

                    conn.Open();

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            reports.Add(new NCLReport
                            {
                                PSCode = reader["PS_Code"]?.ToString() ?? "",
                                PoliceStation = reader["PoliceStation"]?.ToString() ?? "",
                                IIF1_FIR_Case_Count = Convert.ToInt32(reader["IIF1_FIR_Case_Count"] ?? 0),
                                IIF2_Crime_Details_Case_Count = Convert.ToInt32(reader["IIF2_Crime_Details_Case_Count"] ?? 0),
                                IIF3_Arrest_Count = Convert.ToInt32(reader["IIF3_Arrest_Count"] ?? 0),
                                IIF4_Seizure_Count = Convert.ToInt32(reader["IIF4_Seizure_Count"] ?? 0),
                                IIF5_Final_Form_Count = Convert.ToInt32(reader["IIF5_Final_Form_Count"] ?? 0)
                            });
                        }
                    }
                }

                // ✅ Calculate totals
                if (reports.Any())
                {
                    ViewBag.TotalIIF1 = reports.Sum(r => r.IIF1_FIR_Case_Count);
                    ViewBag.TotalIIF2 = reports.Sum(r => r.IIF2_Crime_Details_Case_Count);
                    ViewBag.TotalIIF3 = reports.Sum(r => r.IIF3_Arrest_Count);
                    ViewBag.TotalIIF4 = reports.Sum(r => r.IIF4_Seizure_Count);
                    ViewBag.TotalIIF5 = reports.Sum(r => r.IIF5_Final_Form_Count);
                }
                else
                {
                    ViewBag.TotalIIF1 = 0;
                    ViewBag.TotalIIF2 = 0;
                    ViewBag.TotalIIF3 = 0;
                    ViewBag.TotalIIF4 = 0;
                    ViewBag.TotalIIF5 = 0;
                    ViewBag.Message = "No records found for the selected date range.";
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database error: " + ex.Message;
            }

            // ✅ Chart Data
            ViewBag.ChartLabels = JsonSerializer.Serialize(reports.Select(r => r.PoliceStation).ToList());
            ViewBag.IIF1 = JsonSerializer.Serialize(reports.Select(r => r.IIF1_FIR_Case_Count).ToList());
            ViewBag.IIF2 = JsonSerializer.Serialize(reports.Select(r => r.IIF2_Crime_Details_Case_Count).ToList());
            ViewBag.IIF3 = JsonSerializer.Serialize(reports.Select(r => r.IIF3_Arrest_Count).ToList());
            ViewBag.IIF4 = JsonSerializer.Serialize(reports.Select(r => r.IIF4_Seizure_Count).ToList());
            ViewBag.IIF5 = JsonSerializer.Serialize(reports.Select(r => r.IIF5_Final_Form_Count).ToList());

            return View("Index", reports);
        }

        // 🔹 GET POLICE STATIONS
        private List<string> GetPoliceStations()
        {
            var stations = new List<string> { "ALL POLICE STATIONS" };
            string connectionString = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand("SELECT ps_name FROM Puducherry_PS_Name ORDER BY ps_name", conn))
                {
                    cmd.CommandTimeout = 60;
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            stations.Add(reader["ps_name"].ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error fetching police stations: " + ex.Message);
            }

            return stations;
        }

        // 🔹 ENSURE PS NAMES TABLE EXISTS
        private void EnsurePoliceStationsUpToDate()
        {
            string connectionString = _configuration.GetConnectionString("ReportsDB");

            var policeStations = new List<(string Code, string Name)>
            {
                ("26001001","FOOD CELL PS KARAIKAL"),
    ("26001002","KOTTUCHERRY"),
    ("26001003","TOWN KARAIKAL"),
    ("26001004","NEDUNGADU"),
    ("26001005","NERAVY"),
    ("26001006","THIRUNALLAR"),
    ("26001007","T.R.PATTINAM"),
    ("26001008","WOMEN KARAIKAL"),
    ("26001009","PCR CELL PS KARAIKAL"),
    ("26001010","TRAFFIC NORTH KARAIKAL"),
    ("26001011","EXCISE PS KARAIKAL"),
    ("26001012","COASTAL PS KARAIKAL"),
    ("26001013","TRAFFIC SOUTH KARAIKAL"),
    ("26002001","VAC PS (VIGILANCE & ANTI CORRUPTION)"),
    ("26002002","CID PS"),
    ("26002003","DHANVANTRI NAGAR (D. NAGAR)"),
    ("26002004","REDDIARPALAYAM"),
    ("26002005","MUDALIARPET"),
    ("26002006","METTUPALAYAM"),
    ("26002007","VILLIANUR"),
    ("26002008","WOMEN PS VILLIANOUR"),
    ("26002009","MANGALAM"),
    ("26002010","FOOD CELL PS PUDUCHERRY"),
    ("26002011","MAHE PS"),
    ("26002012","PALLOOR PS"),
    ("26002013","YANAM PS"),
    ("26002014","PCR CELL PS PUDUCHERRY"),
    ("26002015","PCR CELL PS YANAM"),
    ("26002016","GRAND BAZAR"),
    ("26002017","KALAPET"),
    ("26002018","MUTHIALPET"),
    ("26002019","LAWSPET"),
    ("26002020","ODIANSALAI"),
    ("26002021","ORLEANPET"),
    ("26002022","WOMEN PUDUCHERRY"),
    ("26002023","TRAFFIC EAST PUDUCHERRY"),
    ("26002024","TRAFFIC WEST PUDUCHERRY"),
    ("26002025","ARIANKUPPAM"),
    ("26002026","SEDARAPET"),
    ("26002027","BAHOUR"),
    ("26002028","KIRUMAMPAKKAM"),
    ("26002029","KATTERIKUPPAM"),
    ("26002030","NETTAPAKKAM"),
    ("26002031","THAVALAKUPPAM"),
    ("26002032","THIRUBUVANAI"),
    ("26002033","THIRUKANUR"),
    ("26002034","EXCISE PS MAHE"),
    ("26002035","EXCISE PS YANAM"),
    ("26002036","TRAFFIC SOUTH PUDUCHERRY"),
    ("26002037","EXCISE PS PUDUCHERRY"),
    ("26002038","COASTAL PS PUDUCHERRY"),
    ("26002039","COASTAL PS MAHE"),
    ("26002040","COASTAL PS YANAM"),
    ("26002041","TRAFFIC NORTH PUDUCHERRY"),
    ("26002042","PS ECONOMIC OFFENSES WING"),
    ("26002043","PS CYBER CRIME CELL"),
    ("26002044","TRAFFIC YANAM PS")
            };

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                foreach (var ps in policeStations)
                {
                    string query = @"
                        IF EXISTS (SELECT 1 FROM DBO.Puducherry_PS_Name WHERE PS_Code = @Code)
                            UPDATE Puducherry_PS_Name SET PS_Name = @Name WHERE PS_Code = @Code;
                        ELSE
                            INSERT INTO Puducherry_PS_Name (PS_Code, PS_Name) VALUES (@Code, @Name);";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.CommandTimeout = 60;
                        cmd.Parameters.AddWithValue("@Code", ps.Code);
                        cmd.Parameters.AddWithValue("@Name", ps.Name);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
