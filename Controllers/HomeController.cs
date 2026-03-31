using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;

using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Linq;


namespace ReportsApp.Controllers
{

    public class HomeController : BaseController
    {
        private readonly IConfiguration _configuration;
        public HomeController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index(
         string filter = "Yearly",
         int? fromYear = null,
         int? toYear = null,
         int? monthlyYear = null,
         int? fromMonth = null,
         int? toMonth = null,
         int? weeklyYear = null,
         int? weeklyMonth = null,
         int? fromWeek = null,
         int? toWeek = null,
         string policeStation = "ALL POLICESTATIONS")
        {
            try
            {
                /* // 1. AUTOMATIC LAST BACKUP FETCH
                 string connString = _configuration.GetConnectionString("ReportsDB");
                 ViewBag.LastBackup = "Sync Pending";
                 try
                 {
                     using (var conn = new Microsoft.Data.SqlClient.SqlConnection(connString))
                     {
                         string sql = @"SELECT TOP 1 backup_finish_date FROM msdb.dbo.backupset 
                                WHERE database_name = 'cctns_state_db_5' AND type = 'D' 
                                ORDER BY backup_finish_date DESC";
                         conn.Open();
                         using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(sql, conn))
                         {
                             var result = cmd.ExecuteScalar();
                             if (result != null)
                                 ViewBag.LastBackup = ((DateTime)result).ToString("dd MMM yyyy | hh:mm tt");
                         }
                     }
                 }
                 catch { *//* Falls back to "Sync Pending" *//* }*/

                // 1. AUTOMATIC DATA DATE FETCH (Using REG_DT from t_fir_registration)
                string connString = _configuration.GetConnectionString("ReportsDB");
                ViewBag.LastBackup = "Sync Pending";

                try
                {
                    using (var conn = new Microsoft.Data.SqlClient.SqlConnection(connString))
                    {
                        // We use MAX(REG_DT) to find the most recent case date in your database
                        string sql = "SELECT MAX(REG_DT) FROM t_fir_registration";

                        conn.Open();
                        using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(sql, conn))
                        {
                            var result = cmd.ExecuteScalar();

                            if (result != null && result != DBNull.Value)
                            {
                                DateTime lastDataDate = Convert.ToDateTime(result);
                                // Displays as: 06 Jun 2011 | 11:00 AM (based on your sample data)
                                ViewBag.LastBackup = lastDataDate.ToString("dd MMM yyyy | hh:mm tt");
                            }
                            else
                            {
                                ViewBag.LastBackup = "No Records Found";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // If there is an error, we show a friendly message
                    ViewBag.LastBackup = "Update Pending";
                }

                // 2. SET DEFAULT DATE RANGE (Current Year)
                // This prevents the year 0001 crash by ensuring dates are always valid SQL dates
                DateTime startDate = new DateTime(DateTime.Now.Year, 1, 1);
                DateTime endDate = new DateTime(DateTime.Now.Year, 12, 31);

                // 3. FILTER LOGIC
                if (filter.Equals("Weekly", StringComparison.OrdinalIgnoreCase))
                {
                    weeklyYear ??= DateTime.Now.Year;
                    weeklyMonth ??= DateTime.Now.Month;
                    fromWeek ??= 1; toWeek ??= 1;
                    DateTime monthStart = new DateTime(weeklyYear.Value, weeklyMonth.Value, 1);
                    startDate = monthStart.AddDays((fromWeek.Value - 1) * 7);
                    endDate = monthStart.AddDays((toWeek.Value * 7) - 1);
                    DateTime monthEnd = new DateTime(weeklyYear.Value, weeklyMonth.Value, DateTime.DaysInMonth(weeklyYear.Value, weeklyMonth.Value));
                    if (endDate > monthEnd) endDate = monthEnd;

                    ViewBag.WeeklyYear = weeklyYear; ViewBag.WeeklyMonth = weeklyMonth;
                    ViewBag.FromWeek = fromWeek; ViewBag.ToWeek = toWeek;
                }
                else if (filter.Equals("Monthly", StringComparison.OrdinalIgnoreCase))
                {
                    monthlyYear ??= DateTime.Now.Year;
                    fromMonth ??= 1; toMonth ??= DateTime.Now.Month;
                    startDate = new DateTime(monthlyYear.Value, fromMonth.Value, 1);
                    endDate = new DateTime(monthlyYear.Value, toMonth.Value, DateTime.DaysInMonth(monthlyYear.Value, toMonth.Value));
                    ViewBag.MonthlyYear = monthlyYear; ViewBag.FromMonth = fromMonth; ViewBag.ToMonth = toMonth;
                }
                else if (filter.Equals("Custom", StringComparison.OrdinalIgnoreCase))
                {
                    if (DateTime.TryParse(Request.Query["customFromDate"], out DateTime pFrom) &&
                        DateTime.TryParse(Request.Query["customToDate"], out DateTime pTo))
                    {
                        startDate = pFrom; endDate = pTo;
                    }
                    ViewBag.CustomFromDate = startDate.ToString("yyyy-MM-dd");
                    ViewBag.CustomToDate = endDate.ToString("yyyy-MM-dd");
                }
                else // Yearly View (Default load)
                {
                    fromYear ??= DateTime.Now.Year;
                    toYear ??= DateTime.Now.Year;
                    startDate = new DateTime(fromYear.Value, 1, 1);
                    endDate = new DateTime(toYear.Value, 12, 31);
                    ViewBag.FromYear = fromYear; ViewBag.ToYear = toYear;
                }

                // 4. DATA FETCHING
                ViewBag.PoliceStations = GetPoliceStations();
                ViewBag.SelectedPoliceStation = policeStation;

                // Formatted dates for Details links
                ViewBag.StartDate = startDate.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate.ToString("yyyy-MM-dd");

                string psParam = (policeStation == "ALL POLICESTATIONS" || string.IsNullOrWhiteSpace(policeStation)) ? "All" : policeStation;
                var reportList = FetchReportData(startDate, endDate, psParam) ?? new List<HomeModel>();

                // 5. SUMMARY ROW (Matches image "Total" row)
                if (reportList.Any())
                {
                    var total = new HomeModel
                    {
                        PSCode = "TOTAL",
                        PSName = "TOTAL",
                        IIF1_FIR = reportList.Sum(x => x.IIF1_FIR),
                        IIF2_CrimeDetails = reportList.Sum(x => x.IIF2_CrimeDetails),
                        IIF3_Arrest = reportList.Sum(x => x.IIF3_Arrest),
                        IIF4_Seizure = reportList.Sum(x => x.IIF4_Seizure),
                        IIF5_FinalForm = reportList.Sum(x => x.IIF5_FinalForm),
                        TotalCases60Days = reportList.Sum(x => x.TotalCases60Days),
                        TotalCases90Days = reportList.Sum(x => x.TotalCases90Days)
                    };
                    reportList.Add(total);
                }

                // 6. CHART DATA PREPARATION
                var chartList = reportList.Where(m => m.PSName != "TOTAL").ToList();
                ViewBag.Filter = filter;
                ViewBag.ChartLabels = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.PSName));
                ViewBag.IIF1Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.IIF1_FIR));
                ViewBag.IIF2Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.IIF2_CrimeDetails));
                ViewBag.IIF3Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.IIF3_Arrest));
                ViewBag.IIF4Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.IIF4_Seizure));
                ViewBag.IIF5Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.IIF5_FinalForm));
                ViewBag.Cases60Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.TotalCases60Days));
                ViewBag.Cases90Data = Newtonsoft.Json.JsonConvert.SerializeObject(chartList.Select(m => m.TotalCases90Days));

                return View(reportList);
            }
            catch (Exception ex)
            {
                ViewBag.ErrorMessage = "Error: " + ex.Message;
                return View(new List<HomeModel>());
            }
        }

        // ========================== MAIN DASHBOARD ==========================
        /*  public IActionResult Index(
       string filter = "Yearly",
       int? fromYear = null,
       int? toYear = null,
       int? monthlyYear = null,
       int? fromMonth = null,
       int? toMonth = null,
       int? weeklyYear = null,
       int? weeklyMonth = null,
       int? fromWeek = null,
       int? toWeek = null,
       string policeStation = "ALL POLICESTATIONS")
          {
              try
              {
                  DateTime startDate = DateTime.Now;
                  DateTime endDate = DateTime.Now;
                  bool filterApplied = Request.Query.Count > 0 || filter == "Yearly";


                  var reportList = new List<HomeModel>();

                  // ✅ Load police stations for dropdown
                  ViewBag.PoliceStations = GetPoliceStations();
                  ViewBag.SelectedPoliceStation = policeStation;

                  if (filterApplied)
                  {
                      // ========== WEEKLY FILTER ==========
                      if (filter.Equals("Weekly", StringComparison.OrdinalIgnoreCase))
                      {
                          weeklyYear ??= DateTime.Now.Year;
                          weeklyMonth ??= DateTime.Now.Month;
                          fromWeek ??= 1;
                          toWeek ??= 1;

                          // First day of selected month
                          DateTime monthStart = new DateTime(weeklyYear.Value, weeklyMonth.Value, 1);

                          // Get week start (each week = 7 days)
                          DateTime startOfWeek = monthStart.AddDays((fromWeek.Value - 1) * 7);
                          DateTime endOfWeek = monthStart.AddDays((toWeek.Value * 7) - 1);

                          // Limit to month's end
                          DateTime monthEnd = new DateTime(weeklyYear.Value, weeklyMonth.Value, DateTime.DaysInMonth(weeklyYear.Value, weeklyMonth.Value));
                          if (endOfWeek > monthEnd) endOfWeek = monthEnd;

                          int dayCount = (endOfWeek - startOfWeek).Days + 1;

                          startDate = startOfWeek;
                          endDate = endOfWeek;

                          ViewBag.WeeklyYear = weeklyYear;
                          ViewBag.WeeklyMonth = weeklyMonth;
                          ViewBag.FromWeek = fromWeek;
                          ViewBag.ToWeek = toWeek;
                          ViewBag.WeekStartDate = startDate;
                          ViewBag.WeekEndDate = endDate;
                          ViewBag.WeekDayCount = dayCount;
                      }

                      // ========== MONTHLY FILTER ==========
                      else if (filter.Equals("Monthly", StringComparison.OrdinalIgnoreCase))
                      {
                          monthlyYear ??= DateTime.Now.Year;
                          fromMonth ??= 1;
                          toMonth ??= DateTime.Now.Month;

                          startDate = new DateTime(monthlyYear.Value, fromMonth.Value, 1);
                          endDate = new DateTime(monthlyYear.Value, toMonth.Value, DateTime.DaysInMonth(monthlyYear.Value, toMonth.Value));

                          int monthCount = (toMonth.Value - fromMonth.Value) + 1;
                          int dayCount = (endDate - startDate).Days + 1;

                          ViewBag.MonthCount = monthCount;
                          ViewBag.DayCount = dayCount;
                          ViewBag.MonthlyYear = monthlyYear;
                          ViewBag.FromMonth = fromMonth;
                          ViewBag.ToMonth = toMonth;
                      }

                      // ========== CUSTOM DATE FILTER ==========
                      else if (filter.Equals("Custom", StringComparison.OrdinalIgnoreCase))
                      {
                          string customFrom = Request.Query["customFromDate"];
                          string customTo = Request.Query["customToDate"];

                          if (!string.IsNullOrEmpty(customFrom) && !string.IsNullOrEmpty(customTo))
                          {
                              startDate = DateTime.Parse(customFrom);
                              endDate = DateTime.Parse(customTo);
                          }
                          else
                          {
                              throw new Exception("Please select both From and To dates.");
                          }

                          ViewBag.CustomFromDate = startDate.ToString("yyyy-MM-dd");
                          ViewBag.CustomToDate = endDate.ToString("yyyy-MM-dd");
                      }


                      // ========== YEARLY FILTER ==========
                      else
                      {
                          fromYear ??= DateTime.Now.Year;
                          toYear ??= DateTime.Now.Year;

                          startDate = new DateTime(fromYear.Value, 1, 1);
                          endDate = new DateTime(toYear.Value, 12, 31);

                          ViewBag.FromYear = fromYear;
                          ViewBag.ToYear = toYear;
                      }

                      // ✅ Normalize Police Station
                      string psParam = (policeStation == "ALL POLICESTATIONS" || string.IsNullOrWhiteSpace(policeStation))
                                       ? "All"
                                       : policeStation;

                      // ✅ Fetch Report Data
                      reportList = FetchReportData(startDate, endDate, psParam);

                      // ✅ Add Total Summary Row
                      if (reportList.Count > 0)
                      {
                          var total = new HomeModel
                          {
                              PSCode = "TOTAL",
                              PSName = "TOTAL",
                              IIF1_FIR = reportList.Sum(x => x.IIF1_FIR),
                              IIF2_CrimeDetails = reportList.Sum(x => x.IIF2_CrimeDetails),
                              IIF3_Arrest = reportList.Sum(x => x.IIF3_Arrest),
                              IIF4_Seizure = reportList.Sum(x => x.IIF4_Seizure),
                              IIF5_FinalForm = reportList.Sum(x => x.IIF5_FinalForm),
                              // 60-Day BNS totals
                              TotalCases60Days = reportList.Sum(x => x.TotalCases60Days),
                              TotalCasesCompleted60Days = reportList.Sum(x => x.TotalCasesCompleted60Days),
                              ChargesheetWithin60Days = reportList.Sum(x => x.ChargesheetWithin60Days),
                              ChargesheetBeyond60Days = reportList.Sum(x => x.ChargesheetBeyond60Days),
                              TotalChargesheet60Days = reportList.Sum(x => x.TotalChargesheet60Days),
                              PendingCases60Days = reportList.Sum(x => x.PendingCases60Days),

                              // 90-Day BNS totals
                              TotalCases90Days = reportList.Sum(x => x.TotalCases90Days),
                              TotalCasesCompleted90Days = reportList.Sum(x => x.TotalCasesCompleted90Days),
                              ChargesheetWithin90Days = reportList.Sum(x => x.ChargesheetWithin90Days),
                              ChargesheetBeyond90Days = reportList.Sum(x => x.ChargesheetBeyond90Days),
                              TotalChargesheet90Days = reportList.Sum(x => x.TotalChargesheet90Days),
                              PendingCases90Days = reportList.Sum(x => x.PendingCases90Days)
                          };

                          reportList.Add(total);
                      }
                  }

                  // 👇 Create a separate list ONLY for chart (exclude TOTAL)
                  var chartList = reportList
                                  .Where(m => m.PSName.ToUpper() != "TOTAL")
                                  .ToList();

                  // ✅ Common ViewBag Values
                  ViewBag.Filter = filter;
                  ViewBag.StartDate = filterApplied ? startDate.ToString("yyyy-MM-dd") : null;
                  ViewBag.EndDate = filterApplied ? endDate.ToString("yyyy-MM-dd") : null;

                  // ✅ Chart Data (use chartList)
                  ViewBag.ChartLabels = JsonConvert.SerializeObject(chartList.Select(m => m.PSName));
                  ViewBag.IIF1Data = JsonConvert.SerializeObject(chartList.Select(m => m.IIF1_FIR));
                  ViewBag.IIF2Data = JsonConvert.SerializeObject(chartList.Select(m => m.IIF2_CrimeDetails));
                  ViewBag.IIF3Data = JsonConvert.SerializeObject(chartList.Select(m => m.IIF3_Arrest));
                  ViewBag.IIF4Data = JsonConvert.SerializeObject(chartList.Select(m => m.IIF4_Seizure));
                  ViewBag.IIF5Data = JsonConvert.SerializeObject(chartList.Select(m => m.IIF5_FinalForm));
                  ViewBag.Case60Days = JsonConvert.SerializeObject(chartList.Select(m => m.TotalCases60Days));
                  ViewBag.Case90Days = JsonConvert.SerializeObject(chartList.Select(m => m.TotalCases90Days));


                  return View(reportList);
              }
              catch (Exception ex)
              {
                  ViewBag.ErrorMessage = "Error loading report data: " + ex.Message;
                  return View(new List<HomeModel>());
              }
          }*/




        // ========================== POLICE STATION LIST ==========================
        private List<string> GetPoliceStations()
        {
            var stations = new List<string> { "ALL POLICESTATIONS" }; // Default option
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using (var conn = new SqlConnection(connStr))
                using (var cmd = new SqlCommand("SELECT ps_name FROM Puducherry_PS_Name ORDER BY ps_name", conn))
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string psName = reader["ps_name"]?.ToString()?.Trim();
                            if (!string.IsNullOrEmpty(psName))
                                stations.Add(psName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading Police Stations: {ex.Message}");
            }

            return stations;
        }

        // ========================== FETCH REPORT DATA ==========================
        private List<HomeModel> FetchReportData(DateTime startDate, DateTime endDate, string policeStation)
        {
            var list = new List<HomeModel>();
            string connStr = _configuration.GetConnectionString("ReportsDB");
            endDate = endDate.Date.AddDays(1).AddMilliseconds(-3);
            string query = @"
                SELECT 
    ps.PS_CODE,
    ps.PS_NAME,
    COALESCE(iif1.IIF1_BNS, 0) AS IIF1_FIR,
    COALESCE(iif2.IIF2_CrimeDetails, 0) AS IIF2_CrimeDetails,
    COALESCE(iif3.IIF3_Arrest, 0) AS IIF3_Arrest,
    COALESCE(iif4.IIF4_Seizure, 0) AS IIF4_Seizure,
    COALESCE(iif5.IIF5_FinalForm, 0) AS IIF5_FinalForm,
    -- 60-day BNS output
COALESCE(bns.BNS_cases_registered, 0) AS TotalCases60Days,
COALESCE(bns.Cases_60days, 0) AS TotalCasesCompleted60Days,
COALESCE(bns.BNS_60days_out_of_column3, 0) AS ChargesheetWithin60Days,
COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS ChargesheetBeyond60Days,
COALESCE(bns.BNS_chargesheet_registered, 0) AS TotalChargesheet60Days,
COALESCE(bns.Cases_pending_60days, 0) AS PendingCases60Days,

-- 90-day BNS output
COALESCE(bns90.Total_Cases, 0) AS TotalCases90Days,
COALESCE(bns90.Cases_90days, 0) AS TotalCasesCompleted90Days,
COALESCE(bns90.BNS_90days, 0) AS ChargesheetWithin90Days,
COALESCE(bns90.BNS_beyond_90days, 0) AS ChargesheetBeyond90Days,
COALESCE(bns90.BNS_chargesheet_registered, 0) AS TotalChargesheet90Days,
COALESCE(bns90.Pending_Chargesheet, 0) AS PendingCases90Days

FROM Puducherry_PS_Name ps

LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1_BNS
    FROM t_fir_registration fir
    INNER JOIN m_state ms 
        ON ms.STATE_CD = fir.STATE_CD 
       AND ms.LANG_CD = 99
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tca.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.ACT_CD = 4375
    GROUP BY fir.PS_CD
) iif1 ON iif1.PS_CODE = ps.PS_CODE


