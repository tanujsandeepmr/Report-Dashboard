using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class PendingCasesController : Controller
    {
        private readonly IConfiguration _configuration;

        public PendingCasesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ================= GET: Load Table Automatically =================
        [HttpGet]
        public IActionResult Index()
        {
            // Default parameters for the initial load
            DateTime fromDate = DateTime.Today.AddDays(-30);
            DateTime toDate = DateTime.Today;
            string actType = "ALL";

            var list = FetchPendingCasesData(fromDate, toDate, actType);

            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");
            ViewBag.ActType = actType;

            return View(list);
        }

        // ================= POST: Load Table based on Filter =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate, string actType)
        {
            var list = FetchPendingCasesData(fromDate, toDate, actType);

            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");
            ViewBag.ActType = actType;

            return View(list);
        }

        // ================= PRIVATE HELPER: Fetch Main Table Data =================
        private List<PendingCasesModel> FetchPendingCasesData(DateTime fromDate, DateTime toDate, string actType)
        {
            var list = new List<PendingCasesModel>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            string query = @"
            ;WITH PendingBase AS
            (
                SELECT DISTINCT
                    CASE 
                        WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
                        WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
                        ELSE 'OTHER'
                    END AS District,
                    fir.FIR_REG_NUM,
                    DATEDIFF(DAY, fir.REG_DT, GETDATE()) AS Pending_Days
                FROM t_fir_registration fir
                INNER JOIN t_crime_act_section tca 
                    ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
                    AND tca.RECORD_STATUS <> 'D'
                INNER JOIN Puducherry_PS_Name ps 
                    ON ps.PS_CODE = fir.PS_CD
                WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
                  AND
                  (
                        @ActType = 'ALL'
                     OR (@ActType = 'BNS' AND tca.ACT_CD = 4375)
                     OR (@ActType = 'POCSO' AND (
                            tca.SECTION_CD LIKE '4375-64%' OR tca.SECTION_CD LIKE '4375-65%' OR 
                            tca.SECTION_CD LIKE '4375-66%' OR tca.SECTION_CD LIKE '4375-67%' OR 
                            tca.SECTION_CD LIKE '4375-68%' OR tca.SECTION_CD LIKE '4375-70%' OR 
                            tca.SECTION_CD LIKE '4375-71%' OR tca.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                     ))
                     OR (@ActType = 'BNSS' AND tca.ACT_CD = 4377 AND tca.SECTION_CD IN ('4377-194'))
                  )
                  AND NOT EXISTS (
                        SELECT 1 FROM t_final_report fr WHERE fr.FIR_REG_NUM = fir.FIR_REG_NUM AND fr.RECORD_STATUS <> 'D'
                  )
            )
            SELECT
                District,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 1 AND 15 THEN FIR_REG_NUM END) AS Days1_15,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 16 AND 30 THEN FIR_REG_NUM END) AS Days16_30,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 31 AND 45 THEN FIR_REG_NUM END) AS Days31_45,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 46 AND 60 THEN FIR_REG_NUM END) AS Days46_60,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 61 AND 90 THEN FIR_REG_NUM END) AS Days61_90,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 91 AND 120 THEN FIR_REG_NUM END) AS Days91_120,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 121 AND 150 THEN FIR_REG_NUM END) AS Days121_150,
                COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 151 AND 180 THEN FIR_REG_NUM END) AS Days151_180,
                COUNT(DISTINCT CASE WHEN Pending_Days > 180 THEN FIR_REG_NUM END) AS DaysMore180,
                COUNT(DISTINCT FIR_REG_NUM) AS TotalPending
            FROM PendingBase
            GROUP BY District
            ORDER BY District;";

            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                cmd.Parameters.Add("@ActType", SqlDbType.VarChar).Value = actType ?? (object)DBNull.Value;

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new PendingCasesModel
                        {
                            District = reader["District"]?.ToString() ?? "",
                            Days1_15 = Convert.ToInt32(reader["Days1_15"]),
                            Days16_30 = Convert.ToInt32(reader["Days16_30"]),
                            Days31_45 = Convert.ToInt32(reader["Days31_45"]),
                            Days46_60 = Convert.ToInt32(reader["Days46_60"]),
                            Days61_90 = Convert.ToInt32(reader["Days61_90"]),
                            Days91_120 = Convert.ToInt32(reader["Days91_120"]),
                            Days121_150 = Convert.ToInt32(reader["Days121_150"]),
                            Days151_180 = Convert.ToInt32(reader["Days151_180"]),
                            DaysMore180 = Convert.ToInt32(reader["DaysMore180"]),
                            TotalPending = Convert.ToInt32(reader["TotalPending"])
                        });
                    }
                }
            }
            return list;
        }

        // ================= DETAILED VIEW =================
        [HttpGet]
        public IActionResult Details(string district, int fromDay, int toDay, DateTime? fromDate, DateTime? toDate, string actType)
        {
            // Safety: Handle nulls for the Drill-down view
            if (!fromDate.HasValue) fromDate = DateTime.Today.AddDays(-30);
            if (!toDate.HasValue) toDate = DateTime.Today;
            if (string.IsNullOrEmpty(actType)) actType = "ALL";

            var list = new List<PendingCaseDetailModel>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            string query = @"
            SELECT 
                fir.FIR_REG_NUM,
                MIN(fir.REG_DT) AS REG_DT,       
                MIN(ps.PS_NAME) AS PS_NAME,      
                MIN(tca.ACT_CD) AS ACT_CD,
                MIN(tca.SECTION_CD) AS SECTION_CD,
                DATEDIFF(DAY, MIN(fir.REG_DT), GETDATE()) AS Pending_Days
            FROM t_fir_registration fir
            INNER JOIN t_crime_act_section tca 
                ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
                AND tca.RECORD_STATUS <> 'D'
            INNER JOIN Puducherry_PS_Name ps 
                ON ps.PS_CODE = fir.PS_CD
            WHERE DATEDIFF(DAY, fir.REG_DT, GETDATE()) BETWEEN @FromDay AND @ToDay
              AND fir.REG_DT BETWEEN @FromDate AND @ToDate
              AND (
                    @ActType = 'ALL'
                 OR (@ActType = 'BNS' AND tca.ACT_CD = 4375)
                 OR (@ActType = 'POCSO' AND (
                        tca.SECTION_CD LIKE '4375-64%' OR tca.SECTION_CD LIKE '4375-65%' OR 
                        tca.SECTION_CD LIKE '4375-66%' OR tca.SECTION_CD LIKE '4375-67%' OR 
                        tca.SECTION_CD LIKE '4375-68%' OR tca.SECTION_CD LIKE '4375-70%' OR 
                        tca.SECTION_CD LIKE '4375-71%' OR tca.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                 ))
                 OR (@ActType = 'BNSS' AND tca.ACT_CD = 4377 AND tca.SECTION_CD = '4377-194')
              )
              AND (
                    (@District = 'KARAIKAL' AND ps.PS_CODE LIKE '26001%')
                 OR (@District = 'PUDUCHERRY' AND ps.PS_CODE LIKE '26002%')
                 OR (@District = 'OTHER' AND ps.PS_CODE NOT LIKE '26001%' AND ps.PS_CODE NOT LIKE '26002%')
              )
              AND NOT EXISTS (
                  SELECT 1 FROM t_final_report fr WHERE fr.FIR_REG_NUM = fir.FIR_REG_NUM AND fr.RECORD_STATUS <> 'D'
              )
            GROUP BY fir.FIR_REG_NUM
            ORDER BY REG_DT DESC";

            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@FromDay", SqlDbType.Int).Value = fromDay;
                cmd.Parameters.Add("@ToDay", SqlDbType.Int).Value = toDay;
                cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Value.Date;
                cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Value.Date.AddDays(1).AddSeconds(-1);
                cmd.Parameters.Add("@ActType", SqlDbType.VarChar).Value = actType;
                cmd.Parameters.Add("@District", SqlDbType.VarChar).Value = district ?? (object)DBNull.Value;

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new PendingCaseDetailModel
                        {
                            FIR_REG_NUM = reader["FIR_REG_NUM"].ToString(),
                            REG_DT = Convert.ToDateTime(reader["REG_DT"]),
                            PS_NAME = reader["PS_NAME"].ToString(),
                            ACT_CD = reader["ACT_CD"].ToString(),
                            SECTION_CD = reader["SECTION_CD"].ToString()
                        });
                    }
                }
            }

            ViewBag.District = district;
            ViewBag.FromDay = fromDay;
            ViewBag.ToDay = toDay;
            ViewBag.FromDate = fromDate.Value.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.Value.ToString("yyyy-MM-dd");
            ViewBag.ActType = actType;

            return View(list);
        }
    }
}






