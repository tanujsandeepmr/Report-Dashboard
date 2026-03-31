using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;

namespace ReportsApp.Controllers
{
    public class WeeklyPPTController : BaseController
    {
        private readonly IConfiguration _configuration;

        public WeeklyPPTController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult FIRChargeSheetBNS()
        {
            var model = new DateRangeModel();
            ViewBag.Data = new List<FIRChargeSheetBNSModel>();
            return View(model);
        }

        [HttpPost]
        public IActionResult FIRChargeSheetBNS(DateRangeModel model)
        {
            var data = new List<FIRChargeSheetBNSModel>();

            string sql = @";WITH IIF_DATA AS (
                            SELECT  
                                SUM(IIF1) AS IIF1_BNS,
                                SUM(IIF5) AS IIF5_BNS,
                                CONCAT(
                                    SUM(IIF5),
                                    ' (',
                                    FORMAT(
                                        CASE 
                                            WHEN SUM(IIF1) = 0 THEN 0
                                            ELSE (SUM(IIF5) * 100.0) / SUM(IIF1)
                                        END,
                                        'N2'
                                    ),
                                    '%)'
                                ) AS IIF5_BNS_Formatted
                            FROM
                            (
                                -- IIF1 count
                                SELECT COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1, 0 AS IIF5
                                FROM t_fir_registration fir
                                INNER JOIN m_state ms 
                                    ON ms.state_cd = fir.state_cd AND ms.lang_cd = 99
                                INNER JOIN t_crime_act_section tca 
                                    ON tca.FIR_REG_NUM = fir.FIR_REG_NUM 
                                   AND tca.RECORD_STATUS <> 'D'
                                WHERE fir.reg_dt BETWEEN @fromdate AND @Todate
                                  AND tca.act_cd IN (4375)

                                UNION ALL

                                -- IIF5 count
                                SELECT 0 AS IIF1, COUNT(DISTINCT tfr.FIR_REG_NUM) AS IIF5
                                FROM t_fir_registration fir
                                INNER JOIN m_state ms 
                                    ON ms.state_cd = fir.state_cd AND ms.lang_cd = 99
                                INNER JOIN t_crime_act_section tca 
                                    ON tca.FIR_REG_NUM = fir.FIR_REG_NUM 
                                   AND tca.RECORD_STATUS <> 'D'
                                INNER JOIN t_final_report tfr 
                                    ON tfr.fir_reg_num = fir.fir_reg_num 
                                   AND tfr.record_status <> 'D'
                                WHERE fir.reg_dt BETWEEN @fromdate AND @Todate
                                  AND tca.act_cd IN (4375)
                            ) T
                        ),

                        CS_60 AS (
                           SELECT 
                                SUM(Cases_90days) AS Total_Cases_60days,
                                SUM(BNS_60days_out_of_column3) AS Chargesheet_60days
                            FROM
                            (
                                SELECT 
                                    COUNT(DISTINCT CASE 
                                        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                        THEN fir.FIR_REG_NUM 
                                    END) AS Cases_90days,

                                    COUNT(DISTINCT CASE 
                                        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                         AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 
                                        THEN tfr.FIR_REG_NUM  
                                    END) AS BNS_60days_out_of_column3
                                FROM t_fir_registration fir 
                                JOIN m_state st 
                                    ON st.STATE_CD = fir.STATE_CD 
                                   AND st.lang_cd = 99 
                                JOIN t_crime_act_section tcas 
                                    ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM 
                                   AND tcas.RECORD_STATUS <> 'D' 
                                LEFT JOIN (
                                    SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT 
                                    FROM t_final_report 
                                    WHERE RECORD_STATUS <> 'D'
                                    GROUP BY fir_reg_num
                                ) tfr 
                                    ON tfr.fir_reg_num = fir.fir_reg_num 
                                LEFT JOIN t_court_disposal tcd 
                                    ON tcd.fir_reg_num = fir.fir_reg_num 
                                   AND tcd.record_status <> 'D'
                                WHERE fir.REG_DT BETWEEN @fromdate AND @Todate

                                -- ❌ EXCLUDED SECTIONS
                                AND fir.FIR_REG_NUM NOT IN (
                                    SELECT DISTINCT FIR_REG_NUM 
                                    FROM t_crime_act_section 
                                    WHERE SECTION_CD IN (
                                        '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                        '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                        '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)',
                                        '4375-111(7)','4375-113(2)(a)','4375-113(2)(b)','4375-113(3)',
                                        '4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                                        '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)',
                                        '4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)',
                                        '4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
                                        '4375-143(7)','4375-145','4375-147','4375-148','4375-149',
                                        '4375-152','4375-153','4375-156','4375-158','4375-159',
                                        '4375-160','4375-178','4375-179','4375-181','4375-230(1)',
                                        '4375-230(2)','4375-231','4375-232(2)','4375-260(a)',
                                        '4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
                                        '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                                        '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)',
                                        '4375-331(7)','4375-331(8)','4375-332(a)','4375-338',
                                        '4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                                        '4375-343','4375-80(2)','4375-89','4375-90(2)'
                                    )
                                    AND RECORD_STATUS <> 'D'
                                    AND FIR_REG_NUM IS NOT NULL
                                )

