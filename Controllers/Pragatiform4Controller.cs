using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;

namespace ReportsApp.Controllers
{
    public class PragatiForm4Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm4Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ✅ GET: Loads data for Current Year/Month automatically so table is visible
        [HttpGet]
        public ViewResult Index()
        {
            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;

            ViewBag.SelectedYear = currentYear;
            ViewBag.SelectedMonth = currentMonth;

            // Fetch data immediately for the current month
            var model = FetchDashboardData(currentYear, currentMonth);

            return View(model);
        }

        // ✅ POST: Fetches data for the User-selected Year & Month
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ViewResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = FetchDashboardData(year, month);

            return View(model);
        }

        // ✅ Centralized Data Logic to ensure consistency
        private PragatiForm4Model FetchDashboardData(int year, int month)
        {
            var model = new PragatiForm4Model();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using var conn = new SqlConnection(connStr);
                conn.Open();

                // 1. Details of arrested persons/wanted criminals
                model.TotalCasePropertyFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(FIR_REG_NUM)
                        FROM t_arrest_memo
                        WHERE YEAR(ARREST_SURRENDER_DT) = @Year
                          AND MONTH(ARREST_SURRENDER_DT) = @Month
                          AND record_status = 'c'",
                        year, month);

                // 2. Details of missing/kidnapped persons matching
                model.TotalCasePropertyFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                        FROM t_accused_info ai
                        JOIN t_missing_person_registration mp 
                            ON ai.fir_reg_num = mp.LINKED_FIR_NUM
                        WHERE YEAR(mp.MPERS_REG_DT) = @Year
                          AND MONTH(mp.MPERS_REG_DT) = @Month
                          AND mp.LINKED_FIR_NUM <> 0
                          AND ai.ACCUSED_KNOWN = 'Y'
                          AND ai.RECORD_STATUS = 'c'",
                        year, month);

                // 3. Details of stolen/recovered vehicles/arms
                model.TotalCasePropertyPhotosUploaded = ExecuteCount(conn, @"
                  SELECT COUNT(*) 
                    FROM t_crime_property cp
                    WHERE cp.CRM_DETAIL_SRNO IN (
                            SELECT cas.CRM_DETAIL_SRNO
                            FROM t_crime_act_section cas
                            WHERE cas.SECTION_CD IN ('4375-303(2)','4375-305','4375-303(1)','4375-306','4375-307','4377-451')
                              AND cas.RECORD_STATUS = 'c'
                        )
                      AND YEAR(cp.RECORD_CREATED_ON) = @Year
                      AND MONTH(cp.RECORD_CREATED_ON) = @Month
                      AND cp.RECORD_STATUS = 'c';",
                        year, month);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database error: " + ex.Message;
            }

            return model;
        }

        // ✅ Utility: Execute COUNT(*) query safely
        private static int ExecuteCount(SqlConnection conn, string query, int year, int month)
        {
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Year", year);
            cmd.Parameters.AddWithValue("@Month", month);
            return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        }
    }
}












/*using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;

namespace ReportsApp.Controllers
{
    public class PragatiForm4Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm4Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ✅ GET: Default Page Load
        [HttpGet]
        [HttpGet]
        public ViewResult Index()
        {
            var model = new PragatiForm4Model();

            int currentYear = DateTime.Now.Year;
            int currentMonth = DateTime.Now.Month;

            ViewBag.SelectedYear = currentYear;
            ViewBag.SelectedMonth = currentMonth;
            ViewBag.SelectedMonthName = DateTime.Now.ToString("MMMM"); // 🟢 e.g. "November"

            return View(model);
        }


        // ✅ POST: When user selects Year & Month
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ViewResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = new PragatiForm4Model();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using var conn = new SqlConnection(connStr);
                conn.Open();

                // ✅ Total_Details of arrested persons/wanted criminals
                model.TotalCasePropertyFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(FIR_REG_NUM)
                        FROM t_arrest_memo
                        WHERE YEAR(ARREST_SURRENDER_DT) = @Year
                          AND MONTH(ARREST_SURRENDER_DT) = @Month
                          AND record_status = 'c'",
                        year, month);

                // ✅ Details of missing/kidnapped persons and their matching with arrested, unidentified persons and dead bodies
                model.TotalCasePropertyFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                        FROM t_accused_info ai
                        JOIN t_missing_person_registration mp 
                            ON ai.fir_reg_num = mp.LINKED_FIR_NUM
                        WHERE YEAR(mp.MPERS_REG_DT) = @Year
                          AND MONTH(mp.MPERS_REG_DT) = @Month
                          AND mp.LINKED_FIR_NUM <> 0
                          AND ai.ACCUSED_KNOWN = 'Y'
                          AND ai.RECORD_STATUS = 'c'",
                        year, month);

                // ✅ Details of stolen/recovered vehicles, arms and other properties.
                model.TotalCasePropertyPhotosUploaded = ExecuteCount(conn, @"
                  SELECT COUNT(*) 
                    FROM t_crime_property cp
                    WHERE cp.CRM_DETAIL_SRNO IN (
                            SELECT cas.CRM_DETAIL_SRNO
                            FROM t_crime_act_section cas
                            WHERE cas.SECTION_CD IN ('4375-303(2)','4375-305','4375-303(1)','4375-306','4375-307','4377-451')
                              AND cas.RECORD_STATUS = 'c'
                        )
                      AND YEAR(cp.RECORD_CREATED_ON) = @Year
                      AND MONTH(cp.RECORD_CREATED_ON) = @Month
                      AND cp.RECORD_STATUS = 'c';",
                        year, month);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database error: " + ex.Message;
            }

            return View(model);
        }

        // ✅ Utility: Execute COUNT(*) query safely
        private static int ExecuteCount(SqlConnection conn, string query, int year, int month)
        {
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Year", year);
            cmd.Parameters.AddWithValue("@Month", month);
            return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        }
    }
}
*/