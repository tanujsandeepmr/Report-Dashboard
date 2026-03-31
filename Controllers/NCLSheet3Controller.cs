using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet3Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet3Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // Set default dates: Last 1 month
            DateTime fromDt = DateTime.Now.AddMonths(-1);
            DateTime toDt = DateTime.Now;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");

            // Fetch data immediately on page load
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
            var list = new List<NCLSheet3>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string query = @"
                    SELECT 
                        mp.ps,
                        COUNT(DISTINCT tfr_outer.fir_reg_num) AS RegisteredIntraState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state = tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS TransferredIntraState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state = tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS ConvertedintoFIRsIntraState,
                        0 AS RegisteredInterState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state IS NOT NULL 
                             AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS TransferredInterState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state IS NOT NULL 
                             AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS ConvertedintoFIRsInterState
                    FROM t_fir_registration tfr_outer
                    INNER JOIN m_state ms 
                        ON ms.state_cd = tfr_outer.state_cd 
                        AND ms.lang_cd = 99 
                        AND ms.record_status <> 'D'
                    INNER JOIN m_police_station mp
                        ON mp.ps_cd = tfr_outer.ps_cd 
                        AND mp.lang_cd = 99
                        AND mp.record_status <> 'D'
                    WHERE 
                        tfr_outer.reg_dt BETWEEN @FromDate AND @ToDate
                        AND tfr_outer.zero_fir_srno IS NOT NULL
                        AND tfr_outer.record_status <> 'D'
                    GROUP BY mp.ps, tfr_outer.state_cd, tfr_outer.ps_cd";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet3
                            {
                                PS = reader["ps"].ToString(),
                                RegisteredIntraState = Convert.ToInt32(reader["RegisteredIntraState"]),
                                TransferredIntraState = Convert.ToInt32(reader["TransferredIntraState"]),
                                ConvertedintoFIRsIntraState = Convert.ToInt32(reader["ConvertedintoFIRsIntraState"]),
                                RegisteredInterState = Convert.ToInt32(reader["RegisteredInterState"]),
                                TransferredInterState = Convert.ToInt32(reader["TransferredInterState"]),
                                ConvertedintoFIRsInterState = Convert.ToInt32(reader["ConvertedintoFIRsInterState"])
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
    public class NCLSheet3Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet3Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet3>());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet3>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string query = @"
                    SELECT 
                        mp.ps,
                        COUNT(DISTINCT tfr_outer.fir_reg_num) AS RegisteredIntraState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state = tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS TransferredIntraState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state = tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS ConvertedintoFIRsIntraState,
                        0 AS RegisteredInterState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state IS NOT NULL 
                             AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS TransferredInterState,
                        COUNT(DISTINCT CASE 
                            WHEN tfr_outer.transfer_state IS NOT NULL 
                             AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                            THEN tfr_outer.fir_reg_num END) AS ConvertedintoFIRsInterState
                    FROM t_fir_registration tfr_outer
                    INNER JOIN m_state ms 
                        ON ms.state_cd = tfr_outer.state_cd 
                        AND ms.lang_cd = 99 
                        AND ms.record_status <> 'D'
                    INNER JOIN m_police_station mp
                        ON mp.ps_cd = tfr_outer.ps_cd 
                        AND mp.lang_cd = 99
                        AND mp.record_status <> 'D'
                    WHERE 
                        tfr_outer.reg_dt BETWEEN @FromDate AND @ToDate
                        AND tfr_outer.zero_fir_srno IS NOT NULL
                        AND tfr_outer.record_status <> 'D'
                    GROUP BY mp.ps, tfr_outer.state_cd, tfr_outer.ps_cd";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet3
                            {
                                PS = reader["ps"].ToString(),
                                RegisteredIntraState = Convert.ToInt32(reader["RegisteredIntraState"]),
                                TransferredIntraState = Convert.ToInt32(reader["TransferredIntraState"]),
                                ConvertedintoFIRsIntraState = Convert.ToInt32(reader["ConvertedintoFIRsIntraState"]),
                                RegisteredInterState = Convert.ToInt32(reader["RegisteredInterState"]),
                                TransferredInterState = Convert.ToInt32(reader["TransferredInterState"]),
                                ConvertedintoFIRsInterState = Convert.ToInt32(reader["ConvertedintoFIRsInterState"])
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