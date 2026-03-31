using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet7Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet7Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            // Default: Last 1 month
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
            var list = new List<NCLSheet7>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"
                    SELECT DISTINCT
                        ps.PS,
                        am.First_name AS accused_name,
                        am.RECORD_CREATED_ON,
                        CAST(tfr.FIR_SRNO AS VARCHAR(50))
                        + '/' +
                        RIGHT(CAST(YEAR(tfr.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,
                        STUFF((
                            SELECT ', ' + CAST(cas2.SECTION_CD AS VARCHAR(MAX))
                            FROM t_crime_act_section cas2
                            WHERE cas2.fir_reg_num = am.fir_reg_num
                            FOR XML PATH(''), TYPE
                        ).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS section_codes,
                        CASE
                            WHEN af.file_name IS NULL THEN 'N'
                            ELSE 'Y'
                        END AS file_name_status
                    FROM t_arrest_memo am
                    LEFT JOIN t_accused_files af
                        ON am.accused_srno = af.accused_srno
                       AND af.file_belongs_to = 'Arrest memo Preparation'
                    LEFT JOIN m_police_station ps
                        ON am.ps_cd = ps.ps_cd
                       AND ps.lang_cd = 99
                    LEFT JOIN t_crime_act_section cas
                        ON am.fir_reg_num = cas.fir_reg_num
                       AND cas.ACT_CD = 4375
                    LEFT JOIN t_final_report tr
                        ON am.fir_reg_num = tr.fir_reg_num
                    LEFT JOIN t_fir_registration tfr
                        ON tfr.FIR_REG_NUM = am.FIR_REG_NUM
                    WHERE
                        am.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate
                    ORDER BY
                        am.RECORD_CREATED_ON DESC;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet7
                            {
                                PoliceStation = reader.IsDBNull(0) ? "N/A" : reader.GetString(0),
                                AccusedName = reader.IsDBNull(1) ? "N/A" : reader.GetString(1),
                                RecordCreatedOn = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2),
                                FirRegNum = reader.IsDBNull(3) ? "N/A" : reader.GetString(3),
                                SectionCodes = reader.IsDBNull(4) ? "N/A" : reader.GetString(4),
                                FileNameStatus = reader.IsDBNull(5) ? "N" : reader.GetString(5)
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
    public class NCLSheet7Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet7Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet7>());
        }

        // POST: Filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet7>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"
                    SELECT DISTINCT
                        ps.PS,

                        am.First_name AS accused_name,
                        am.RECORD_CREATED_ON,

                        CAST(tfr.FIR_SRNO AS VARCHAR(50))
                        + '/' +
                        RIGHT(CAST(YEAR(tfr.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,

                        STUFF((
                            SELECT ', ' + CAST(cas2.SECTION_CD AS VARCHAR(MAX))
                            FROM t_crime_act_section cas2
                            WHERE cas2.fir_reg_num = am.fir_reg_num
                            FOR XML PATH(''), TYPE
                        ).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS section_codes,

                        CASE
                            WHEN af.file_name IS NULL THEN 'N'
                            ELSE 'Y'
                        END AS file_name_status

                    FROM t_arrest_memo am

                    LEFT JOIN t_accused_files af
                        ON am.accused_srno = af.accused_srno
                       AND af.file_belongs_to = 'Arrest memo Preparation'

                    LEFT JOIN m_police_station ps
                        ON am.ps_cd = ps.ps_cd
                       AND ps.lang_cd = 99

                    LEFT JOIN t_crime_act_section cas
                        ON am.fir_reg_num = cas.fir_reg_num
                       AND cas.ACT_CD = 4375

                    LEFT JOIN t_final_report tr
                        ON am.fir_reg_num = tr.fir_reg_num

                    LEFT JOIN t_fir_registration tfr
                        ON tfr.FIR_REG_NUM = am.FIR_REG_NUM

                    WHERE
                        am.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate
                    ORDER BY
                        am.RECORD_CREATED_ON;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet7
                            {
                                PoliceStation = reader.IsDBNull(0) ? "N/A" : reader.GetString(0),
                                AccusedName = reader.IsDBNull(1) ? "N/A" : reader.GetString(1),
                                RecordCreatedOn = reader.IsDBNull(2) ? DateTime.MinValue : reader.GetDateTime(2),
                                FirRegNum = reader.IsDBNull(3) ? "N/A" : reader.GetString(3),
                                SectionCodes = reader.IsDBNull(4) ? "N/A" : reader.GetString(4),
                                FileNameStatus = reader.IsDBNull(5) ? "N" : reader.GetString(5)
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