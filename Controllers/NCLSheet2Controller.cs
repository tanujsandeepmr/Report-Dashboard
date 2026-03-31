using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet2Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet2Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Page with optional filter
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            return View(new List<NCLSheet2>());
        }

        // POST: Apply date filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet2>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @";WITH fir_base AS
                    (
                        SELECT
                            fir.FIR_REG_NUM, 
                            fir.FIR_SRNO,        
                            fir.REG_DT,
                            fir.STATE_CD,
                            fir.PS_CD,
                            fr.CHARGESHEET_DT
                        FROM t_fir_registration fir
                        LEFT JOIN T_FINAL_REPORT fr
                            ON fr.FIR_REG_NUM = fir.FIR_REG_NUM
                        WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
                          AND EXISTS
                          (
                              SELECT 1
                              FROM t_crime_act_section x
                              WHERE x.FIR_REG_NUM = fir.FIR_REG_NUM
                                AND (
                                     x.SECTION_CD LIKE '4375-64%'
                                  OR x.SECTION_CD LIKE '4375-65%'
                                  OR x.SECTION_CD LIKE '4375-66%'
                                  OR x.SECTION_CD LIKE '4375-67%'
                                  OR x.SECTION_CD LIKE '4375-68%'
                                  OR x.SECTION_CD LIKE '4375-70%'
                                  OR x.SECTION_CD LIKE '4375-71%'
                                  OR x.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                                )
                                AND x.RECORD_STATUS <> 'D'
                          )
                    )

                    SELECT
                        ps.PS AS police_station,

                        -- 🖥️ DISPLAY FIR NO → FIR_SRNO/YY
                        CAST(fb.FIR_SRNO AS VARCHAR(50))
                        + '/' +
                        RIGHT(CAST(YEAR(fb.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,

                        fb.FIR_REG_NUM,
                        fb.REG_DT,

                        -- 📌 Sections (comma separated)
                        STUFF((
                            SELECT ', ' + tca2.SECTION_CD
                            FROM t_crime_act_section tca2
                            WHERE tca2.FIR_REG_NUM = fb.FIR_REG_NUM
                              AND (
                                   tca2.SECTION_CD LIKE '4375-64%'
                                OR tca2.SECTION_CD LIKE '4375-65%'
                                OR tca2.SECTION_CD LIKE '4375-66%'
                                OR tca2.SECTION_CD LIKE '4375-67%'
                                OR tca2.SECTION_CD LIKE '4375-68%'
                                OR tca2.SECTION_CD LIKE '4375-70%'
                                OR tca2.SECTION_CD LIKE '4375-71%'
                                OR tca2.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                              )
                              AND tca2.RECORD_STATUS <> 'D'
                            FOR XML PATH(''), TYPE
                        ).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS sections,

                        CASE
                            WHEN fb.CHARGESHEET_DT IS NOT NULL
                                THEN 'Chargesheet Filed'
                            ELSE 'Pending'
                        END AS [Status of Case],

                        fb.CHARGESHEET_DT

                    FROM fir_base fb
                    JOIN m_state ms
                        ON ms.STATE_CD = fb.STATE_CD
                       AND ms.LANG_CD = 99
                    JOIN m_police_station ps
                        ON ps.PS_CD = fb.PS_CD
                       AND ps.LANG_CD = 99
                    JOIN t_crime_act_section tca
                        ON tca.FIR_REG_NUM = fb.FIR_REG_NUM
                       AND (
                            tca.SECTION_CD LIKE '4375-64%'
                         OR tca.SECTION_CD LIKE '4375-65%'
                         OR tca.SECTION_CD LIKE '4375-66%'
                         OR tca.SECTION_CD LIKE '4375-67%'
                         OR tca.SECTION_CD LIKE '4375-68%'
                         OR tca.SECTION_CD LIKE '4375-70%'
                         OR tca.SECTION_CD LIKE '4375-71%'
                         OR tca.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                       )
                       AND tca.RECORD_STATUS <> 'D'

                    GROUP BY
                        ps.PS,
                        fb.FIR_SRNO,
                        fb.FIR_REG_NUM,
                        fb.REG_DT,
                        fb.CHARGESHEET_DT

                    ORDER BY
                        ps.PS,
                        fb.FIR_REG_NUM;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet2
                            {
                                PoliceStation = reader["police_station"].ToString(),
                                FIRRegNum = reader["FIR_SRNO"].ToString(),
                                RegDate = Convert.ToDateTime(reader["REG_DT"]),
                                Sections = reader["sections"].ToString(),
                                CaseStatus = reader["Status of Case"].ToString(),
                                ChargesheetDate = reader["CHARGESHEET_DT"] == DBNull.Value
                                                    ? null
                                                    : Convert.ToDateTime(reader["CHARGESHEET_DT"])
                            });
                        }
                    }
                }
            }
            return View(list);
        }
    }
}
