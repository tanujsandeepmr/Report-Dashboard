using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet11Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet11Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // 1. Set default date range: Last 1 month
            DateTime fromDt = DateTime.Now.AddMonths(-1);
            DateTime toDt = DateTime.Now;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");

            // 2. Load the data immediately on first visit
            return ProcessFetch(fromDt, toDt);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            // Load data based on user selected dates
            return ProcessFetch(fromDate, toDate);
        }

        private IActionResult ProcessFetch(DateTime fromDt, DateTime toDt)
        {
            var list = new List<NCLSheet11>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string query = @"SELECT PS, Register_Type, RECORD_CREATED_ON FROM
                                    (
                                        SELECT ps.PS, 'UIDB Register' AS Register_Type, dbr.RECORD_CREATED_ON, 1 AS SortOrder
                                        FROM t_dead_body_registration dbr
                                        JOIN m_police_station ps ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                                        WHERE dbr.IS_DB_IDENTIFIED = 'N' AND dbr.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate

                                        UNION ALL

                                        SELECT ps.PS, 'Un-Natural Death Registration' AS Register_Type, dbrs.RECORD_CREATED_ON, 2 AS SortOrder
                                        FROM t_dead_body_registration dbrs 
                                        JOIN m_police_station ps ON dbrs.PS_CD = ps.PS_CD AND ps.LANG_CD = 99 
                                        WHERE dbrs.IS_DEATH_NATURAL = 'N' AND dbrs.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate
                                    ) X
                                    ORDER BY SortOrder, PS, RECORD_CREATED_ON;";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                        cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                        cmd.CommandTimeout = 2500;

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new NCLSheet11
                                {
                                    PoliceStation = reader["PS"].ToString(),
                                    RegisterType = reader["Register_Type"].ToString(),
                                    RecordCreatedOn = Convert.ToDateTime(reader["RECORD_CREATED_ON"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Error: " + ex.Message;
            }

            // Return the Index view with the populated list
            return View("Index", list);
        }
    }
}









/*using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet11Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet11Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet11>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet11>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT PS, Register_Type, RECORD_CREATED_ON FROM
                                (
                                    SELECT ps.PS, 'UIDB Register' AS Register_Type,  dbr.RECORD_CREATED_ON,  1 AS SortOrder
                                    FROM t_dead_body_registration dbr
                                    JOIN m_police_station ps  ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                                    WHERE dbr.IS_DB_IDENTIFIED = 'N' AND dbr.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate

                                    UNION ALL

                                    SELECT ps.PS, 'Un-Natural Death Registration' AS Register_Type, dbrs.RECORD_CREATED_ON, 2 AS SortOrder
                                    FROM t_dead_body_registration dbrs JOIN m_police_station ps
                                    ON dbrs.PS_CD = ps.PS_CD  AND ps.LANG_CD = 99 
                                    WHERE dbrs.IS_DEATH_NATURAL = 'N' AND dbrs.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate
                                ) X
                                ORDER BY SortOrder, PS, RECORD_CREATED_ON;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet11
                            {
                                PoliceStation = reader["PS"].ToString(),
                                RegisterType = reader["Register_Type"].ToString(),
                                RecordCreatedOn = Convert.ToDateTime(reader["RECORD_CREATED_ON"])
                            });
                        }
                    }
                }
            }
            return View(list);
        }
    }
}
*/