-----------------------------------------------------------
--  IIF2 : CRIME DETAIL ENTRIES
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT cd.FIR_REG_NUM) AS IIF2_CrimeDetails
    FROM t_crime_detail cd
    INNER JOIN t_fir_registration fir 
        ON cd.FIR_REG_NUM = fir.FIR_REG_NUM
    INNER JOIN t_crime_act_section tca
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tca.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.ACT_CD = 4375
      AND cd.RECORD_STATUS <> 'D'
      AND RIGHT(CAST(cd.crm_detail_srno AS CHAR), 3) <> '000'
    GROUP BY fir.PS_CD
) iif2 ON iif2.PS_CODE = ps.PS_CODE


-----------------------------------------------------------
--  IIF3 : ARREST MEMO
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD,
        COUNT(DISTINCT tam.accused_srno) AS IIF3_Arrest
    FROM t_arrest_memo tam
    INNER JOIN t_fir_registration fir 
        ON fir.FIR_REG_NUM = tam.FIR_REG_NUM
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tca.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.ACT_CD = 4375
      AND tam.RECORD_STATUS <> 'D'
    GROUP BY fir.PS_CD
) iif3 ON iif3.PS_CD = ps.PS_CODE


-----------------------------------------------------------
--  IIF4 : SEIZURE MEMO
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT tsm.seizure_num) AS IIF4_Seizure
    FROM t_seizure_memo tsm
    INNER JOIN t_fir_registration fir 
        ON fir.FIR_REG_NUM = tsm.FIR_REG_NUM
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tca.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.ACT_CD = 4375
      AND tsm.RECORD_STATUS <> 'D'
    GROUP BY fir.PS_CD
) iif4 ON iif4.PS_CODE = ps.PS_CODE


