using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet6Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet6Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Loads data automatically for the last 1 month
        [HttpGet]
        public IActionResult Index()
        {
            DateTime fromDt = DateTime.Now.AddMonths(-1);
            DateTime toDt = DateTime.Now;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");

            return ProcessFetch(fromDt, toDt);
        }

        // POST: Reloads data based on user selection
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
            var list = new List<NCLSheet6>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT DISTINCT ps.PS, am.first_name, am.ARREST_SURRENDER_DT 
                                FROM t_arrest_memo am
                                JOIN m_police_station ps 
                                    ON am.PS_CD = ps.PS_CD 
                                    AND ps.LANG_CD = 99
                                JOIN t_fir_act_section fas
                                    ON fas.FIR_REG_NUM = am.FIR_REG_NUM
                                    AND fas.act_cd = 4375
                                WHERE am.ARREST_SURRENDER_DT BETWEEN @FromDate AND @ToDate
                                ORDER BY am.ARREST_SURRENDER_DT DESC;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet6
                            {
                                PoliceStation = reader.IsDBNull(0) ? "N/A" : reader.GetString(0),
                                FirstName = reader.IsDBNull(1) ? "N/A" : reader.GetString(1),
                                ArrestSurrenderDate = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2)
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
    public class NCLSheet6Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet6Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Page with optional filter
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet6>());
        }

        // POST: Apply date filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet6>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT Distinct  ps.PS,am.first_name,am.ARREST_SURRENDER_DT 
                        FROM t_arrest_memo am
                        JOIN m_police_station ps 
                            ON am.PS_CD = ps.PS_CD 
                            AND ps.LANG_CD = 99
                        JOIN t_fir_act_section fas
                            ON fas.FIR_REG_NUM = am.FIR_REG_NUM
                            AND fas.act_cd = 4375
                        WHERE am.ARREST_SURRENDER_DT BETWEEN @Fromdate AND @Todate;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet6
                            {
                                PoliceStation = reader.IsDBNull(0)
                                    ? "N"
                                    : reader.GetString(0),

                                FirstName = reader.IsDBNull(1)
                                    ? "N"
                                    : reader.GetString(1),

                                ArrestSurrenderDate = reader.IsDBNull(2)
                                    ? DateTime.MinValue
                                    : reader.GetDateTime(2)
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