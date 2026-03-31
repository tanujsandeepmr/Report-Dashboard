using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Globalization;

namespace ReportsApp.Controllers
{
    public class PragatiForm9Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm9Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;

            ViewBag.SelectedYear = currentYear;
            ViewBag.SelectedMonth = currentMonth;

            var model = new PragatiForm9Model();
            LoadData(model, currentYear, currentMonth);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = new PragatiForm9Model();
            LoadData(model, year, month);

            return View(model);
        }

        private void LoadData(PragatiForm9Model model, int year, int month)
        {
            string connStr = _configuration.GetConnectionString("ReportsDB");
            using var conn = new SqlConnection(connStr);
            conn.Open();

            // Correct date range: From 1st of this month to 1st of next month
            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1);

            model.TotalFIRSubmitted = ExecuteCount(conn, @"
                SELECT COUNT(DISTINCT FIR_REG_NUM)
                FROM t_fir_registration
                WHERE RECORD_CREATED_ON >= @StartDate AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);

            model.TotalPropertyFormsFilled = ExecuteCount(conn, @"
                SELECT COUNT(*) 
                FROM t_seizure_memo
                WHERE IS_FIR_NCR_REGISTERED = 'Y'
                  AND RECORD_CREATED_ON >= @StartDate 
                  AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);

            model.TotalArrestOrSurrenderForms = ExecuteCount(conn, @"
                SELECT COUNT(*) 
                FROM t_arrest_memo
                WHERE IS_ARRESTED_SURRENDER IN ('A','S')
                  AND RECORD_CREATED_ON >= @StartDate 
                  AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);

            model.TotalChargesheetForms = ExecuteCount(conn, @"
                SELECT COUNT(FIR_REG_NUM)
                FROM T_FINAL_REPORT
                WHERE CHARGSHEET_OR_NOT = 'y'
                  AND RECORD_CREATED_ON >= @StartDate AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);

            model.TotalFinalReports = ExecuteCount(conn, @"
                SELECT COUNT(FIR_REG_NUM)
                FROM T_FINAL_REPORT
                WHERE CHARGSHEET_OR_NOT = 'n'
                  AND RECORD_CREATED_ON >= @StartDate AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);
        }

        private static int ExecuteCount(SqlConnection conn, string query, DateTime startDate, DateTime endDate)
        {
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@StartDate", startDate);
            cmd.Parameters.AddWithValue("@EndDate", endDate);
            cmd.CommandTimeout = 1200;
            return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        }
    }
}












/*using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;

namespace ReportsApp.Controllers
{
    public class PragatiForm9Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm9Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Default Page Load
        [HttpGet]
        public IActionResult Index()
        {
            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;

            ViewBag.SelectedYear = currentYear;
            ViewBag.SelectedMonth = currentMonth;
            ViewBag.SelectedMonthName = DateTime.Now.ToString("MMMM");

            var model = new PragatiForm9Model();
            LoadData(model, currentYear, currentMonth);
            return View(model);
        }

        // POST: When user selects Year & Month
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = new PragatiForm9Model();
            LoadData(model, year, month);

            return View(model);
        }

        private void LoadData(PragatiForm9Model model, int year, int month)
        {
            string connStr = _configuration.GetConnectionString("ReportsDB");
            using var conn = new SqlConnection(connStr);
            conn.Open();

            var startDate = new DateTime(year, month, 1);
            var endDate = startDate.AddMonths(1);

            model.TotalFIRSubmitted = ExecuteCount(conn, @"
        SELECT COUNT(DISTINCT FIR_REG_NUM)
        FROM t_fir_registration
        WHERE RECORD_CREATED_ON >= @StartDate AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);

            model.TotalPropertyFormsFilled = ExecuteCount(conn, @"
            SELECT COUNT(*) 
                FROM t_seizure_memo
                WHERE IS_FIR_NCR_REGISTERED = 'Y'
                  AND RECORD_CREATED_ON >= @StartDate 
                  AND RECORD_CREATED_ON < @EndDate",
                    startDate, endDate);

            model.TotalArrestOrSurrenderForms = ExecuteCount(conn, @"
                SELECT COUNT(*) 
                FROM t_arrest_memo
                WHERE IS_ARRESTED_SURRENDER IN ('A','S')
                  AND RECORD_CREATED_ON >= @StartDate 
                  AND RECORD_CREATED_ON < @EndDate",
                    startDate, endDate);

            model.TotalChargesheetForms = ExecuteCount(conn, @"
        SELECT COUNT(FIR_REG_NUM)
        FROM T_FINAL_REPORT
        WHERE CHARGSHEET_OR_NOT = 'y'
          AND RECORD_CREATED_ON >= @StartDate AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);

            model.TotalFinalReports = ExecuteCount(conn, @"
        SELECT COUNT(FIR_REG_NUM)
        FROM T_FINAL_REPORT
        WHERE CHARGSHEET_OR_NOT = 'n'
          AND RECORD_CREATED_ON >= @StartDate AND RECORD_CREATED_ON < @EndDate",
                startDate, endDate);
        }

        private static int ExecuteCount(SqlConnection conn, string query, DateTime startDate, DateTime endDate)
        {
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@StartDate", startDate);
            cmd.Parameters.AddWithValue("@EndDate", endDate);
            cmd.CommandTimeout = 1200; // optional: increase timeout to 3 minutes if needed
            return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        }

    }
}
*/