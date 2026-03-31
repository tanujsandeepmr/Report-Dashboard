using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet8Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet8Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // Set default: Last 1 month
            DateTime fromDt = DateTime.Now.AddMonths(-1);
            DateTime toDt = DateTime.Now;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");

            return ProcessFetch(fromDt, toDt);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            return ProcessFetch(fromDate, toDate);
        }

        private IActionResult ProcessFetch(DateTime fromDt, DateTime toDt)
        {
            var list = new List<NCLSheet8>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"
                SELECT  
                    ps.PS,
                    mpr.mperson_reg_num,
                    mpr.MPERS_REG_DT,
                    mpa.SECTION_CD
                FROM t_missing_person_registration mpr
                JOIN m_police_station ps 
                    ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                JOIN t_missing_person_act mpa 
                    ON mpr.MPERSON_REG_NUM = mpa.MPERSON_REG_NUM
                WHERE 
                    mpr.MPERS_REG_DT BETWEEN @FromDate AND @ToDate
                    AND mpa.ACT_CD = '3355'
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
                            list.Add(new NCLSheet8
                            {
                                PoliceStation = reader.IsDBNull(0) ? "N/A" : reader.GetString(0),
                                MissingPersonRegNum = reader.IsDBNull(1) ? "N/A" : reader.GetValue(1).ToString(),
                                RegistrationDate = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2),
                                SectionCode = reader.IsDBNull(3) ? "N/A" : reader.GetString(3)
                            });
                        }
                    }
                }
            }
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
    public class NCLSheet8Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet8Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet8>());
        }

        // POST: Apply date filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet8>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"
SELECT 
    ps.PS,
    mpr.mperson_reg_num,
    mpr.MPERS_REG_DT,
    mpa.SECTION_CD
FROM t_missing_person_registration mpr
JOIN m_police_station ps 
    ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
JOIN t_missing_person_act mpa 
    ON mpr.MPERSON_REG_NUM = mpa.MPERSON_REG_NUM
WHERE 
    mpr.MPERS_REG_DT BETWEEN @FromDate AND @ToDate
    AND mpa.ACT_CD = '3355'";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet8
                            {
                                PoliceStation = reader.IsDBNull(0) ? "N/A" : reader.GetString(0),
                                MissingPersonRegNum = reader.IsDBNull(1) ? "N/A" : reader.GetValue(1).ToString(),
                                RegistrationDate = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2),
                                SectionCode = reader.IsDBNull(3) ? "N/A" : reader.GetString(3)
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