                                -- ✅ ONLY ACT 4375 (BNS)
                                AND fir.FIR_REG_NUM IN (
                                    SELECT DISTINCT FIR_REG_NUM 
                                    FROM t_crime_act_section  
                                    WHERE act_cd = '4375'
                                      AND RECORD_STATUS <> 'D'
                                      AND FIR_REG_NUM IS NOT NULL
                                )
                            ) Y
                        ),

                        CS_90 AS (
                               SELECT 
                                SUM(Cases_90days) AS Total_Cases_90days,
                                SUM(BNS_60days_out_of_column3) AS Chargesheet_90days
                            FROM ( 
                                SELECT
                                    COUNT(DISTINCT CASE 
                                        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
                                        THEN fir.FIR_REG_NUM 
                                    END) AS Cases_90days,

                                    COUNT(DISTINCT CASE 
                                        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
                                         AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 
                                        THEN tfr.FIR_REG_NUM  
                                    END) AS BNS_60days_out_of_column3
                                FROM t_fir_registration fir 
                                JOIN m_state st 
                                    ON st.STATE_CD = fir.STATE_CD 
                                   AND st.lang_cd = 99 
                                JOIN t_crime_act_section tcas 
                                    ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM 
                                   AND tcas.RECORD_STATUS <> 'D' 
                                LEFT JOIN (
                                    SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT 
                                    FROM t_final_report 
                                    WHERE RECORD_STATUS <> 'D'
                                    GROUP BY fir_reg_num
                                ) tfr 
                                    ON tfr.fir_reg_num = fir.fir_reg_num 
                                LEFT JOIN t_court_disposal tcd 
                                    ON tcd.fir_reg_num = fir.fir_reg_num 
                                   AND tcd.record_status <> 'D'
                                WHERE fir.REG_DT BETWEEN @fromdate AND @Todate
                                  AND fir.FIR_REG_NUM IN (
                                        SELECT DISTINCT FIR_REG_NUM 
                                        FROM t_crime_act_section 
                                        WHERE SECTION_CD IN (
                                            '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                            '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                            '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)',
                                            '4375-111(7)','4375-113(2)(a)','4375-113(2)(b)','4375-113(3)',
                                            '4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                                            '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)',
                                            '4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)',
                                            '4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
                                            '4375-143(7)','4375-145','4375-147','4375-148','4375-149',
                                            '4375-152','4375-153','4375-156','4375-158','4375-159',
                                            '4375-160','4375-178','4375-179','4375-181','4375-230(1)',
                                            '4375-230(2)','4375-231','4375-232(2)','4375-260(a)',
                                            '4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
                                            '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                                            '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)',
                                            '4375-331(7)','4375-331(8)','4375-332(a)','4375-338',
                                            '4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                                            '4375-343','4375-80(2)','4375-89','4375-90(2)'
                                        )
                                        AND RECORD_STATUS <> 'D'
                                        AND FIR_REG_NUM IS NOT NULL
                                  )
                            ) Z
                        )

                        SELECT
                            IIF1_BNS,
                            IIF5_BNS_Formatted AS IIF5_BNS,
                            CONCAT(Chargesheet_60days, ' (', FORMAT(CASE WHEN Total_Cases_60days = 0 THEN 0 ELSE (Chargesheet_60days * 100.0) / Total_Cases_60days END,'N2'), '%)') AS Chargesheet_Completed_Within_60days,
                            CONCAT(Chargesheet_90days, ' (', FORMAT(CASE WHEN Total_Cases_90days = 0 THEN 0 ELSE (Chargesheet_90days * 100.0) / Total_Cases_90days END,'N2'), '%)') AS Chargesheet_Completed_Within_90days
                        FROM IIF_DATA
                        CROSS JOIN CS_60
                        CROSS JOIN CS_90;";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn)
            {
                CommandType = CommandType.Text
            };

            DateTime fromDate = model.FromDate.Date; 
            DateTime toDate = model.ToDate.Date.AddDays(1).AddSeconds(-1); 

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                data.Add(new FIRChargeSheetBNSModel
                {
                    IIF1_BNS = reader["IIF1_BNS"] != DBNull.Value ? Convert.ToInt32(reader["IIF1_BNS"]) : 0,
                    IIF5_BNS = reader["IIF5_BNS"]?.ToString() ?? "-",
                    Chargesheet_Completed_Within_60days = reader["Chargesheet_Completed_Within_60days"]?.ToString() ?? "-",
                    Chargesheet_Completed_Within_90days = reader["Chargesheet_Completed_Within_90days"]?.ToString() ?? "-"
                });
            }

            ViewBag.Data = data;
            return View(model);
        }

    [HttpGet]
        public IActionResult RapePOCSO(DateRangeModel model)
        {
            // FIRST LOAD → no data
            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<RapePOCSOModel>());
            }

            var data = new List<RapePOCSOModel>();

            string sql = @" SELECT
                            SUM(BNS_cases_registered) AS Total_Cases,

                            CONCAT(
                                SUM(BNS_chargesheet_registered),
                                ' (',
                                FORMAT(
                                    CASE 
                                        WHEN SUM(BNS_cases_registered) = 0 THEN 0
                                        ELSE (SUM(BNS_chargesheet_registered) * 100.0)
                                             / SUM(BNS_cases_registered)
                                    END,
                                    'N2'
                                ),
                                '%)'
                            ) AS Total_Chargesheeted_Percentage,

                            CONCAT(
                                SUM(BNS_60days_out_of_column3),
                                ' (',
                                FORMAT(
                                    CASE 
                                        WHEN SUM(Cases_60days_eligible) = 0 THEN 0
                                        ELSE (SUM(BNS_60days_out_of_column3) * 100.0)
                                             / SUM(Cases_60days_eligible)
                                    END,
                                    'N2'
                                ),
                                '%)'
                            ) AS Chargesheet_Within_60Days_Percentage

                        FROM (
                            SELECT
                                COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,

                                COUNT(DISTINCT
                                    CASE 
                                        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                        THEN fir.FIR_REG_NUM
                                    END
                                ) AS Cases_60days_eligible,

                                COUNT(DISTINCT
                                    CASE 
                                        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                         AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                        THEN tfr.FIR_REG_NUM
                                    END
                                ) AS BNS_60days_out_of_column3,

                                COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered

                            FROM t_fir_registration fir
                            JOIN t_crime_act_section tcas
                                ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM
                               AND tcas.RECORD_STATUS <> 'D'

                            LEFT JOIN (
                                SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                FROM t_final_report
                                WHERE RECORD_STATUS <> 'D'
                                GROUP BY fir_reg_num
                            ) tfr
                                ON tfr.fir_reg_num = fir.fir_reg_num

                            WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
                              AND fir.FIR_REG_NUM IN (
                                    SELECT DISTINCT FIR_REG_NUM
                                    FROM t_crime_act_section
                                    WHERE (
                                        SECTION_CD LIKE '4375-64%' OR
                                        SECTION_CD LIKE '4375-65%' OR
                                        SECTION_CD LIKE '4375-66%' OR
                                        SECTION_CD LIKE '4375-67%' OR
                                        SECTION_CD LIKE '4375-68%' OR
                                        SECTION_CD LIKE '4375-70%' OR
                                        SECTION_CD LIKE '4375-71%' OR
                                        SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                                    )
                                    AND RECORD_STATUS <> 'D'
                                    AND FIR_REG_NUM IS NOT NULL
                              )
                        ) X;
                        ";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            DateTime fromDate = model.FromDate.Date;
            DateTime toDate = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate;

            conn.Open();
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                data.Add(new RapePOCSOModel
                {
                    TotalCases = reader["Total_Cases"] != DBNull.Value
                                    ? Convert.ToInt32(reader["Total_Cases"])
                                    : 0,

                    TotalChargesheetedPercentage =
                        reader["Total_Chargesheeted_Percentage"]?.ToString() ?? "-",

                    ChargesheetWithin60DaysPercentage =
                        reader["Chargesheet_Within_60Days_Percentage"]?.ToString() ?? "-"
                });
            }

            ViewBag.DateModel = model;
            return View(data);
        }
        [HttpGet]
        public IActionResult ZeroFIR(DateRangeModel model)
        {
            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<ZeroFIRModel>());
            }

            var data = new List<ZeroFIRModel>();

            string sql = @"
        SELECT 
            COUNT(DISTINCT tfr_outer.fir_reg_num) AS RegisteredIntraState,
            COUNT(DISTINCT CASE 
                WHEN tfr_outer.transfer_state = tfr_outer.state_cd 
                THEN tfr_outer.fir_reg_num 
            END) AS TransferredIntraState,
            COUNT(DISTINCT CASE 
                WHEN tfr_outer.transfer_state = tfr_outer.state_cd 
                THEN tfr_outer.fir_reg_num 
            END) AS ConvertedintoFIRsIntraState,
            0 AS RegisteredInterState,
            COUNT(DISTINCT CASE 
                WHEN tfr_outer.transfer_state IS NOT NULL 
                 AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                THEN tfr_outer.fir_reg_num 
            END) AS TransferredInterState,
            COUNT(DISTINCT CASE 
                WHEN tfr_outer.transfer_state IS NOT NULL 
                 AND tfr_outer.transfer_state <> tfr_outer.state_cd 
                THEN tfr_outer.fir_reg_num 
            END) AS ConvertedintoFIRsInterState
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
            AND tfr_outer.record_status <> 'D';
    ";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            DateTime fromDate = model.FromDate.Date;
            DateTime toDate = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDate;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDate;

            conn.Open();
            using var reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                data.Add(new ZeroFIRModel
                {
                    RegisteredIntraState = Convert.ToInt32(reader["RegisteredIntraState"]),
                    TransferredIntraState = Convert.ToInt32(reader["TransferredIntraState"]),
                    ConvertedintoFIRsIntraState = Convert.ToInt32(reader["ConvertedintoFIRsIntraState"]),
                    RegisteredInterState = Convert.ToInt32(reader["RegisteredInterState"]),
                    TransferredInterState = Convert.ToInt32(reader["TransferredInterState"]),
                    ConvertedintoFIRsInterState = Convert.ToInt32(reader["ConvertedintoFIRsInterState"])
                });
            }

            ViewBag.DateModel = model;
            return View(data);
        }

        public IActionResult NewOffence(DateRangeModel model)
        {
            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<NewOffenceModel>());
            }

            var data = new List<NewOffenceModel>();

            string sql = @"
                ;WITH AllCases AS (
                    SELECT 'Organised_Crime_111' AS category, tfrp.CHARGSHEET_OR_NOT
                    FROM t_fir_registration tfr
                    INNER JOIN t_crime_act_section tca 
                        ON tca.fir_reg_num = tfr.fir_reg_num AND tca.record_status <> 'D'
                    LEFT JOIN t_final_report tfrp 
                        ON tfrp.fir_reg_num = tfr.fir_reg_num AND tfrp.record_status <> 'D'
                    WHERE tfr.reg_dt BETWEEN @FromDate AND @ToDate AND tca.section_cd = '4375-111'

                    UNION ALL

                    SELECT 'Organised_Crime_112', tfrp.CHARGSHEET_OR_NOT
                    FROM t_fir_registration tfr
                    INNER JOIN t_crime_act_section tca 
                        ON tca.fir_reg_num = tfr.fir_reg_num AND tca.record_status <> 'D'
                    LEFT JOIN t_final_report tfrp 
                        ON tfrp.fir_reg_num = tfr.fir_reg_num AND tfrp.record_status <> 'D'
                    WHERE tfr.reg_dt BETWEEN @FromDate AND @ToDate AND tca.section_cd = '4375-112'

                    UNION ALL

                    SELECT 'Terrorist_Act', tfrp.CHARGSHEET_OR_NOT
                    FROM t_fir_registration tfr
                    INNER JOIN t_crime_act_section tca 
                        ON tca.fir_reg_num = tfr.fir_reg_num AND tca.record_status <> 'D'
                    LEFT JOIN t_final_report tfrp 
                        ON tfrp.fir_reg_num = tfr.fir_reg_num AND tfrp.record_status <> 'D'
                    WHERE tfr.reg_dt BETWEEN @FromDate AND @ToDate AND tca.section_cd = '4375-113'

                    UNION ALL

                    SELECT 'Snatching', tfrp.CHARGSHEET_OR_NOT
                    FROM t_fir_registration tfr
                    INNER JOIN t_crime_act_section tca 
                        ON tca.fir_reg_num = tfr.fir_reg_num AND tca.record_status <> 'D'
                    LEFT JOIN t_final_report tfrp 
                        ON tfrp.fir_reg_num = tfr.fir_reg_num AND tfrp.record_status <> 'D'
                    WHERE tfr.reg_dt BETWEEN @FromDate AND @ToDate AND tca.section_cd LIKE '4375-304%'

                    UNION ALL

                    SELECT 'Mob_Lynching', tfrp.CHARGSHEET_OR_NOT
                    FROM t_fir_registration tfr
                    INNER JOIN t_crime_act_section tca 
                        ON tca.fir_reg_num = tfr.fir_reg_num AND tca.record_status <> 'D'
                    LEFT JOIN t_final_report tfrp 
                        ON tfrp.fir_reg_num = tfr.fir_reg_num AND tfrp.record_status <> 'D'
                    WHERE tfr.reg_dt BETWEEN @FromDate AND @ToDate AND tca.section_cd = '4375-103(2)'

                    UNION ALL

                    SELECT 'Mob_Assault', tfrp.CHARGSHEET_OR_NOT
                    FROM t_fir_registration tfr
                    INNER JOIN t_crime_act_section tca 
                        ON tca.fir_reg_num = tfr.fir_reg_num AND tca.record_status <> 'D'
                    LEFT JOIN t_final_report tfrp 
                        ON tfrp.fir_reg_num = tfr.fir_reg_num AND tfrp.record_status <> 'D'
                    WHERE tfr.reg_dt BETWEEN @FromDate AND @ToDate AND tca.section_cd = '4375-117(4)'
                )
                SELECT 
                    COUNT(*) AS TotalCases,
                    SUM(CASE WHEN CHARGSHEET_OR_NOT = 'Y' THEN 1 ELSE 0 END) AS ChargesheetedCases,
                    SUM(CASE WHEN CHARGSHEET_OR_NOT <> 'Y' OR CHARGSHEET_OR_NOT IS NULL THEN 1 ELSE 0 END) AS ChargesheetPending
                FROM AllCases;
                ";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = model.FromDate.Date;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            conn.Open();
            using var reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                data.Add(new NewOffenceModel
                {
                    TotalCases = Convert.ToInt32(reader["TotalCases"]),
                    ChargesheetedCases = Convert.ToInt32(reader["ChargesheetedCases"]),
                    ChargesheetPending = Convert.ToInt32(reader["ChargesheetPending"])
                });
            }

            ViewBag.DateModel = model;
            return View(data); 
        }
        public IActionResult ForensicVisits(DateRangeModel model)
        {
           
            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<ForensicVisitModel>());
            }

            var data = new List<ForensicVisitModel>();

            string sql = @"
            SELECT COUNT(DISTINCT fir.FIR_REG_NUM)AS BNS_cases_registered 
            FROM t_fir_registration fir 
                 JOIN m_state st ON st.STATE_CD = fir.STATE_CD AND ST.lang_cd = 99 
                 WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate AND fir.FIR_REG_NUM IN (SELECT DISTINCT FIR_REG_NUM FROM t_crime_act_section 
	            WHERE SECTION_CD IN ('4375-103(1)','4375-103(2)','4375-105','4375-107','4375-108','4375-109(1)','4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)','4375-112',
            '4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)','4375-117(2)','4375-117(4)','4375-119(1)','4375-119(2)','4375-120(1)','4375-120(2)','4375-121(2)','4375-123','4375-124(1)','4375-124(2)','4375-139(1)',
            '4375-140(1)','4375-140(2)','4375-140(3)','4375-140(4)','4375-141','4375-143(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-144(1)','4375-144(2)','4375-145','4375-147','4375-148','4375-149','4375-150','4375-151','4375-152',
            '4375-153','4375-154','4375-155','4375-156','4375-158','4375-159','4375-160','4375-162','4375-178','4375-179','4375-180','4375-181','4375-187','4375-188','4375-229(1)','4375-230(1)','4375-230(2)','4375-232','4375-238(a)',
            '4375-248(b)','4375-250(a)','4375-251(a)','4375-253(a)','4375-254','4375-257','4375-258','4375-259(a)','4375-260(a)','4375-260(b)','4375-263(c)','4375-263(d)','4375-263(e)','4375-283','4375-295','4375-305','4375-306',
            '4375-307','4375-308(2)','4375-308(4)','4375-308(5)','4375-308(6)','4375-308(7)','4375-309(4)','4375-309(5)','4375-309(6)','4375-310(2)','4375-310(3)','4375-310(4)','4375-310(5)','4375-310(6)','4375-311','4375-312','4375-313',
            '4375-316(3)','4375-316(4)','4375-316(5)','4375-317(3)','4375-317(4)','4375-318(4)','4375-326(d)','4375-326(f)','4375-326(g)','4375-327(1)','4375-327(2)','4375-328','4375-331(5)','4375-331(6)','4375-331(7)','4375-331(8)',
            '4375-332(a)','4375-332(b)','4375-333','4375-336(3)','4375-337','4375-338','4375-339','4375-341(1)','4375-341(2)','4375-342(1)','4375-342(2)','4375-343','4375-344','4375-351(3)','4375-55','4375-57','4375-58(a)','4375-59(b)','4375-64(1)',
            '4375-67','4375-69','4375-76','4375-80(2)','4375-81','4375-82(1)','4375-82(2)','4375-83','4375-87','4375-89','4375-90(1)','4375-90(2)','4375-91','4375-92','4375-93','4375-95','4375-96','4375-97','4375-98','4375-99') 
            AND RECORD_STATUS<>'D' AND FIR_REG_NUM IS NOT NULL)";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = model.FromDate.Date;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                data.Add(new ForensicVisitModel
                {
                    BNS_cases_registered = Convert.ToInt32(reader["BNS_cases_registered"]) 
                });
            }

            return View(data); 
        }

        public IActionResult NAFIS(DateRangeModel model)
        {

            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<NAFISModel>());
            }

            var data = new List<NAFISModel>();

            string sql = @"SELECT  count(Distinct ARR_SURR_SRNO) as NAFIS
                        FROM t_arrest_memo am
                        JOIN m_police_station ps 
                            ON am.PS_CD = ps.PS_CD 
                            AND ps.LANG_CD = 99
                        JOIN t_fir_act_section fas
                            ON fas.FIR_REG_NUM = am.FIR_REG_NUM
                            AND fas.act_cd = 4375
                        WHERE am.ARREST_SURRENDER_DT BETWEEN @FromDate AND @ToDate;";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            conn.Open();
            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = model.FromDate.Date;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                data.Add(new NAFISModel
                {
                    NAFIS = Convert.ToInt32(reader["NAFIS"])
                });
            }

            return View(data);
        }
        [HttpGet]
        public IActionResult ArrestPhotos(DateRangeModel model)
        {
            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<ArrestPhotoModel>());
            }

            var data = new List<ArrestPhotoModel>();

            string sql = @"SELECT
    (
        SELECT COUNT(DISTINCT fir.FIR_REG_NUM)
        FROM t_fir_registration fir
        INNER JOIN m_state ms 
            ON ms.state_cd = fir.state_cd 
            AND ms.lang_cd = 99
        INNER JOIN t_crime_act_section tca 
            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM
            AND tca.RECORD_STATUS <> 'D'
        WHERE fir.reg_dt BETWEEN @FromDate AND @ToDate
          AND tca.act_cd = 4375
    ) AS FIRCount,

    COUNT(accused_srno) AS TotalArrested,

    COUNT(CASE WHEN file_name_status = 'Y'
               THEN accused_srno END) AS PhotosUploaded,

    COUNT(CASE WHEN file_name_status = 'N'
               THEN accused_srno END) AS PhotosNotUploaded
