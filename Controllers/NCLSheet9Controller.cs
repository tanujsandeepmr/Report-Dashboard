using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet9Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet9Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // Default: Last 30 days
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
            // Sync ViewBag with submitted dates so they stay in the input boxes
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            return ProcessFetch(fromDate, toDate);
        }

        private IActionResult ProcessFetch(DateTime fromDt, DateTime toDt)
        {
            var list = new List<NCLSheet9>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT 
                                    ps.PS_Name,
                                    fr.FIR_REG_NUM,
                                    CAST(fr.FIR_SRNO AS VARCHAR(50))
                                    + '/' +
                                    RIGHT(CAST(YEAR(fr.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,
                                    fr.REG_DT AS FIR_DATE,
                                    fas.SECTION_CD
                                FROM t_fir_act_section fas
                                JOIN t_fir_registration fr
                                    ON fas.FIR_REG_NUM = fr.FIR_REG_NUM
                                JOIN Puducherry_PS_Name ps
                                    ON ps.PS_Code = fr.PS_CD
                                WHERE fas.ACT_CD = '4377'
                                  AND fas.SECTION_CD = '4377-194'
                                  AND fr.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate
                                ORDER BY fr.REG_DT DESC;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    // Ensure full day coverage for ToDate
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet9
                            {
                                PoliceStation = reader["PS_Name"].ToString(),
                                FIRRegNum = reader["FIR_SRNO"].ToString(),
                                FIRDate = Convert.ToDateTime(reader["FIR_DATE"]),
                                SectionCode = reader["SECTION_CD"].ToString()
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
    public class NCLSheet9Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet9Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Page with optional filter
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet9>());
        }

        // POST: Apply date filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet9>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT 
                                ps.PS_Name,
                                fr.FIR_REG_NUM,
                                CAST(fr.FIR_SRNO AS VARCHAR(50))
                                + '/' +
                                RIGHT(CAST(YEAR(fr.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,
                                fr.REG_DT AS FIR_DATE,
                                fas.SECTION_CD
                            FROM t_fir_act_section fas
                            JOIN t_fir_registration fr
                                ON fas.FIR_REG_NUM = fr.FIR_REG_NUM
                            JOIN Puducherry_PS_Name ps
                                ON ps.PS_Code = fr.PS_CD
                            WHERE fas.ACT_CD = '4377'
                              AND fas.SECTION_CD = '4377-194'
                              AND fr.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate
                            ORDER BY fr.REG_DT;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet9
                            {
                                PoliceStation = reader["PS_Name"].ToString(),
                                FIRRegNum = reader["FIR_SRNO"].ToString(),
                                FIRDate = Convert.ToDateTime(reader["FIR_DATE"]),
                                SectionCode = reader["SECTION_CD"].ToString()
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