-----------------------------------------------------------
--  IIF5 : FINAL REPORT FILED
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS IIF5_FinalForm
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tca.RECORD_STATUS <> 'D'
    INNER JOIN t_final_report tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tfr.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.ACT_CD = 4375
    GROUP BY fir.PS_CD
) iif5 ON iif5.PS_CODE = ps.PS_CODE



-- ✅ 60-day BNS logic
LEFT JOIN (
SELECT 
        st.STATE AS STATE,
        fir.PS_CD AS PS_CODE,

        -- Total FIRs registered
        COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,

        -- Cases completed 60 days
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
            THEN fir.FIR_REG_NUM 
        END) AS Cases_60days,

        -- Chargesheet completed within 60 days
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_60days_out_of_column3,

        -- Chargesheet completed Beyond 60 days
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_beyond_60days_out_of_column3,

        -- Total Chargesheet Registered
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,

        COUNT(DISTINCT fir.FIR_REG_NUM) - COUNT(DISTINCT tfr.FIR_REG_NUM) AS Cases_pending_60days

    FROM t_fir_registration fir

    JOIN m_state st 
         ON st.STATE_CD = fir.STATE_CD 
        AND st.lang_cd = 99

    JOIN t_crime_act_section tcas 
         ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tcas.RECORD_STATUS <> 'D'

    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        GROUP BY FIR_REG_NUM
    ) tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

    LEFT JOIN t_court_disposal tcd
        ON tcd.fir_reg_num = fir.fir_reg_num
       AND tcd.record_status <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM NOT IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE SECTION_CD IN (
                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343',
                '4375-80(2)','4375-89','4375-90(2)'
            )
            AND RECORD_STATUS <> 'D'
      )
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE act_cd = '4375'
              AND RECORD_STATUS <> 'D'
      )

    GROUP BY st.STATE, fir.PS_CD) bns ON bns.PS_CODE = ps.PS_CODE

LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,

        -- Total FIRs registered
        COUNT(DISTINCT fir.FIR_REG_NUM) AS Total_Cases,

        -- Cases that completed 90 days
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, @EndDate) >= 90 
            THEN fir.FIR_REG_NUM 
        END) AS Cases_90days,

        -- Chargesheet completed within 90 days
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, @EndDate) >= 90
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_90days,

        -- Chargesheet completed beyond 90 days
        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, @EndDate) >= 90
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_beyond_90days,

        -- Total Chargesheet Registered
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,

        -- Pending Chargesheet (FIRs 90+ days with NO chargesheet yet)
        COUNT(DISTINCT CASE WHEN tfr.FIR_REG_NUM IS NULL THEN fir.FIR_REG_NUM END) AS Pending_Chargesheet

    FROM t_fir_registration fir
    JOIN m_state st 
        ON st.STATE_CD = fir.STATE_CD AND st.LANG_CD = 99
    JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'

    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

    LEFT JOIN t_court_disposal tcd 
        ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcd.RECORD_STATUS <> 'D'

    -- =======================
    -- Apply date filter
    -- =======================
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate

      -- =======================
      -- Apply BNS section filter
      -- =======================
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE SECTION_CD IN (
              '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
              '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
              '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
              '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
              '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)',
              '4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
              '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
              '4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152',
              '4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
              '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
              '4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
              '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)',
              '4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
              '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)',
              '4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
            ) 
            AND RECORD_STATUS <> 'D'
      )

    GROUP BY fir.PS_CD
) bns90 ON bns90.PS_CODE = ps.PS_CODE



