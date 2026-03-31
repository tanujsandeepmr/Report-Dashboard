
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet10Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet10Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // 1. Set default dates (Initial load: last 1 month)
            DateTime fromDt = DateTime.Now.AddMonths(-1);
            DateTime toDt = DateTime.Now;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");

            // 2. Load the table immediately on GET request
            return ProcessFetch(fromDt, toDt);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            // Load the table based on selected filter
            return ProcessFetch(fromDate, toDate);
        }

        // Shared method to make the table visible in both GET and POST
        private IActionResult ProcessFetch(DateTime fromDt, DateTime toDt)
        {
            var list = new List<NCLSheet10>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    string query = @"SELECT ps.PS, mpr.MPERSON_REG_NUM, mpr.MPERS_REG_DT   
                                    FROM t_missing_person_registration mpr
                                    JOIN m_police_station ps ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                                    WHERE mpr.MPERS_REG_DT BETWEEN @FromDate AND @ToDate
                                    ORDER BY mpr.MPERS_REG_DT DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                        cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                        cmd.CommandTimeout = 2500;

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                list.Add(new NCLSheet10
                                {
                                    PoliceStation = reader["PS"].ToString(),
                                    MissingPersonRegNo = reader["MPERSON_REG_NUM"].ToString(),
                                    RegistrationDate = Convert.ToDateTime(reader["MPERS_REG_DT"])
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database Error: " + ex.Message;
            }

            // Always return the Index view with the data list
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
    public class NCLSheet10Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet10Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Page with optional filter
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet10>());
        }

        // POST: Apply date filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet10>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT ps.PS,mpr.MPERSON_REG_NUM,mpr.MPERS_REG_DT   
                                FROM 
                                    t_missing_person_registration mpr
                                JOIN 
                                    m_police_station ps ON mpr.PS_CD = ps.PS_CD and ps.LANG_CD = 99
                                WHERE 
                                    mpr.MPERS_REG_DT BETWEEN @FromDate AND @ToDate";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet10
                            {
                                PoliceStation = reader["PS"].ToString(),
                                MissingPersonRegNo = reader["MPERSON_REG_NUM"].ToString(),
                                RegistrationDate = Convert.ToDateTime(reader["MPERS_REG_DT"])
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