FROM
(
    SELECT DISTINCT
        am.RECORD_CREATED_ON,
        am.fir_reg_num,
        am.accused_srno,
        am.First_name AS accused_name,
        ps.PS,

        STUFF((
            SELECT ', ' + CAST(cas2.SECTION_CD AS VARCHAR(MAX))
            FROM t_crime_act_section cas2
            WHERE cas2.fir_reg_num = am.fir_reg_num
            FOR XML PATH('')
        ), 1, 2, '') AS section_codes,

        CASE 
            WHEN af.file_name IS NULL THEN 'N' 
            ELSE 'Y' 
        END AS file_name_status,

        af.file_desc,

        CASE 
            WHEN tr.CHARGSHEET_OR_NOT IS NULL 
            THEN 'Pending' 
            ELSE tr.CHARGSHEET_OR_NOT 
        END AS chargesheet_status,

        tr.chargesheet_dt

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

    WHERE
        am.RECORD_CREATED_ON 
            BETWEEN @FromDate
            AND @ToDate
) x; ";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = model.FromDate.Date;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            conn.Open();

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                data.Add(new ArrestPhotoModel
                {
                    FIRCount = Convert.ToInt32(reader["FIRCount"]),
                    TotalArrested = Convert.ToInt32(reader["TotalArrested"]),
                    PhotosUploaded = Convert.ToInt32(reader["PhotosUploaded"]),
                    PhotosNotUploaded = Convert.ToInt32(reader["PhotosNotUploaded"])
                });

            }


            ViewBag.DateModel = model;
            return View(data);
        }
        public IActionResult IIF811Dashboard(DateRangeModel model)
        {
            if (!Request.Query.ContainsKey("FromDate"))
            {
                ViewBag.DateModel = new DateRangeModel();
                return View(new List<IIF811DashboardModel>());
            }

            var data = new List<IIF811DashboardModel>();

            string sql = @"
        SELECT
            (SELECT COUNT(mpr.mperson_reg_num)
             FROM t_missing_person_registration mpr
             JOIN m_police_station ps ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             JOIN t_missing_person_act mpa ON mpr.MPERSON_REG_NUM = mpa.MPERSON_REG_NUM
             WHERE mpr.MPERS_REG_DT BETWEEN @FromDate AND @ToDate
               AND mpa.ACT_CD = '3355') AS NONActBNS,
            (SELECT COUNT(mpr.MPERSON_REG_NUM)
             FROM t_missing_person_registration mpr
             JOIN m_police_station ps ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE mpr.MPERS_REG_DT BETWEEN @FromDate AND @ToDate) AS MissingPerson,
            (SELECT COUNT(dbr.DB_INQUEST_NUM)
             FROM t_dead_body_registration dbr
             JOIN m_police_station ps ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE dbr.IS_DB_IDENTIFIED = 'N'
               AND dbr.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS UnidentifiedDeadBody,
            (SELECT COUNT(up.UNIDENT_REG_NUM)
             FROM t_unidentified_person up
             JOIN m_police_station ps ON up.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE up.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS UnIdentifiedPerson,
            (SELECT COUNT(gfd.Gang_fir_srno)
             FROM t_gang_fir_details gfd
             JOIN m_police_station ps ON gfd.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE gfd.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS GangProfile,
            (SELECT COUNT(voc.PS_CD)
             FROM VIEW_REG_GET_GANG_ORG_CRIME_REGISTER_DETAILS voc
             JOIN m_police_station ps ON voc.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE voc.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS GangCriminalActivity,
            (SELECT COUNT(gm.GANG_MEMB_SRNO)
             FROM t_gang_members gm
             JOIN m_police_station ps ON gm.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE gm.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS GangMemberDetailsForm,
            (SELECT COUNT(pi.PROP_REG_NUM)
             FROM t_property_info pi
             JOIN m_police_station ps ON pi.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
             WHERE pi.PROP_BELONG_TO_CD IN ('4','3')
               AND pi.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS UnclaimedAbanded,
            (SELECT COUNT(vpad.Petty_Case_Num)
             FROM VIEW_REG_PREVENTIVE_ACTION_DETAILS vpad
             JOIN m_police_station ps ON vpad.ps_id = ps.PS_CD AND ps.LANG_CD = 99
             WHERE vpad.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) AS PreventionAction,
             (SELECT count(db_inquest_num) as Un_Natural_death
            FROM t_dead_body_registration dbr
            JOIN m_police_station ps ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
            WHERE dbr.IS_DEATH_NATURAL = 'N' AND dbr.RECORD_CREATED_ON BETWEEN @FromDate AND @ToDate) as Un_Natural_death;";

            using var conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB"));
            using var cmd = new SqlCommand(sql, conn);

            cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = model.FromDate.Date;
            cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = model.ToDate.Date.AddDays(1).AddSeconds(-1);

            conn.Open();

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                data.Add(new IIF811DashboardModel
                {
                    NONActBNS = reader.GetInt32(reader.GetOrdinal("NONActBNS")),
                    MissingPerson = reader.GetInt32(reader.GetOrdinal("MissingPerson")),
                    UnidentifiedDeadBody = reader.GetInt32(reader.GetOrdinal("UnidentifiedDeadBody")),
                    UnIdentifiedPerson = reader.GetInt32(reader.GetOrdinal("UnIdentifiedPerson")),
                    GangProfile = reader.GetInt32(reader.GetOrdinal("GangProfile")),
                    GangCriminalActivity = reader.GetInt32(reader.GetOrdinal("GangCriminalActivity")),
                    GangMemberDetailsForm = reader.GetInt32(reader.GetOrdinal("GangMemberDetailsForm")),
                    UnclaimedAbanded = reader.GetInt32(reader.GetOrdinal("UnclaimedAbanded")),
                    PreventionAction = reader.GetInt32(reader.GetOrdinal("PreventionAction")),
                    UnNaturalDeath = reader.GetInt32(reader.GetOrdinal("Un_Natural_Death"))
                });
            }

            ViewBag.DateModel = model;
            return View(data);
        }

    }
}
