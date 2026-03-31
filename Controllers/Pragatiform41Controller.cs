using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class PragatiForm41Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm41Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // Default to current date
            int year = DateTime.Now.Year;
            int month = DateTime.Now.Month;

            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            // Fetch data immediately on page load
            var model = LoadData(year, month);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = LoadData(year, month);
            return View(model);
        }

        private List<PragatiForm41Model> LoadData(int year, int month)
        {
            string connStr = _configuration.GetConnectionString("ReportsDB");
            var list = new List<PragatiForm41Model>();

            // Calculate exact start and end of the month
            DateTime startDate = new DateTime(year, month, 1);
            DateTime endDate = startDate.AddMonths(1).AddDays(-1);

            try
            {
                using var conn = new SqlConnection(connStr);
                conn.Open();

                string query = @"
                    SELECT 
                        ms.state,
                        COUNT(DISTINCT tfr_outer.fir_reg_num) AS zero_fir_count,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state = tfr_outer.state_cd THEN tfr_outer.fir_reg_num 
                        END) AS within_state_count,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state IS NOT NULL 
                                 AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num 
                        END) AS outside_state_count
                    FROM t_fir_registration tfr_outer
                    INNER JOIN m_state ms 
                        ON ms.state_cd = tfr_outer.state_cd 
                        AND ms.lang_cd = 99 
                        AND ms.record_status <> 'D'
                    WHERE 
                        tfr_outer.reg_dt BETWEEN @StartDate AND @EndDate
                        AND tfr_outer.zero_fir_srno IS NOT NULL
                        AND tfr_outer.record_status <> 'D'
                    GROUP BY ms.state
                    ORDER BY ms.state;";

                using var cmd = new SqlCommand(query, conn);
                cmd.Parameters.AddWithValue("@StartDate", startDate);
                cmd.Parameters.AddWithValue("@EndDate", endDate);

                using var reader = cmd.ExecuteReader();

                bool foundPuducherry = false;

                while (reader.Read())
                {
                    string state = reader["state"].ToString().Trim();

                    if (state.Equals("Puducherry", StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(new PragatiForm41Model
                        {
                            ZeroFIRCount = Convert.ToInt32(reader["zero_fir_count"]),
                            WithinStateTransferCount = Convert.ToInt32(reader["within_state_count"]),
                            OutsideStateTransferCount = Convert.ToInt32(reader["outside_state_count"])
                        });
                        foundPuducherry = true;
                    }
                }

                // IMPORTANT: If no records found in DB for Puducherry, add an empty model 
                // so the table shows "0" instead of disappearing.
                if (!foundPuducherry)
                {
                    list.Add(new PragatiForm41Model
                    {
                        ZeroFIRCount = 0,
                        WithinStateTransferCount = 0,
                        OutsideStateTransferCount = 0
                    });
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database error: " + ex.Message;
                // Still return an empty list object so the View doesn't crash
            }

            return list;
        }
    }
}





/*using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class PragatiForm41Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm41Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            int year = DateTime.Now.Year;
            int month = DateTime.Now.Month;

            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;
            ViewBag.SelectedMonthName = DateTime.Now.ToString("MMMM");

            var model = LoadData(year, month);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;
            ViewBag.SelectedMonthName = new DateTime(year, month, 1).ToString("MMMM");

            var model = LoadData(year, month);
            return View(model);
        }

        private List<PragatiForm41Model> LoadData(int year, int month)
        {
            string connStr = _configuration.GetConnectionString("ReportsDB");
            using var conn = new SqlConnection(connStr);
            conn.Open();

            DateTime startDate = new DateTime(year, month, 1);
            DateTime endDate = startDate.AddMonths(1).AddDays(-1);

            string query = @"
                SELECT 
                    ms.state,
                    COUNT(DISTINCT tfr_outer.fir_reg_num) AS zero_fir_count,
                    COUNT(DISTINCT CASE 
                        WHEN tfr_outer.transfer_state = tfr_outer.state_cd THEN tfr_outer.fir_reg_num 
                    END) AS within_state_count,
                    COUNT(DISTINCT CASE 
                        WHEN tfr_outer.transfer_state IS NOT NULL 
                             AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                        THEN tfr_outer.fir_reg_num 
                    END) AS outside_state_count
                FROM t_fir_registration tfr_outer
                INNER JOIN m_state ms 
                    ON ms.state_cd = tfr_outer.state_cd 
                    AND ms.lang_cd = 99 
                    AND ms.record_status <> 'D'
                WHERE 
                    tfr_outer.reg_dt BETWEEN @StartDate AND @EndDate
                    AND tfr_outer.zero_fir_srno IS NOT NULL
                    AND tfr_outer.record_status <> 'D'
                GROUP BY ms.state
                ORDER BY ms.state;
            ";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@StartDate", startDate);
            cmd.Parameters.AddWithValue("@EndDate", endDate);

            var reader = cmd.ExecuteReader();
            var list = new List<PragatiForm41Model>();

            while (reader.Read())
            {
                string state = reader["state"].ToString().Trim();

                if (state.Equals("Puducherry", StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(new PragatiForm41Model
                    {
                        ZeroFIRCount = Convert.ToInt32(reader["zero_fir_count"]),
                        WithinStateTransferCount = Convert.ToInt32(reader["within_state_count"]),
                        OutsideStateTransferCount = Convert.ToInt32(reader["outside_state_count"])
                    });
                }
            }

            return list;
        }
    }
}
*/