WHERE (@PSName = 'All' OR ps.PS_NAME = @PSName)
ORDER BY ps.PS_CODE;";

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                // Normalize "ALL POLICESTATIONS" to "All" for SQL
                if (policeStation == "ALL POLICESTATIONS")
                    policeStation = "All";

                cmd.Parameters.AddWithValue("@StartDate", startDate);
                cmd.Parameters.AddWithValue("@EndDate", endDate);
                cmd.Parameters.AddWithValue("@PSName", policeStation);
                cmd.CommandTimeout = 2500;

                try
                {
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new HomeModel
                            {
                                PSCode = reader["PS_CODE"]?.ToString() ?? "",
                                PSName = reader["PS_NAME"]?.ToString() ?? "",
                                IIF1_FIR = reader["IIF1_FIR"] == DBNull.Value ? 0 : Convert.ToInt32(reader["IIF1_FIR"]),
                                IIF2_CrimeDetails = reader["IIF2_CrimeDetails"] == DBNull.Value ? 0 : Convert.ToInt32(reader["IIF2_CrimeDetails"]),
                                IIF3_Arrest = reader["IIF3_Arrest"] == DBNull.Value ? 0 : Convert.ToInt32(reader["IIF3_Arrest"]),
                                IIF4_Seizure = reader["IIF4_Seizure"] == DBNull.Value ? 0 : Convert.ToInt32(reader["IIF4_Seizure"]),
                                IIF5_FinalForm = reader["IIF5_FinalForm"] == DBNull.Value ? 0 : Convert.ToInt32(reader["IIF5_FinalForm"]),
                                TotalCases60Days = reader["TotalCases60Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TotalCases60Days"]),
                                TotalCasesCompleted60Days = reader["TotalCasesCompleted60Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TotalCasesCompleted60Days"]),
                                ChargesheetWithin60Days = reader["ChargesheetWithin60Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ChargesheetWithin60Days"]),
                                ChargesheetBeyond60Days = reader["ChargesheetBeyond60Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ChargesheetBeyond60Days"]),
                                TotalChargesheet60Days = reader["TotalChargesheet60Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TotalChargesheet60Days"]),
                                PendingCases60Days = reader["PendingCases60Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PendingCases60Days"]),

                                TotalCases90Days = reader["TotalCases90Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TotalCases90Days"]),
                                TotalCasesCompleted90Days = reader["TotalCasesCompleted90Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TotalCasesCompleted90Days"]),
                                ChargesheetWithin90Days = reader["ChargesheetWithin90Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ChargesheetWithin90Days"]),
                                ChargesheetBeyond90Days = reader["ChargesheetBeyond90Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ChargesheetBeyond90Days"]),
                                TotalChargesheet90Days = reader["TotalChargesheet90Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["TotalChargesheet90Days"]),
                                PendingCases90Days = reader["PendingCases90Days"] == DBNull.Value ? 0 : Convert.ToInt32(reader["PendingCases90Days"])

                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error executing FetchReportData: " + ex.Message);
                }
            }

            return list;
        }

        // ========================== CLICK TO DRILL (SELECT *) ==========================
        [HttpGet]
        public IActionResult Details(string psCode, string column, DateTime startDate, DateTime endDate)
        {
            var result = new List<Dictionary<string, object>>();
            string connStr = _configuration.GetConnectionString("ReportsDB");
            endDate = endDate.Date.AddDays(1).AddMilliseconds(-3);
            string query = "";

            switch (column)
            {
                case "IIF1_FIR":
                    query = @"
                        SELECT DISTINCT 
    CAST(fir.FIR_SRNO AS VARCHAR(50)) + '/' + RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,
    FIR.GD_NUM,
    FIR.ASSIGNED_IO_CD, 
    FIR.RECORD_STATUS, 
    CONVERT(VARCHAR(10), FIR.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON_DATE,
    CONVERT(VARCHAR(10), FIR.REG_DT, 105) AS REG_DT_DATE
FROM t_fir_registration fir
WHERE fir.PS_CD = @PSCode
  AND fir.RECORD_CREATED_ON BETWEEN @StartDate AND @EndDate
  AND EXISTS (
      SELECT 1 
      FROM t_crime_act_section tcas
      WHERE tcas.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tcas.SECTION_CD LIKE '4375-%'
  );";
                    break;

                case "IIF2_CrimeDetails":
                    query = @"
                        SELECT DISTINCT 
                            CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,CD.CRM_DETAIL_SRNO, CD.IO_RANK, CD.IO_NAME, CONVERT(VARCHAR(10), FIR.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON_DATE,
    CONVERT(VARCHAR(10), FIR.REG_DT, 105) AS REG_DT_DATE
                        FROM t_crime_detail cd
                        INNER JOIN t_fir_registration fir
                            ON cd.FIR_REG_NUM = fir.FIR_REG_NUM
                        INNER JOIN t_crime_act_section tca
                            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tca.RECORD_STATUS <> 'D'
                        WHERE fir.PS_CD = @PSCode
                          AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND tca.ACT_CD = 4375
                          AND cd.RECORD_STATUS <> 'D'
                          AND RIGHT(CAST(cd.crm_detail_srno AS CHAR), 3) <> '000'
                        ORDER BY fir_srno;";
                    break;

                case "IIF3_Arrest":
                    query = @"
                        SELECT DISTINCT 
                            CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO, TAM.ACCUSED_SRNO, TAM.FIRST_NAME AS ACCUSED_NAME, TAM.IS_ARRESTED_SURRENDER as ARRESTED_SURRENDER ,CONVERT(VARCHAR(10), TAM.ARREST_SURRENDER_DT, 105) AS ARREST_SURRENDER_DT,
    CONVERT(VARCHAR(10),  TAM.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON
                        FROM t_arrest_memo tam
                        INNER JOIN t_fir_registration fir
                            ON fir.FIR_REG_NUM = tam.FIR_REG_NUM
                        INNER JOIN t_crime_act_section tca
                            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tca.RECORD_STATUS <> 'D'
                        WHERE fir.PS_CD = @PSCode
                          AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND tca.ACT_CD = 4375
                          AND tam.RECORD_STATUS <> 'D'
                        ORDER BY fir_srno;";
                    break;

                case "IIF4_Seizure":
                    query = @"
                        SELECT DISTINCT 
                             CAST(fir.FIR_SRNO AS VARCHAR(50)) + '/' + RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO, TSM.SEIZURE_NUM, TSM.IO_RANK, TSM.IO_NAME, TSM.SEIZURE_PLACE, TSM.PROP_SEIZED_DETAILS,CONVERT(VARCHAR(10), TSM.SEIZURE_DT, 105) AS SEIZURE_DT,
    CONVERT(VARCHAR(10),   TSM.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON
                        FROM t_seizure_memo tsm
                        INNER JOIN t_fir_registration fir
                            ON fir.FIR_REG_NUM = tsm.FIR_REG_NUM
                        INNER JOIN t_crime_act_section tca
                            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tca.RECORD_STATUS <> 'D'
                        WHERE fir.PS_CD = @PSCode
                          AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND tca.ACT_CD = 4375
                          AND tsm.RECORD_STATUS <> 'D'
                        ORDER BY fir_srno;";
                    break;

                case "IIF5_FinalForm":
                    query = @"
                        SELECT DISTINCT 
                           CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,TFR.CHARGSHEET_OR_NOT,TFR.IO_RANK, TFR.IO_NAME,
        CONVERT(VARCHAR(10), TFR.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON, CONVERT(VARCHAR(10),   TFR.CHARGESHEET_DT, 105) AS CHARGESHEET_DT
                        FROM t_final_report tfr
                        INNER JOIN t_fir_registration fir
                            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tfr.RECORD_STATUS <> 'D'
                        INNER JOIN t_crime_act_section tca
                            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tca.RECORD_STATUS <> 'D'
                        WHERE fir.PS_CD = @PSCode
                          AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND tca.ACT_CD = 4375
                        ORDER BY fir_srno;";
                    break;

                case "TotalCases60Days":
                    query = @"
                        SELECT DISTINCT 
                           CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,FIR.GD_NUM,FIR.ASSIGNED_IO_CD, FIR.RECORD_STATUS,CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT
                        FROM t_fir_registration fir
                        LEFT JOIN (
                                SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                FROM t_final_report
                                GROUP BY FIR_REG_NUM
                            ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                        JOIN t_crime_act_section tcas 
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        WHERE 
                            fir.PS_CD = @PSCode
                            AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                            AND fir.FIR_REG_NUM NOT IN (
                                SELECT DISTINCT FIR_REG_NUM 
                                FROM t_crime_act_section
                                WHERE SECTION_CD IN (
                                    '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                                    '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                    '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                                    '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                    '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                                    '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                                    '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                                    '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                                    '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                                    '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
                                )
                                AND RECORD_STATUS <> 'D'
                            )
                            AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM 
                                FROM t_crime_act_section 
                                WHERE act_cd = '4375' AND RECORD_STATUS <> 'D'
                            );";
                    break;


                case "TotalCasesCompleted60Days":
                    query = @"
                        SELECT DISTINCT CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,FIR.GD_NUM,FIR.ASSIGNED_IO_CD, FIR.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT 
                            FROM t_fir_registration fir

                            JOIN m_state st 
                                 ON st.STATE_CD = fir.STATE_CD 
                                AND st.lang_cd = 99

                            JOIN t_crime_act_section tcas 
                                 ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                                AND tcas.RECORD_STATUS <> 'D'

                            LEFT JOIN (
                                SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                FROM t_final_report
                                GROUP BY FIR_REG_NUM
                            ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                            LEFT JOIN t_court_disposal tcd ON tcd.fir_reg_num = fir.fir_reg_num
                               AND tcd.record_status <> 'D'
                            WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                              AND fir.PS_CD = @PSCode
                              AND fir.FIR_REG_NUM NOT IN (
                                    SELECT DISTINCT FIR_REG_NUM
                                    FROM t_crime_act_section
                                    WHERE SECTION_CD IN (
                                        '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                                        '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                        '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                                        '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                        '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                                        '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                                        '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                                        '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                                        '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                                        '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343',
                                        '4375-80(2)','4375-89','4375-90(2)'
                                    ) AND RECORD_STATUS <> 'D') AND fir.FIR_REG_NUM IN ( SELECT DISTINCT FIR_REG_NUM FROM t_crime_act_section WHERE act_cd = '4375' AND RECORD_STATUS <> 'D'
                            )ORDER BY fir_srno";
                    break;

                case "ChargesheetWithin60Days":
                    query = @"
                        SELECT DISTINCT 
                            CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,FIR.GD_NUM,FIR.ASSIGNED_IO_CD, FIR.RECORD_STATUS,CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT  
                        FROM t_fir_registration fir
                        LEFT JOIN (
                            -- Get the earliest chargesheet date for each FIR
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                        JOIN t_crime_act_section tcas 
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        WHERE 
                            fir.PS_CD = @PSCode
                            AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                            -- Exclude FIRs with these sections
                            AND fir.FIR_REG_NUM NOT IN (
                                SELECT DISTINCT FIR_REG_NUM 
                                FROM t_crime_act_section
                                WHERE SECTION_CD IN (
                                    '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                                    '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                    '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                                    '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                    '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                                    '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                                    '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                                    '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                                    '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                                    '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
                                )
                                AND RECORD_STATUS <> 'D'
                            )

                            AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM 
                                FROM t_crime_act_section 
                                WHERE act_cd = '4375' AND RECORD_STATUS <> 'D'
                            )

                            AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                            AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60;";
                    break;

                case "ChargesheetBeyond60Days":
                    query = @"SELECT DISTINCT 
                        CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,FIR.GD_NUM,FIR.ASSIGNED_IO_CD, FIR.RECORD_STATUS,CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT    
                    FROM t_fir_registration fir
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    JOIN t_crime_act_section tcas 
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE 
                        fir.PS_CD = @PSCode
                        AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                        AND fir.FIR_REG_NUM NOT IN (
                            SELECT DISTINCT FIR_REG_NUM 
                            FROM t_crime_act_section
                            WHERE SECTION_CD IN (
                                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                                '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                                '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                                '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                                '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                                '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                                '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                                '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
                            )
                            AND RECORD_STATUS <> 'D'
                        )
                        AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM 
                            FROM t_crime_act_section 
                            WHERE act_cd = '4375' AND RECORD_STATUS <> 'D'
                        )
                        -- ✅ 60 days beyond chargesheet
                        AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                        AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60;";
                    break;

                case "TotalChargesheet60Days":
                    query = @"
                        SELECT DISTINCT CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,FIR.GD_NUM,FIR.ASSIGNED_IO_CD, FIR.RECORD_STATUS,CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT   
                        FROM t_fir_registration fir

                        JOIN m_state st 
                             ON st.STATE_CD = fir.STATE_CD 
                            AND st.lang_cd = 99

                        JOIN t_crime_act_section tcas 
                             ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND tcas.RECORD_STATUS <> 'D'

                        -- CHANGE LEFT JOIN → INNER JOIN
                        JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr 
                            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        LEFT JOIN t_court_disposal tcd
                            ON tcd.fir_reg_num = fir.fir_reg_num
                           AND tcd.record_status <> 'D'

                        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND fir.PS_CD = @PSCode

                        -- Exclusion List
                          AND fir.FIR_REG_NUM NOT IN (
                                SELECT DISTINCT FIR_REG_NUM
                                FROM t_crime_act_section
                                WHERE SECTION_CD IN (
                                    '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                                    '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)',
                                    '4375-111(7)','4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)',
                                    '4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)',
                                    '4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)','4375-143(3)','4375-143(4)',
                                    '4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147','4375-148','4375-149',
                                    '4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178','4375-179',
                                    '4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                                    '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)',
                                    '4375-317(4)','4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)',
                                    '4375-331(7)','4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                                    '4375-343','4375-80(2)','4375-89','4375-90(2)'
                                )
                                AND RECORD_STATUS <> 'D'
                          )

                        -- Must belong to ACT 4375
                          AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM
                                FROM t_crime_act_section
                                WHERE act_cd = '4375'
                                  AND RECORD_STATUS <> 'D'
                          );";
                    break;

                case "PendingCases60Days":
                    query = @"
                        SELECT DISTINCT 
    CAST(FIR.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(FIR.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,
    FIR.GD_NUM,
    FIR.ASSIGNED_IO_CD,
    FIR.RECORD_STATUS,
CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT

FROM t_fir_registration fir

JOIN m_state st 
    ON st.STATE_CD = fir.STATE_CD 
   AND st.lang_cd = 99

JOIN t_crime_act_section tcas 
    ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
   AND tcas.RECORD_STATUS <> 'D'

-- Get earliest chargesheet date (if any)
LEFT JOIN (
    SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
    FROM t_final_report
    GROUP BY FIR_REG_NUM
) tfr
    ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
  AND fir.PS_CD = @PSCode

  -- Exclude special sections
  AND NOT EXISTS (
      SELECT 1
      FROM t_crime_act_section tcs
      WHERE tcs.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tcs.SECTION_CD IN (
            '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
            '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
            '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
            '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)',
            '4375-140(1)','4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)',
            '4375-145','4375-147','4375-148','4375-149','4375-152','4375-153',
            '4375-156','4375-158','4375-159','4375-160',
            '4375-178','4375-179','4375-181','4375-230(1)','4375-230(2)',
            '4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
            '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)',
            '4375-317(3)','4375-317(4)','4375-326(g)','4375-327(2)',
            '4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
            '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)',
            '4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
        )
        AND tcs.RECORD_STATUS <> 'D'
  )

  -- Only BNS Act 4375
  AND EXISTS (
      SELECT 1
      FROM t_crime_act_section tcs2
      WHERE tcs2.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tcs2.act_cd = '4375'
        AND tcs2.RECORD_STATUS <> 'D'
  )

  -- Only Pending FIRs (no chargesheet)
  AND tfr.FIR_REG_NUM IS NULL

ORDER BY REG_DT;";
                    break;



                case "TotalCases90Days":
                    query = @"
                        SELECT DISTINCT
                            CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(FIR.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,FIR.GD_NUM,FIR.ASSIGNED_IO_CD, FIR.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT  
                        FROM t_fir_registration fir

                        -- Join with final report to get earliest chargesheet date
                        LEFT JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        -- Join crime act sections with required sections
                        JOIN t_crime_act_section tcas 
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tcas.SECTION_CD IN (
                               '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                               '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                               '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                               '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                               '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                               '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                               '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                               '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                               '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                               '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
                           )
                           AND tcas.RECORD_STATUS <> 'D'

                        WHERE 
                            fir.PS_CD = @PSCode
                            AND fir.REG_DT BETWEEN @StartDate AND @EndDate;";
                    break;

                case "TotalCasesCompleted90Days":
                    query = @"SELECT distinct CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,fir.GD_NUM,fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT 
                        FROM t_fir_registration fir

                        JOIN m_state st 
                            ON st.STATE_CD = fir.STATE_CD 
                           AND st.LANG_CD = 99

                        JOIN t_crime_act_section tcas 
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
                           AND tcas.RECORD_STATUS <> 'D'

                        LEFT JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr 
                            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        LEFT JOIN t_court_disposal tcd 
                            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM 
                           AND tcd.RECORD_STATUS <> 'D'

                        WHERE 1=1

                          -- Date range
                          AND fir.REG_DT BETWEEN @StartDate AND @EndDate

                          -- PS filter
                          AND fir.PS_CD = @PSCode

                          -- Required BNS sections
                          AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM
                                FROM t_crime_act_section
                                WHERE SECTION_CD IN (
                                  '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                  '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                  '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                  '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
                                  '4375-113(5)','4375-113(6)','4375-113(7)',
                                  '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)',
                                  '4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)',
                                  '4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)',
                                  '4375-145','4375-147','4375-148','4375-149','4375-152',
                                  '4375-153','4375-156','4375-158','4375-159','4375-160',
                                  '4375-178','4375-179','4375-181',
                                  '4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
                                  '4375-260(a)','4375-263(e)',
                                  '4375-309(4)','4375-309(6)',
                                  '4375-310(6)','4375-310(2)','4375-310(3)',
                                  '4375-317(3)','4375-317(4)',
                                  '4375-326(g)','4375-327(2)',
                                  '4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                                  '4375-332(a)',
                                  '4375-338','4375-339',
                                  '4375-341(1)','4375-341(4)',
                                  '4375-342(1)','4375-343',
                                  '4375-80(2)','4375-89','4375-90(2)'
                                )
                                AND RECORD_STATUS <> 'D'
                          )

                          -- ✅ 90-days condition moved to WHERE
                          AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90;";
                    break;

                case "ChargesheetWithin90Days":
                    query = @"
                        SELECT distinct CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,fir.GD_NUM,fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT 
                        FROM t_fir_registration fir

                        JOIN m_state st 
                            ON st.STATE_CD = fir.STATE_CD 
                           AND st.LANG_CD = 99

                        JOIN t_crime_act_section tcas 
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
                           AND tcas.RECORD_STATUS <> 'D'

                        LEFT JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr 
                            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        LEFT JOIN t_court_disposal tcd 
                            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
                           AND tcd.RECORD_STATUS <> 'D'

                        WHERE 1=1
                            -- Date range
                            AND fir.REG_DT BETWEEN @StartDate AND @EndDate

                            -- ✅ PS Code added
                            AND fir.PS_CD = @PSCode

                            -- Required Sections
                            AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM
                                FROM t_crime_act_section
                                WHERE SECTION_CD IN (
                                  '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                  '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                  '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                  '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
                                  '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)',
                                  '4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                  '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
                                  '4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152',
                                  '4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                                  '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
                                  '4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
                                  '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)',
                                  '4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                                  '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)',
                                  '4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
                                )
                                AND RECORD_STATUS <> 'D'
                            )

                            AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90   
                            AND tfr.CHARGESHEET_DT IS NOT NULL                   
                            AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90;  ";
                    break;

                case "ChargesheetBeyond90Days":
                    query = @"
                    SELECT 
                        CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,fir.GD_NUM,fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT 
                    FROM t_fir_registration fir
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    JOIN t_crime_act_section tcas 
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                       AND tcas.SECTION_CD IN (
                           '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                           '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                           '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                           '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                           '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                           '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                           '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                           '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                           '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                           '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
                       )
                       AND tcas.RECORD_STATUS <> 'D'
                       AND tcas.FIR_REG_NUM IS NOT NULL
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
                    ORDER BY fir.FIR_REG_NUM;";
                    break;

                case "TotalChargesheet90Days":
                    query = @"
                        SELECT DISTINCT CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,fir.GD_NUM,fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT  
                        FROM t_fir_registration fir
                        JOIN m_state st 
                                ON st.STATE_CD = fir.STATE_CD 
                               AND st.LANG_CD = 99
                        JOIN t_crime_act_section tcas 
                                ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
                               AND tcas.RECORD_STATUS <> 'D'

                        LEFT JOIN (
                                SELECT 
                                    FIR_REG_NUM, 
                                    MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                FROM t_final_report
                                GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        LEFT JOIN t_court_disposal tcd 
                                ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
                               AND tcd.RECORD_STATUS <> 'D'

                        WHERE 
                              fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND fir.PS_CD = @PSCode
  
                          -- FIR must exist in final report (NOT NULL)
                          AND tfr.FIR_REG_NUM IS NOT NULL
  
                          -- BNS sections filter
                          AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM
                                FROM t_crime_act_section
                                WHERE SECTION_CD IN (
                                    '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                    '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                    '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                                    '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
                                    '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)',
                                    '4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)',
                                    '4375-139(2)','4375-140(1)','4375-140(2)','4375-143(3)',
                                    '4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)',
                                    '4375-145','4375-147','4375-148','4375-149','4375-152',
                                    '4375-153','4375-156','4375-158','4375-159','4375-160',
                                    '4375-178','4375-179','4375-181','4375-230(1)','4375-230(2)',
                                    '4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                                    '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)',
                                    '4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)',
                                    '4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)',
                                    '4375-331(7)','4375-332(a)','4375-338','4375-339','4375-341(1)',
                                    '4375-341(4)','4375-342(1)','4375-343','4375-80(2)',
                                    '4375-89','4375-90(2)'
                                )
                                AND RECORD_STATUS <> 'D'
                          );";
                    break;

                case "PendingCases90Days":
                    query = @"
SELECT distinct CAST(fir.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,fir.GD_NUM,fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10),  FIR.RECORD_CREATED_ON, 105) AS  RECORD_CREATED, CONVERT(VARCHAR(10),   FIR.REG_DT, 105) AS REG_DT 
FROM t_fir_registration fir
JOIN m_state st 
    ON st.STATE_CD = fir.STATE_CD 
   AND st.LANG_CD = 99
JOIN t_crime_act_section tcas 
    ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
   AND tcas.RECORD_STATUS <> 'D'
LEFT JOIN (
    SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
    FROM t_final_report
    GROUP BY FIR_REG_NUM
) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
LEFT JOIN t_court_disposal tcd 
    ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
   AND tcd.RECORD_STATUS <> 'D'
WHERE 
      fir.REG_DT BETWEEN @StartDate AND @EndDate
  AND fir.PS_CD = @PSCode
  AND tfr.CHARGESHEET_DT IS NULL 
  AND fir.FIR_REG_NUM IN (
        SELECT DISTINCT FIR_REG_NUM
        FROM t_crime_act_section
        WHERE SECTION_CD IN (
          '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
          '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
          '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
          '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
          '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)',
          '4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
          '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
          '4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152',
          '4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
          '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
          '4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
          '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)',
          '4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
          '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)',
          '4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
        )
        AND RECORD_STATUS <> 'D'
  );
                        ";
                    break;

                default:
                    query = @"
        SELECT * 
        FROM t_fir_registration 
        WHERE PS_CD = @PSCode 
          AND RECORD_CREATED_ON BETWEEN @StartDate AND @EndDate;";
                    break;

            }

            using (SqlConnection conn = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@PSCode", psCode);
                cmd.Parameters.AddWithValue("@StartDate", startDate);
                cmd.Parameters.AddWithValue("@EndDate", endDate);
                cmd.CommandTimeout = 1500;
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var row = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++)
                            row[reader.GetName(i)] = reader[i];
                        result.Add(row);
                    }
                }
            }

            ViewBag.PSCode = psCode;
            ViewBag.Column = column;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;

            return View("Details", result);
        }



    }


}
