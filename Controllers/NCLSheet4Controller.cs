using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet4Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet4Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Page load with default dates
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Now.AddMonths(-1).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Now.ToString("yyyy-MM-dd");

            // ✅ Correct model
            return View(new List<NCLSheet4>());
        }

        // POST: Apply date filter
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");

            var list = new List<NCLSheet4>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                string query = @";WITH BaseFIR AS
(
    SELECT
        ISNULL(mps.PS, 'N') AS police_station,

        -- 🔑 numeric FIR for joins
        tfr.FIR_REG_NUM,

        -- 🖥️ display FIR → FIR_SRNO/YY
        CAST(tfr.FIR_SRNO AS VARCHAR(50))
        + '/' +
        RIGHT(CAST(YEAR(tfr.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,

        tfr.REG_DT,
        ISNULL(tca.SECTION_CD, 'N') AS section_cd,
        ISNULL(tfrp.CHARGSHEET_OR_NOT, 'N') AS CHARGSHEET_OR_NOT,
        ISNULL(CONVERT(VARCHAR(10), tfrp.CHARGESHEET_DT, 120), 'N') AS chargesheet_dt
    FROM t_fir_registration tfr
    INNER JOIN m_state ms
        ON ms.STATE_CD = tfr.STATE_CD
       AND ms.LANG_CD = 99
       AND ms.RECORD_STATUS <> 'D'
    INNER JOIN t_crime_act_section tca
        ON tca.FIR_REG_NUM = tfr.FIR_REG_NUM
       AND tca.RECORD_STATUS <> 'D'
    INNER JOIN m_police_station mps
        ON mps.PS_CD = tfr.PS_CD
       AND mps.LANG_CD = 99
       AND mps.RECORD_STATUS <> 'D'
    LEFT JOIN t_final_report tfrp
        ON tfrp.FIR_REG_NUM = tfr.FIR_REG_NUM
       AND tfrp.RECORD_STATUS <> 'D'
    WHERE tfr.REG_DT BETWEEN @FromDate AND @ToDate
)

SELECT
    police_station,
    FIR_SRNO,
    FIR_REG_NUM,
    REG_DT,
    section_cd,
    category,
    CHARGSHEET_OR_NOT,
    chargesheet_dt
FROM
(
    SELECT *, 'Organised_Crime_111' AS category
    FROM BaseFIR
    WHERE section_cd = '4375-111'

    UNION ALL

    SELECT *, 'Organised_Crime_112'
    FROM BaseFIR
    WHERE section_cd = '4375-112'

    UNION ALL

    SELECT *, 'Terrorist_Act'
    FROM BaseFIR
    WHERE section_cd = '4375-113'

    UNION ALL

    SELECT *, 'Snatching'
    FROM BaseFIR
    WHERE section_cd LIKE '4375-304%'

    UNION ALL

    SELECT *, 'Mob_Lynching'
    FROM BaseFIR
    WHERE section_cd = '4375-103(2)'

    UNION ALL

    SELECT *, 'Mob_Assault'
    FROM BaseFIR
    WHERE section_cd = '4375-117(4)'
) X
ORDER BY
    police_station,
    FIR_REG_NUM;
";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet4
                            {
                                PoliceStation = reader["police_station"].ToString(),
                                FirRegNum = reader["FIR_SRNO"].ToString(),
                                RegDate = Convert.ToDateTime(reader["REG_DT"]),
                                SectionCd = reader["section_cd"].ToString(),
                                Category = reader["category"].ToString(),
                                ChargesheetOrNot = reader["CHARGSHEET_OR_NOT"].ToString(),
                                ChargesheetDate = reader["chargesheet_dt"].ToString()
                            });

                        }
                    }
                }
            }

            return View(list);
        }
    }
}