/*using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class PendingCasesController : Controller
    {
        private readonly IConfiguration _configuration;

        public PendingCasesController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ================= GET =================
        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.FromDate = DateTime.Today.AddDays(-30).ToString("yyyy-MM-dd");
            ViewBag.ToDate = DateTime.Today.ToString("yyyy-MM-dd");
            ViewBag.ActType = "ALL";

            return View(new List<PendingCasesModel>());
        }

        // ================= POST =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate, string actType)
        {
            var list = new List<PendingCasesModel>();

            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");
            ViewBag.ActType = actType;

            string connStr = _configuration.GetConnectionString("ReportsDB");

            string query = @"
;WITH PendingBase AS
(
    SELECT DISTINCT
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,
        fir.FIR_REG_NUM,
        DATEDIFF(DAY, fir.REG_DT, GETDATE()) AS Pending_Days
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tca.RECORD_STATUS <> 'D'
    INNER JOIN Puducherry_PS_Name ps 
        ON ps.PS_CODE = fir.PS_CD
    WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
      AND
      (
            @ActType = 'ALL'

         OR (@ActType = 'BNS'
             AND tca.ACT_CD = 4375)

         OR (@ActType = 'POCSO'
             AND (
                    tca.SECTION_CD LIKE '4375-64%'
                 OR tca.SECTION_CD LIKE '4375-65%'
                 OR tca.SECTION_CD LIKE '4375-66%'
                 OR tca.SECTION_CD LIKE '4375-67%'
                 OR tca.SECTION_CD LIKE '4375-68%'
                 OR tca.SECTION_CD LIKE '4375-70%'
                 OR tca.SECTION_CD LIKE '4375-71%'
                 OR tca.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
             ))

         OR (@ActType = 'BNSS'
             AND tca.ACT_CD = 4377
             AND tca.SECTION_CD IN ('4377-194'))
      )
      AND NOT EXISTS (
            SELECT 1
            FROM t_final_report fr
            WHERE fr.FIR_REG_NUM = fir.FIR_REG_NUM
              AND fr.RECORD_STATUS <> 'D'
      )
)

SELECT
    District,

    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 1   AND 15  THEN FIR_REG_NUM END) AS Days1_15,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 16  AND 30  THEN FIR_REG_NUM END) AS Days16_30,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 31  AND 45  THEN FIR_REG_NUM END) AS Days31_45,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 46  AND 60  THEN FIR_REG_NUM END) AS Days46_60,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 61  AND 90  THEN FIR_REG_NUM END) AS Days61_90,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 91  AND 120 THEN FIR_REG_NUM END) AS Days91_120,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 121 AND 150 THEN FIR_REG_NUM END) AS Days121_150,
    COUNT(DISTINCT CASE WHEN Pending_Days BETWEEN 151 AND 180 THEN FIR_REG_NUM END) AS Days151_180,
    COUNT(DISTINCT CASE WHEN Pending_Days > 180         THEN FIR_REG_NUM END) AS DaysMore180,

    COUNT(DISTINCT FIR_REG_NUM) AS TotalPending

FROM PendingBase
GROUP BY District
ORDER BY District;";

            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value =
                    toDate.Date.AddDays(1).AddSeconds(-1);
                cmd.Parameters.Add("@ActType", SqlDbType.VarChar).Value = actType;

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new PendingCasesModel
                        {
                            District = reader["District"]?.ToString() ?? "",
                            Days1_15 = Convert.ToInt32(reader["Days1_15"]),
                            Days16_30 = Convert.ToInt32(reader["Days16_30"]),
                            Days31_45 = Convert.ToInt32(reader["Days31_45"]),
                            Days46_60 = Convert.ToInt32(reader["Days46_60"]),
                            Days61_90 = Convert.ToInt32(reader["Days61_90"]),
                            Days91_120 = Convert.ToInt32(reader["Days91_120"]),
                            Days121_150 = Convert.ToInt32(reader["Days121_150"]),
                            Days151_180 = Convert.ToInt32(reader["Days151_180"]),
                            DaysMore180 = Convert.ToInt32(reader["DaysMore180"]),
                            TotalPending = Convert.ToInt32(reader["TotalPending"])
                        });
                    }
                }
            }

            return View(list);
        }

        // ================= DETAILED VIEW =================
        [HttpGet]
        public IActionResult Details(string district, int fromDay, int toDay, DateTime fromDate, DateTime toDate, string actType)
        {
            var list = new List<PendingCaseDetailModel>(); // Model to hold detailed FIR info
            string connStr = _configuration.GetConnectionString("ReportsDB");

            string query = @"
SELECT 
    fir.FIR_REG_NUM,
    MIN(fir.REG_DT) AS REG_DT,       
    MIN(ps.PS_NAME) AS PS_NAME,      
    MIN(tca.ACT_CD) AS ACT_CD,
    MIN(tca.SECTION_CD) AS SECTION_CD,
    DATEDIFF(DAY, MIN(fir.REG_DT), GETDATE()) AS Pending_Days
FROM t_fir_registration fir
INNER JOIN t_crime_act_section tca 
    ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
   AND tca.RECORD_STATUS <> 'D'
INNER JOIN Puducherry_PS_Name ps 
    ON ps.PS_CODE = fir.PS_CD
WHERE DATEDIFF(DAY, fir.REG_DT, GETDATE()) BETWEEN @FromDay AND @ToDay
  AND fir.REG_DT BETWEEN @FromDate AND @ToDate
  AND (
        @ActType = 'ALL'
     OR (@ActType = 'BNS' AND tca.ACT_CD = 4375)
     OR (@ActType = 'POCSO' AND (
                tca.SECTION_CD LIKE '4375-64%' OR
                tca.SECTION_CD LIKE '4375-65%' OR
                tca.SECTION_CD LIKE '4375-66%' OR
                tca.SECTION_CD LIKE '4375-67%' OR
                tca.SECTION_CD LIKE '4375-68%' OR
                tca.SECTION_CD LIKE '4375-70%' OR
                tca.SECTION_CD LIKE '4375-71%' OR
                tca.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
          ))
     OR (@ActType = 'BNSS' AND tca.ACT_CD = 4377 AND tca.SECTION_CD = '4377-194')
  )
  AND (
        (@District = 'KARAIKAL' AND ps.PS_CODE LIKE '26001%')
     OR (@District = 'PUDUCHERRY' AND ps.PS_CODE LIKE '26002%')
     OR (@District = 'OTHER' AND ps.PS_CODE NOT LIKE '26001%' AND ps.PS_CODE NOT LIKE '26002%')
  )
  AND NOT EXISTS (
      SELECT 1
      FROM t_final_report fr
      WHERE fr.FIR_REG_NUM = fir.FIR_REG_NUM
        AND fr.RECORD_STATUS <> 'D'
  )
GROUP BY fir.FIR_REG_NUM
ORDER BY REG_DT DESC
";

            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.Add("@FromDay", SqlDbType.Int).Value = fromDay;
                cmd.Parameters.Add("@ToDay", SqlDbType.Int).Value = toDay;
                cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate.Date;
                cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate.Date.AddDays(1).AddSeconds(-1);
                cmd.Parameters.Add("@ActType", SqlDbType.VarChar).Value = actType;
                cmd.Parameters.Add("@District", SqlDbType.VarChar).Value = district;

                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        list.Add(new PendingCaseDetailModel
                        {
                            FIR_REG_NUM = reader["FIR_REG_NUM"].ToString(),
                            REG_DT = Convert.ToDateTime(reader["REG_DT"]),
                            PS_NAME = reader["PS_NAME"].ToString(),
                            ACT_CD = reader["ACT_CD"].ToString(),
                            SECTION_CD = reader["SECTION_CD"].ToString()
                            
                        });
                    }
                }
            }

            ViewBag.District = district;
            ViewBag.FromDay = fromDay;
            ViewBag.ToDay = toDay;
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");
            ViewBag.ActType = actType;

            return View(list);
        }


    }
}
*/