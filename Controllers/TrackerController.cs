using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using ReportsApp.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace ReportsApp.Controllers
{
    public class TrackerController : BaseController
    {
        private readonly IConfiguration _configuration;

        public TrackerController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // -----------------------------------------------------
        // INDEX ACTION  (THIS fixes 404)
        // -----------------------------------------------------
        public IActionResult Index(string actType, DateTime? firFromDate, DateTime? firToDate, string districtFilter = "ALL")
        {
            ViewBag.ActType = actType;

            // Default to the current month if no dates are provided
            if (firFromDate == null) firFromDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            if (firToDate == null) firToDate = DateTime.Now;

            ViewBag.FIRFromDate = firFromDate.Value.ToString("yyyy-MM-dd");
            ViewBag.FIRToDate = firToDate.Value.ToString("yyyy-MM-dd");

            List<Tracker> data = new List<Tracker>();

            DateTime startDate = firFromDate.Value.Date;
            DateTime endDate = firToDate.Value.Date.AddDays(1).AddSeconds(-1);

            /* // Show the selected dates in the view (HTML date input)
             ViewBag.FIRFromDate = firFromDate?.ToString("yyyy-MM-dd");
             ViewBag.FIRToDate = firToDate?.ToString("yyyy-MM-dd");

             List<Tracker> data = new List<Tracker>();

             // 1️⃣ SAFE NULL CHECK BEFORE ACCESSING .Value
             if (firFromDate == null || firToDate == null)
             {
                 return View(data);
             }

             // 2️⃣ Convert safely AFTER null check
             DateTime startDate = firFromDate.Value.Date; // 00:00:00
             DateTime endDate = firToDate.Value.Date
                                              .AddDays(1)
                                              .AddSeconds(-1); // 23:59:59 on end date*/


            string sql = "";

            //-----------------------------------------------------
            // 🔥 SWITCH CASE – FULL QUERY FOR EACH FILTER
            //-----------------------------------------------------
            switch (actType)
            {
                case "BNS":
                    sql = @" 

DECLARE @SectionList TABLE (SECTION_CD NVARCHAR(50));

INSERT INTO @SectionList (SECTION_CD)
VALUES 
('4375-103(1)'),('4375-103(2)'),('4375-104'),('4375-105'),('4375-107'),
('4375-109(1)'),('4375-109(2)'),('4375-111(2)(a)'),('4375-111(2)(b)'),
('4375-111(3)'),('4375-111(4)'),('4375-111(5)'),('4375-111(6)'),('4375-111(7)'),
('4375-113(2)(a)'),('4375-113(2)(b)'),('4375-113(3)'),('4375-113(4)'),
('4375-113(5)'),('4375-113(6)'),('4375-113(7)'),('4375-117(3)'),('4375-118(2)'),
('4375-119(2)'),('4375-124(1)'),('4375-139(1)'),('4375-139(2)'),('4375-140(1)'),
('4375-140(2)'),('4375-143(3)'),('4375-143(4)'),('4375-143(5)'),('4375-143(6)'),
('4375-143(7)'),('4375-145'),('4375-147'),('4375-148'),('4375-149'),('4375-152'),
('4375-153'),('4375-156'),('4375-158'),('4375-159'),('4375-160'),('4375-178'),
('4375-179'),('4375-181'),('4375-230(1)'),('4375-230(2)'),('4375-231'),
('4375-232(2)'),('4375-260(a)'),('4375-263(e)'),('4375-309(4)'),('4375-309(6)'),
('4375-310(6)'),('4375-310(2)'),('4375-310(3)'),('4375-317(3)'),('4375-317(4)'),
('4375-326(g)'),('4375-327(2)'),('4375-331(4)'),('4375-331(6)'),('4375-331(8)'),
('4375-331(7)'),('4375-332(a)'),('4375-338'),('4375-339'),('4375-341(1)'),
('4375-341(4)'),('4375-342(1)'),('4375-343'),('4375-80(2)'),('4375-89'),
('4375-90(2)');

;WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60 Days
        COALESCE(bns.Cases_60days, 0) AS Cases_60days,
        COALESCE(bns.BNS_60days_out_of_column3, 0) AS CS_within_60,
        COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS CS_beyond_60,
        COALESCE(bns.Cases_pending_60days, 0) AS Pending_60,

        -- 90 Days
        COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
        COALESCE(bns90.BNS_90days, 0) AS CS_within_90,
        COALESCE(bns90.Pending_Chargesheet, 0) AS Pending_90,
        COALESCE(bns90.BNS_beyond_90days, 0) AS CS_beyond_90,

        -- Total CS/FR Filed
        COALESCE(totalCS.IIF5, 0) AS Total_CS

    FROM Puducherry_PS_Name ps


LEFT JOIN (
    SELECT fir.PS_CD AS PS_CODE, 
           COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
    FROM t_fir_registration fir
    INNER JOIN m_state ms ON ms.state_cd=fir.state_cd AND ms.lang_cd=99
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.act_cd = 4375
    GROUP BY fir.PS_CD
) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE


    LEFT JOIN (
    SELECT fir.PS_CD AS PS_CODE, 
           COUNT(DISTINCT tfr.FIR_REG_NUM) AS IIF5
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
    INNER JOIN t_final_report tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM AND tfr.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tca.act_cd = 4375
    GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE

    ----------------------------
    ----- 60 DAY BNS ----------
    ----------------------------
    LEFT JOIN (
       SELECT 
        st.STATE AS STATE,
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END) AS Cases_60days,
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
        THEN tfr.FIR_REG_NUM END) AS BNS_60days_out_of_column3,
COUNT(DISTINCT CASE 
        WHEN DATEDIFF(DAY,fir.REG_DT,GETDATE()) >= 60 
         AND tfr.CHARGESHEET_DT IS NOT NULL
         AND DATEDIFF(DAY,fir.REG_DT,tfr.CHARGESHEET_DT) > 60 
        THEN tfr.FIR_REG_NUM  
    END) AS BNS_beyond_60days_out_of_column3,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,
        (
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END)
            - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 THEN tfr.FIR_REG_NUM END)
            - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60 THEN tfr.FIR_REG_NUM END)
        ) AS Cases_pending_60days
    FROM t_fir_registration fir
    JOIN m_state st ON st.STATE_CD = fir.STATE_CD AND st.lang_cd = 99
    JOIN t_crime_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT FROM t_final_report GROUP BY FIR_REG_NUM) tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    LEFT JOIN t_court_disposal tcd ON tcd.fir_reg_num = fir.fir_reg_num AND tcd.record_status <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM NOT IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE SECTION_CD IN (
                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147',
                '4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)',
                '4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343',
                '4375-80(2)','4375-89','4375-90(2)'
            ) AND RECORD_STATUS <> 'D'
      )
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE act_cd = '4375' AND RECORD_STATUS <> 'D'
      )
    GROUP BY st.STATE, fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE



    ----------------------------
    ----- 90 DAY BNS ----------
    ----------------------------
LEFT JOIN (
        SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT fir.FIR_REG_NUM) AS Total_Cases,

        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
            THEN fir.FIR_REG_NUM 
        END) AS Cases_90days,

        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
             AND tfr.CHARGESHEET_DT IS NOT NULL
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_90days,

        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
             AND tfr.CHARGESHEET_DT IS NOT NULL
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90 
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_beyond_90days,

        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,

        COUNT(DISTINCT CASE 
            WHEN tfr.FIR_REG_NUM IS NULL 
            THEN fir.FIR_REG_NUM 
        END) AS Pending_Chargesheet

    FROM t_fir_registration fir
    JOIN m_state st ON st.STATE_CD = fir.STATE_CD AND st.LANG_CD = 99
    JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcas.RECORD_STATUS <> 'D'

    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT 
        FROM t_final_report 
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

    LEFT JOIN t_court_disposal tcd 
        ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcd.RECORD_STATUS <> 'D'

    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE SECTION_CD IN (
                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
                '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)',
                '4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
                '4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152',
                '4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
                '4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
                '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)',
                '4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)',
                '4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
            ) AND RECORD_STATUS <> 'D'
      )
    GROUP BY fir.PS_CD
) bns90 ON bns90.PS_CODE = ps.PS_CODE


WHERE 
    (@DistrictFilter = 'ALL' 
        OR CASE 
                WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
                WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
                ELSE 'OTHER'
          END = @DistrictFilter)


)

-- FINAL DISTRICT LEVEL OUTPUT
SELECT 
    District,

    SUM(TotalFIRs) AS [Total FIRs],

     -- 60-DAY BNS: Completed Investigation Timeline (NO COALESCE)
    SUM(Cases_60days) AS [FIRs Completed Investigation Timeline],

    -- 60-DAY BNS: CS/FR Filed (NO COALESCE)
    SUM(CS_within_60) AS [CS/FR Filed - Within Timeline],
    SUM(CS_beyond_60) AS [CS/FR Filed - Beyond Timeline],
    SUM(Pending_60) AS [CS/FR - Pending],

    SUM(Cases_90days) AS [FIRs Within Investigation Timeline],
    SUM(CS_within_90) AS [CS/FR Filed - Within Timeline (90 days)],
    SUM(CS_beyond_90) AS [CS/FR Filed - Beyond Timeline (90 days)],
    SUM(Pending_90) AS [CS/FR Pending (90 days)],

    SUM(Total_CS) AS [Total CS/FR Filed],

    -- Disposal Rate
    CASE 
        WHEN SUM(TotalFIRs) = 0 THEN 0
        ELSE ROUND((SUM(Cases_60days) * 100.0) / SUM(TotalFIRs), 2) 
    END AS [Investigation Disposal Rate (%)],

    -- Compliance Rate
    CASE 
        WHEN SUM(Cases_60days) = 0 THEN 0
        ELSE ROUND((SUM(CS_within_60) * 100.0) / SUM(Cases_60days), 2)
    END AS [Investigation Compliance Rate (%)]

FROM BaseData
GROUP BY District
ORDER BY CASE WHEN District='KARAIKAL' THEN 1 ELSE 2 END;

            ";
                    break;

                case "POCSO":
                    sql = @" 
                ;WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60 Days
       -- 60 Days
COALESCE(bns.Cases_60days, 0) AS Cases_60days,
COALESCE(bns.CS_within_60, 0) AS CS_within_60,
COALESCE(bns.CS_beyond_60, 0) AS CS_beyond_60,
COALESCE(bns.Pending_60, 0) AS Pending_60,


COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
COALESCE(bns90.CS_within_90, 0) AS CS_within_90,
COALESCE(bns90.CS_beyond_90, 0) AS CS_beyond_90,
COALESCE(bns90.Pending_90, 0) AS Pending_90,


        -- Total CS/FR Filed
        COALESCE(totalCS.IIF5, 0) AS Total_CS

    FROM Puducherry_PS_Name ps


LEFT JOIN (
    SELECT 
            fir.PS_CD AS PS_CODE,
            COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
        FROM t_fir_registration fir
        JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
           AND tcas.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND (
                tcas.SECTION_CD LIKE '4375-64%'
                OR tcas.SECTION_CD LIKE '4375-65%'
                OR tcas.SECTION_CD LIKE '4375-66%'
                OR tcas.SECTION_CD LIKE '4375-67%'
                OR tcas.SECTION_CD LIKE '4375-68%'
                OR tcas.SECTION_CD LIKE '4375-70%'
                OR tcas.SECTION_CD LIKE '4375-71%'
                OR tcas.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
          )
        GROUP BY fir.PS_CD

) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE


    LEFT JOIN (
    SELECT 
            fir.PS_CD AS PS_CODE,
            COUNT(DISTINCT tfr.FIR_REG_NUM) AS IIF5
        FROM t_fir_registration fir
        JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        JOIN t_final_report tfr 
            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM AND tfr.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND (
                tcas.SECTION_CD LIKE '4375-64%'
                OR tcas.SECTION_CD LIKE '4375-65%'
                OR tcas.SECTION_CD LIKE '4375-66%'
                OR tcas.SECTION_CD LIKE '4375-67%'
                OR tcas.SECTION_CD LIKE '4375-68%'
                OR tcas.SECTION_CD LIKE '4375-70%'
                OR tcas.SECTION_CD LIKE '4375-71%'
                OR tcas.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
          )
        GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE

    ----------------------------
    ----- 60 DAY BNS ----------
    ----------------------------
    LEFT JOIN (
       SELECT 
            fir.PS_CD AS PS_CODE,

            -- Total POCSO cases
            COUNT(DISTINCT fir.FIR_REG_NUM) AS POCSO_cases_registered,

            -- Cases completed 60 days
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                THEN fir.FIR_REG_NUM END) AS Cases_60days,

            -- CS within 60 days
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                 THEN tfr.FIR_REG_NUM END) AS CS_within_60,

            -- CS beyond 60 days
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                 THEN tfr.FIR_REG_NUM END) AS CS_beyond_60,

            -- Pending CS
            (
                COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                    THEN fir.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                        AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                        THEN tfr.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                        AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                        THEN tfr.FIR_REG_NUM END)
            ) AS Pending_60

        FROM t_fir_registration fir
        JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND (
                tcas.SECTION_CD LIKE '4375-64%'
                OR tcas.SECTION_CD LIKE '4375-65%'
                OR tcas.SECTION_CD LIKE '4375-66%'
                OR tcas.SECTION_CD LIKE '4375-67%'
                OR tcas.SECTION_CD LIKE '4375-68%'
                OR tcas.SECTION_CD LIKE '4375-70%'
                OR tcas.SECTION_CD LIKE '4375-71%'
                OR tcas.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
          )

        GROUP BY fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE



    ----------------------------
    ----- 90 DAY BNS ----------
    ----------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,

        -- Cases 90 days or older
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
                            THEN fir.FIR_REG_NUM END) AS Cases_90days,

        -- CS/FR filed within 90 days
        COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL 
                            AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
                            THEN tfr.FIR_REG_NUM END) AS CS_within_90,

        -- CS/FR filed beyond 90 days
        COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL
                            AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
                            THEN tfr.FIR_REG_NUM END) AS CS_beyond_90,

        -- Pending CS/FR
        COUNT(DISTINCT CASE WHEN tfr.FIR_REG_NUM IS NULL 
                            THEN fir.FIR_REG_NUM END) AS Pending_90

    FROM t_fir_registration fir
    JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND (
            tcas.SECTION_CD LIKE '4375-64%'
            OR tcas.SECTION_CD LIKE '4375-65%'
            OR tcas.SECTION_CD LIKE '4375-66%'
            OR tcas.SECTION_CD LIKE '4375-67%'
            OR tcas.SECTION_CD LIKE '4375-68%'
            OR tcas.SECTION_CD LIKE '4375-70%'
            OR tcas.SECTION_CD LIKE '4375-71%'
            OR tcas.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
      )
    GROUP BY fir.PS_CD
) bns90 ON bns90.PS_CODE = ps.PS_CODE
  

    WHERE ps.PS_CODE LIKE '26001%'  -- KARAIKAL
       OR ps.PS_CODE LIKE '26002%'  -- PUDUCHERRY
)

-- FINAL DISTRICT LEVEL OUTPUT
SELECT 
    District,

    SUM(TotalFIRs) AS [Total FIRs],

     -- 60-DAY BNS: Completed Investigation Timeline (NO COALESCE)
    SUM(Cases_60days) AS [FIRs Completed Investigation Timeline],

    -- 60-DAY BNS: CS/FR Filed (NO COALESCE)
    SUM(CS_within_60) AS [CS/FR Filed - Within Timeline],
    SUM(CS_beyond_60) AS [CS/FR Filed - Beyond Timeline],
    SUM(Pending_60) AS [CS/FR - Pending],

    SUM(Cases_90days) AS [FIRs Within Investigation Timeline],
    SUM(CS_within_90) AS [CS/FR Filed - Within Timeline (90 days)],
    SUM(CS_beyond_90) AS [CS/FR Filed - Beyond Timeline (90 days)],
    SUM(Pending_90) AS [CS/FR Pending (90 days)],

    SUM(Total_CS) AS [Total CS/FR Filed],

    -- Disposal Rate
    CASE 
        WHEN SUM(TotalFIRs) = 0 THEN 0
        ELSE ROUND((SUM(Cases_60days) * 100.0) / SUM(TotalFIRs), 2) 
    END AS [Investigation Disposal Rate (%)],

    -- Compliance Rate
    CASE 
        WHEN SUM(Cases_60days) = 0 THEN 0
        ELSE ROUND((SUM(CS_within_60) * 100.0) / SUM(Cases_60days), 2)
    END AS [Investigation Compliance Rate (%)]

FROM BaseData
GROUP BY District
ORDER BY CASE WHEN District='KARAIKAL' THEN 1 ELSE 2 END;
            ";
                    break;

                case "BNSS":
                    sql = @" 
                ;WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60 Days
       -- 60 Days
COALESCE(bns.Cases_60days, 0) AS Cases_60days,
COALESCE(bns.CS_within_60, 0) AS CS_within_60,
COALESCE(bns.CS_beyond_60, 0) AS CS_beyond_60,
COALESCE(bns.Pending_60, 0) AS Pending_60,


COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
COALESCE(bns90.CS_within_90, 0) AS CS_within_90,
COALESCE(bns90.CS_beyond_90, 0) AS CS_beyond_90,
COALESCE(bns90.Pending_90, 0) AS Pending_90,


        -- Total CS/FR Filed
        COALESCE(totalCS.IIF5, 0) AS Total_CS

    FROM Puducherry_PS_Name ps


LEFT JOIN (
    SELECT fr.PS_CD AS PS_CODE,
            COUNT(DISTINCT fr.FIR_REG_NUM) AS IIF1
        FROM t_fir_registration fr
        JOIN t_fir_act_section fas 
            ON fas.FIR_REG_NUM = fr.FIR_REG_NUM
           AND fas.ACT_CD = '4377'
           AND fas.SECTION_CD = '4377-194'
        WHERE fr.REG_DT BETWEEN @StartDate AND @EndDate
        GROUP BY fr.PS_CD
) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE


    LEFT JOIN (
    SELECT 
            fir.PS_CD AS PS_CODE,
            COUNT(DISTINCT tfr.FIR_REG_NUM) AS IIF5
        FROM t_fir_registration fir
        JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        JOIN t_fir_act_section tfc 
            ON tfc.FIR_REG_NUM = fir.FIR_REG_NUM AND tfc.RECORD_STATUS <> 'D' and tfc.ACT_CD = '4377'
        JOIN t_final_report tfr 
            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM AND tfr.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND tcas.SECTION_CD = '4377-194'
        GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE

    ----------------------------
    ----- 60 DAY BNS ----------
    ----------------------------
    LEFT JOIN (
       SELECT 
            fir.PS_CD AS PS_CODE,

            -- Total POCSO cases
            COUNT(DISTINCT fir.FIR_REG_NUM) AS POCSO_cases_registered,

            -- Cases completed 60 days
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                THEN fir.FIR_REG_NUM END) AS Cases_60days,

            -- CS within 60 days
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                 THEN tfr.FIR_REG_NUM END) AS CS_within_60,

            -- CS beyond 60 days
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                 THEN tfr.FIR_REG_NUM END) AS CS_beyond_60,

            -- Pending CS
            (
                COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                    THEN fir.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                        AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                        THEN tfr.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                                        AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                        THEN tfr.FIR_REG_NUM END)
            ) AS Pending_60

        FROM t_fir_registration fir
        JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        JOIN t_fir_act_section tfc 
            ON tfc.FIR_REG_NUM = fir.FIR_REG_NUM AND tfc.RECORD_STATUS <> 'D' and tfc.ACT_CD = '4377'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND tcas.SECTION_CD = '4377-194'

        GROUP BY fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE



    ----------------------------
    ----- 90 DAY BNS ----------
    ----------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,

        -- Cases 90 days or older
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
                            THEN fir.FIR_REG_NUM END) AS Cases_90days,

        -- CS/FR filed within 90 days
        COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL 
                            AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
                            THEN tfr.FIR_REG_NUM END) AS CS_within_90,

        -- CS/FR filed beyond 90 days
        COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL
                            AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
                            THEN tfr.FIR_REG_NUM END) AS CS_beyond_90,

        -- Pending CS/FR
        COUNT(DISTINCT CASE WHEN tfr.FIR_REG_NUM IS NULL 
                            THEN fir.FIR_REG_NUM END) AS Pending_90

    FROM t_fir_registration fir
    JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        JOIN t_fir_act_section tfc 
            ON tfc.FIR_REG_NUM = fir.FIR_REG_NUM AND tfc.RECORD_STATUS <> 'D' and tfc.ACT_CD = '4377'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND tcas.SECTION_CD = '4377-194'
    GROUP BY fir.PS_CD
) bns90 ON bns90.PS_CODE = ps.PS_CODE
  

    WHERE ps.PS_CODE LIKE '26001%'  -- KARAIKAL
       OR ps.PS_CODE LIKE '26002%'  -- PUDUCHERRY
)

-- FINAL DISTRICT LEVEL OUTPUT
SELECT 
    District,

    SUM(TotalFIRs) AS [Total FIRs],

     -- 60-DAY BNS: Completed Investigation Timeline (NO COALESCE)
    SUM(Cases_60days) AS [FIRs Completed Investigation Timeline],

    -- 60-DAY BNS: CS/FR Filed (NO COALESCE)
    SUM(CS_within_60) AS [CS/FR Filed - Within Timeline],
    SUM(CS_beyond_60) AS [CS/FR Filed - Beyond Timeline],
    SUM(Pending_60) AS [CS/FR - Pending],

    SUM(Cases_90days) AS [FIRs Within Investigation Timeline],
    SUM(CS_within_90) AS [CS/FR Filed - Within Timeline (90 days)],
    SUM(CS_beyond_90) AS [CS/FR Filed - Beyond Timeline (90 days)],
    SUM(Pending_90) AS [CS/FR Pending (90 days)],

    SUM(Total_CS) AS [Total CS/FR Filed],

    -- Disposal Rate
    CASE 
        WHEN SUM(TotalFIRs) = 0 THEN 0
        ELSE ROUND((SUM(Cases_60days) * 100.0) / SUM(TotalFIRs), 2) 
    END AS [Investigation Disposal Rate (%)],

    -- Compliance Rate
    CASE 
        WHEN SUM(Cases_60days) = 0 THEN 0
        ELSE ROUND((SUM(CS_within_60) * 100.0) / SUM(Cases_60days), 2)
    END AS [Investigation Compliance Rate (%)]

FROM BaseData
GROUP BY District
ORDER BY CASE WHEN District='KARAIKAL' THEN 1 ELSE 2 END;

            ";
                    break;

                default: // ALL
                    sql = @" 
                ;WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60 Days
        COALESCE(bns.Cases_60days, 0) AS Cases_60days,
        COALESCE(bns.BNS_60days_out_of_column3, 0) AS CS_within_60,
        COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS CS_beyond_60,
        COALESCE(bns.Cases_pending_60days, 0) AS Pending_60,

        -- 90 Days
        COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
        COALESCE(bns90.BNS_90days, 0) AS CS_within_90,
        COALESCE(bns90.Pending_Chargesheet, 0) AS Pending_90,
        COALESCE(bns90.BNS_beyond_90days, 0) AS CS_beyond_90,

        -- Total CS/FR Filed
        COALESCE(totalCS.IIF5, 0) AS Total_CS

    FROM Puducherry_PS_Name ps


LEFT JOIN (
    SELECT fir.PS_CD AS PS_CODE, 
           COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
    FROM t_fir_registration fir
    INNER JOIN m_state ms ON ms.state_cd=fir.state_cd AND ms.lang_cd=99
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
    GROUP BY fir.PS_CD
) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE


    LEFT JOIN (
    SELECT fir.PS_CD AS PS_CODE, 
           COUNT(DISTINCT tfr.FIR_REG_NUM) AS IIF5
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tca 
        ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
    INNER JOIN t_final_report tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM AND tfr.RECORD_STATUS <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      
    GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE

    ----------------------------
    ----- 60 DAY BNS ----------
    ----------------------------
    LEFT JOIN (
       SELECT 
        st.STATE AS STATE,
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END) AS Cases_60days,
        COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
        THEN tfr.FIR_REG_NUM END) AS BNS_60days_out_of_column3,
COUNT(DISTINCT CASE 
        WHEN DATEDIFF(DAY,fir.REG_DT,GETDATE()) >= 60 
         AND tfr.CHARGESHEET_DT IS NOT NULL
         AND DATEDIFF(DAY,fir.REG_DT,tfr.CHARGESHEET_DT) > 60 
        THEN tfr.FIR_REG_NUM  
    END) AS BNS_beyond_60days_out_of_column3,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,
        (
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END)
            - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 THEN tfr.FIR_REG_NUM END)
            - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                 AND tfr.CHARGESHEET_DT IS NOT NULL
                 AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60 THEN tfr.FIR_REG_NUM END)
        ) AS Cases_pending_60days
    FROM t_fir_registration fir
    JOIN m_state st ON st.STATE_CD = fir.STATE_CD AND st.lang_cd = 99
    JOIN t_crime_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT FROM t_final_report GROUP BY FIR_REG_NUM) tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    LEFT JOIN t_court_disposal tcd ON tcd.fir_reg_num = fir.fir_reg_num AND tcd.record_status <> 'D'
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE RECORD_STATUS <> 'D'
      )
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE RECORD_STATUS <> 'D'
      )
    GROUP BY st.STATE, fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE



    ----------------------------
    ----- 90 DAY BNS ----------
    ----------------------------
LEFT JOIN (
        SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT fir.FIR_REG_NUM) AS Total_Cases,

        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
            THEN fir.FIR_REG_NUM 
        END) AS Cases_90days,

        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
             AND tfr.CHARGESHEET_DT IS NOT NULL
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_90days,

        COUNT(DISTINCT CASE 
            WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
             AND tfr.CHARGESHEET_DT IS NOT NULL
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90 
            THEN tfr.FIR_REG_NUM 
        END) AS BNS_beyond_90days,

        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,

        COUNT(DISTINCT CASE 
            WHEN tfr.FIR_REG_NUM IS NULL 
            THEN fir.FIR_REG_NUM 
        END) AS Pending_Chargesheet

    FROM t_fir_registration fir
    JOIN m_state st ON st.STATE_CD = fir.STATE_CD AND st.LANG_CD = 99
    JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcas.RECORD_STATUS <> 'D'

    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT 
        FROM t_final_report 
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

    LEFT JOIN t_court_disposal tcd 
        ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcd.RECORD_STATUS <> 'D'

    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE RECORD_STATUS <> 'D'
      )
    GROUP BY fir.PS_CD
) bns90 ON bns90.PS_CODE = ps.PS_CODE
WHERE 
    (@DistrictFilter = 'ALL' 
        OR CASE 
                WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
                WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
                ELSE 'OTHER'
          END = @DistrictFilter)
)

-- FINAL DISTRICT LEVEL OUTPUT
SELECT 
    District,

    SUM(TotalFIRs) AS [Total FIRs],

     -- 60-DAY BNS: Completed Investigation Timeline (NO COALESCE)
    SUM(Cases_60days) AS [FIRs Completed Investigation Timeline],

    -- 60-DAY BNS: CS/FR Filed (NO COALESCE)
    SUM(CS_within_60) AS [CS/FR Filed - Within Timeline],
    SUM(CS_beyond_60) AS [CS/FR Filed - Beyond Timeline],
    SUM(Pending_60) AS [CS/FR - Pending],

    SUM(Cases_90days) AS [FIRs Within Investigation Timeline],
    SUM(CS_within_90) AS [CS/FR Filed - Within Timeline (90 days)],
    SUM(CS_beyond_90) AS [CS/FR Filed - Beyond Timeline (90 days)],
    SUM(Pending_90) AS [CS/FR Pending (90 days)],

    SUM(Total_CS) AS [Total CS/FR Filed],

    -- Disposal Rate
    CASE 
        WHEN SUM(TotalFIRs) = 0 THEN 0
        ELSE ROUND((SUM(Cases_60days) * 100.0) / SUM(TotalFIRs), 2) 
    END AS [Investigation Disposal Rate (%)],

    -- Compliance Rate
    CASE 
        WHEN SUM(Cases_60days) = 0 THEN 0
        ELSE ROUND((SUM(CS_within_60) * 100.0) / SUM(Cases_60days), 2)
    END AS [Investigation Compliance Rate (%)]

FROM BaseData
GROUP BY District
ORDER BY CASE WHEN District='KARAIKAL' THEN 1 ELSE 2 END;
            ";
                    break;
            }

            //-----------------------------------------------------
            // DATABASE EXECUTION
            //-----------------------------------------------------
            using (SqlConnection conn = new SqlConnection(_configuration.GetConnectionString("ReportsDB")))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@StartDate", startDate);
                    cmd.Parameters.AddWithValue("@EndDate", endDate);

                    cmd.Parameters.AddWithValue("@DistrictFilter", districtFilter ?? "ALL");

                    cmd.CommandTimeout = 55500;

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            data.Add(new Tracker
                            {
                                District = reader["District"].ToString(),
                                TotalFIR = Convert.ToInt32(reader["Total FIRs"]),
                                FIRCompletedTimeline = Convert.ToInt32(reader["FIRs Completed Investigation Timeline"]),
                                CSWithinTimeline = Convert.ToInt32(reader["CS/FR Filed - Within Timeline"]),
                                CSBeyondTimeline = Convert.ToInt32(reader["CS/FR Filed - Beyond Timeline"]),
                                CSPending = Convert.ToInt32(reader["CS/FR - Pending"]),
                                FIRWithinTimeline = Convert.ToInt32(reader["FIRs Within Investigation Timeline"]),
                                CSWithinTimeline2 = Convert.ToInt32(reader["CS/FR Filed - Within Timeline (90 days)"]),
                                CSBeyondTimeline2 = Convert.ToInt32(reader["CS/FR Filed - Beyond Timeline (90 days)"]),
                                CSPending2 = Convert.ToInt32(reader["CS/FR Pending (90 days)"]),
                                TotalCS = Convert.ToInt32(reader["Total CS/FR Filed"]),
                                DisposalRate = Convert.ToDecimal(reader["Investigation Disposal Rate (%)"]),
                                ComplianceRate = Convert.ToDecimal(reader["Investigation Compliance Rate (%)"])
                            });
                        }
                    }
                }
            }

            return View(data);
        }

        public IActionResult DistrictDetails(
    string district,
    string actType,
    DateTime? firFromDate,
    DateTime? firToDate)
        {
            /*  if (string.IsNullOrEmpty(district) || firFromDate == null || firToDate == null)
                  return RedirectToAction("Index");*/

            // If actType is null or empty, default it to "ALL"
            if (string.IsNullOrEmpty(actType))
            {
                actType = "ALL";
            }

            ViewBag.District = district;
            ViewBag.ActType = actType;
            ViewBag.FIRFromDate = firFromDate?.ToString("yyyy-MM-dd");
            ViewBag.FIRToDate = firToDate?.ToString("yyyy-MM-dd");

            List<Tracker> data = new List<Tracker>();

            DateTime startDate = firFromDate.Value.Date;
            DateTime endDate = firToDate.Value.Date.AddDays(1).AddSeconds(-1);

            // Choose SQL based on actType
            string sql = actType switch
            {
            "BNS" => @"
;WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,
        ps.PS_NAME,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60-day BNS
        COALESCE(bns.Cases_60days, 0) AS Cases_60days,
        COALESCE(bns.BNS_60days_out_of_column3, 0) AS CS_within_60,
        COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS CS_beyond_60,
        COALESCE(bns.Cases_pending_60days, 0) AS Pending_60,

        -- 90-day BNS
        COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
        COALESCE(bns90.BNS_90days, 0) AS CS_within_90,
        COALESCE(bns90.BNS_beyond_90days, 0) AS CS_beyond_90,
        COALESCE(bns90.Pending_Chargesheet, 0) AS Pending_90,

        -- Total Chargesheets
        COALESCE(totalCS.Total_CS, 0) AS Total_CS

    FROM Puducherry_PS_Name ps

    -----------------------------------------------------------
    -- TOTAL FIR
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT fir.PS_CD AS PS_CODE, COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tca 
            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND  tca.ACT_CD = '4375'               
        GROUP BY fir.PS_CD
    ) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE

    -----------------------------------------------------------
-- BNS 60-DAY DATA (CORRECTED)
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,

        COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,

        -- Completed 60 days
        COUNT(DISTINCT CASE 
                WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                THEN fir.FIR_REG_NUM 
            END) AS Cases_60days,

        -- Chargesheet within 60 days out of completed 60 days
        COUNT(DISTINCT CASE 
                WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                     AND tfr.CHARGESHEET_DT IS NOT NULL
                     AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 
                THEN tfr.FIR_REG_NUM 
            END) AS BNS_60days_out_of_column3,

        -- Chargesheet beyond 60 days out of completed 60 days
        COUNT(DISTINCT CASE 
                WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                     AND tfr.CHARGESHEET_DT IS NOT NULL
                     AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60 
                THEN tfr.FIR_REG_NUM 
            END) AS BNS_beyond_60days_out_of_column3,

        -- Pending after 60 days
        (
            COUNT(DISTINCT CASE 
                    WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 
                    THEN fir.FIR_REG_NUM END)
            - COUNT(DISTINCT CASE 
                    WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                         AND tfr.CHARGESHEET_DT IS NOT NULL
                         AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 
                    THEN tfr.FIR_REG_NUM END)
            - COUNT(DISTINCT CASE 
                    WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                         AND tfr.CHARGESHEET_DT IS NOT NULL
                         AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60 
                    THEN tfr.FIR_REG_NUM END)
        ) AS Cases_pending_60days,

        COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,

        COUNT(DISTINCT tcd.FIR_REG_NUM) AS BNS_Court_disposal_registered

    FROM t_fir_registration fir

    INNER JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tcas.RECORD_STATUS <> 'D'

    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

    LEFT JOIN t_court_disposal tcd
        ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tcd.RECORD_STATUS <> 'D'

    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate

      -- INCLUDE ONLY BNS-4375
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE act_cd = '4375'
              AND RECORD_STATUS <> 'D'
      )

      -- EXCLUDE HIGHER SECTIONS (EXACTLY SAME AS STATE QUERY)
      AND fir.FIR_REG_NUM NOT IN (
            SELECT DISTINCT FIR_REG_NUM 
            FROM t_crime_act_section 
            WHERE SECTION_CD IN (
                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
                '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)',
                '4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
                '4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152',
                '4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)',
                '4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)',
                '4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)',
                '4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                '4375-343','4375-80(2)','4375-89','4375-90(2)'
            )
            AND RECORD_STATUS <> 'D'
      )

    GROUP BY fir.PS_CD
) bns ON bns.PS_CODE = ps.PS_CODE



    -----------------------------------------------------------
    -- BNS 90-DAY DATA
    -----------------------------------------------------------
    LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,

        -- Total cases completed 90 days
        COUNT(DISTINCT CASE 
                WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90 
                THEN fir.FIR_REG_NUM 
            END) AS Cases_90days,

        -- Chargesheet within 90 days
        COUNT(DISTINCT CASE 
        WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
             AND tfr.CHARGESHEET_DT IS NOT NULL
             AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
        THEN fir.FIR_REG_NUM 
    END) AS BNS_90days,

        -- Chargesheet beyond 90 days
        COUNT(DISTINCT CASE 
                WHEN tfr.CHARGESHEET_DT IS NOT NULL
                     AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
                THEN tfr.FIR_REG_NUM 
            END) AS BNS_beyond_90days,

        -- Pending Chargesheet
        COUNT(DISTINCT CASE 
                WHEN tfr.CHARGESHEET_DT IS NULL
                THEN fir.FIR_REG_NUM 
            END) AS Pending_Chargesheet

    FROM t_fir_registration fir

    INNER JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
       AND tcas.RECORD_STATUS <> 'D'

    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate

      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section 
            WHERE SECTION_CD IN (
                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)',
                '4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)',
                '4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)',
                '4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152',
                '4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231',
                '4375-232(2)','4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)',
                '4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)',
                '4375-331(7)','4375-332(a)','4375-338','4375-339','4375-341(1)',
                '4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)'
            )
            AND RECORD_STATUS <> 'D'
      )

    GROUP BY fir.PS_CD
) bns90 ON bns90.PS_CODE = ps.PS_CODE


-----------------------------------------------------------
-- TOTAL CS (PS-WISE)
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS Total_CS
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE act_cd = '4375'
              AND RECORD_STATUS <> 'D'
      )
    GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- FILTER BY DISTRICT
    -----------------------------------------------------------
    WHERE 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END = @DistrictFilter
)

-------------------------------------------------------------
-- FINAL OUTPUT
-------------------------------------------------------------
SELECT 
District,
    PS_NAME,
    PS_CODE,
    TotalFIRs,
    Cases_60days,
    CS_within_60,
    CS_beyond_60,
    Pending_60,
    Cases_90days,
    CS_within_90,
    CS_beyond_90,
    Pending_90,
    Total_CS
FROM BaseData
WHERE District = @DistrictFilter
ORDER BY PS_NAME;
    ",
                "POCSO" => @";WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,
        ps.PS_NAME,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60-day BNS
        COALESCE(bns.Cases_60days, 0) AS Cases_60days,
        COALESCE(bns.BNS_60days_out_of_column3, 0) AS CS_within_60,
        COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS CS_beyond_60,
        COALESCE(bns.Cases_pending_60days, 0) AS Pending_60,

        -- 90-day BNS
        COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
        COALESCE(bns90.BNS_90days, 0) AS CS_within_90,
        COALESCE(bns90.BNS_beyond_90days, 0) AS CS_beyond_90,
        COALESCE(bns90.Pending_Chargesheet, 0) AS Pending_90,

        -- Total Chargesheets
        COALESCE(totalCS.Total_CS, 0) AS Total_CS

    FROM Puducherry_PS_Name ps

    -----------------------------------------------------------
    -- TOTAL FIR
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT fir.PS_CD AS PS_CODE, COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tca 
            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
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
        GROUP BY fir.PS_CD
    ) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE

    -----------------------------------------------------------
-- BNS 60-DAY DATA (CORRECTED)
-----------------------------------------------------------
LEFT JOIN (
        SELECT 
            fir.PS_CD AS PS_CODE,
            COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END) AS Cases_60days,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                AND tfr.CHARGESHEET_DT IS NOT NULL 
                                AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 
                            THEN tfr.FIR_REG_NUM END) AS BNS_60days_out_of_column3,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                AND tfr.CHARGESHEET_DT IS NOT NULL 
                                AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                            THEN tfr.FIR_REG_NUM END) AS BNS_beyond_60days_out_of_column3,
            (
                COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                      AND tfr.CHARGESHEET_DT IS NOT NULL 
                                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                THEN tfr.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                      AND tfr.CHARGESHEET_DT IS NOT NULL 
                                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                THEN tfr.FIR_REG_NUM END)
            ) AS Cases_pending_60days,
            COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,
            COUNT(DISTINCT tcd.FIR_REG_NUM) AS BNS_Court_disposal_registered
        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            WHERE RECORD_STATUS <> 'D'
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
        LEFT JOIN t_court_disposal tcd 
            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM AND tcd.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND fir.FIR_REG_NUM IN (
                SELECT DISTINCT FIR_REG_NUM
                FROM t_crime_act_section
                WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' OR SECTION_CD LIKE '4375-66%' 
                       OR SECTION_CD LIKE '4375-67%' OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%' 
                       OR SECTION_CD LIKE '4375-71%' OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
                  AND RECORD_STATUS <> 'D'
          )
        GROUP BY fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- BNS 90-DAY DATA
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT 
            fir.PS_CD AS PS_CODE,

            COUNT(DISTINCT fir.FIR_REG_NUM) AS Cases_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 THEN tfr.FIR_REG_NUM END) AS BNS_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90 THEN tfr.FIR_REG_NUM END) AS BNS_beyond_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NULL THEN fir.FIR_REG_NUM END) AS Pending_Chargesheet

        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND fir.FIR_REG_NUM IN (
                SELECT DISTINCT FIR_REG_NUM
                FROM t_crime_act_section T
                WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' 
                   OR SECTION_CD LIKE '4375-66%' OR SECTION_CD LIKE '4375-67%' 
                   OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%' 
                   OR SECTION_CD LIKE '4375-71%' 
                   OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
              AND RECORD_STATUS <> 'D'
      )

        GROUP BY fir.PS_CD
    ) bns90 ON bns90.PS_CODE = ps.PS_CODE

-----------------------------------------------------------
-- TOTAL CS (PS-WISE)
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS Total_CS
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' 
                   OR SECTION_CD LIKE '4375-66%' OR SECTION_CD LIKE '4375-67%' 
                   OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%' 
                   OR SECTION_CD LIKE '4375-71%' 
                   OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
              AND RECORD_STATUS <> 'D'
      )
    GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- FILTER BY DISTRICT
    -----------------------------------------------------------
    WHERE 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END = @DistrictFilter
)

-------------------------------------------------------------
-- FINAL OUTPUT
-------------------------------------------------------------
SELECT 
District,
    PS_NAME,
    PS_CODE,
    TotalFIRs,
    Cases_60days,
    CS_within_60,
    CS_beyond_60,
    Pending_60,
    Cases_90days,
    CS_within_90,
    CS_beyond_90,
    Pending_90,
    Total_CS
FROM BaseData
WHERE District = @DistrictFilter
ORDER BY PS_NAME;
",
                "BNSS" => @";WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,
        ps.PS_NAME,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60-day BNS
        COALESCE(bns.Cases_60days, 0) AS Cases_60days,
        COALESCE(bns.BNS_60days_out_of_column3, 0) AS CS_within_60,
        COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS CS_beyond_60,
        COALESCE(bns.Cases_pending_60days, 0) AS Pending_60,

        -- 90-day BNS
        COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
        COALESCE(bns90.BNS_90days, 0) AS CS_within_90,
        COALESCE(bns90.BNS_beyond_90days, 0) AS CS_beyond_90,
        COALESCE(bns90.Pending_Chargesheet, 0) AS Pending_90,

        -- Total Chargesheets
        COALESCE(totalCS.Total_CS, 0) AS Total_CS

    FROM Puducherry_PS_Name ps

    -----------------------------------------------------------
    -- TOTAL FIR
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT fir.PS_CD AS PS_CODE, COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
        FROM t_fir_registration fir
        INNER JOIN t_fir_act_section tca 
            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND ( tca.SECTION_CD LIKE '4377-194')
        GROUP BY fir.PS_CD
    ) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE

    -----------------------------------------------------------
-- BNS 60-DAY DATA (CORRECTED)
-----------------------------------------------------------
LEFT JOIN (
        SELECT 
            fir.PS_CD AS PS_CODE,
            COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END) AS Cases_60days,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                AND tfr.CHARGESHEET_DT IS NOT NULL 
                                AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 
                            THEN tfr.FIR_REG_NUM END) AS BNS_60days_out_of_column3,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                AND tfr.CHARGESHEET_DT IS NOT NULL 
                                AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                            THEN tfr.FIR_REG_NUM END) AS BNS_beyond_60days_out_of_column3,
            (
                COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                      AND tfr.CHARGESHEET_DT IS NOT NULL 
                                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                THEN tfr.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                      AND tfr.CHARGESHEET_DT IS NOT NULL 
                                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                THEN tfr.FIR_REG_NUM END)
            ) AS Cases_pending_60days,
            COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,
            COUNT(DISTINCT tcd.FIR_REG_NUM) AS BNS_Court_disposal_registered
        FROM t_fir_registration fir
        INNER JOIN t_fir_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            WHERE RECORD_STATUS <> 'D'
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
        LEFT JOIN t_court_disposal tcd 
            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM AND tcd.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND fir.FIR_REG_NUM IN (
                SELECT DISTINCT FIR_REG_NUM
                FROM t_crime_act_section
                WHERE ( tcas.SECTION_CD LIKE '4377-194')
                  AND RECORD_STATUS <> 'D'
          )
        GROUP BY fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- BNS 90-DAY DATA
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT 
            fir.PS_CD AS PS_CODE,

            COUNT(DISTINCT fir.FIR_REG_NUM) AS Cases_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 THEN tfr.FIR_REG_NUM END) AS BNS_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90 THEN tfr.FIR_REG_NUM END) AS BNS_beyond_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NULL THEN fir.FIR_REG_NUM END) AS Pending_Chargesheet

        FROM t_fir_registration fir
        INNER JOIN t_fir_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                AND fir.FIR_REG_NUM IN (
                SELECT DISTINCT FIR_REG_NUM
                FROM t_crime_act_section
                WHERE ( tcas.SECTION_CD LIKE '4377-194')
                  AND RECORD_STATUS <> 'D'
          
          )

        GROUP BY fir.PS_CD
    ) bns90 ON bns90.PS_CODE = ps.PS_CODE

-----------------------------------------------------------
-- TOTAL CS (PS-WISE)
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS Total_CS
    FROM t_fir_registration fir
    INNER JOIN t_fir_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE ( tcas.SECTION_CD LIKE '4377-194')
              AND RECORD_STATUS <> 'D'
      )
    GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- FILTER BY DISTRICT
    -----------------------------------------------------------
    WHERE 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END = @DistrictFilter
)

-------------------------------------------------------------
-- FINAL OUTPUT
-------------------------------------------------------------
SELECT 
District,
    PS_NAME,
    PS_CODE,
    TotalFIRs,
    Cases_60days,
    CS_within_60,
    CS_beyond_60,
    Pending_60,
    Cases_90days,
    CS_within_90,
    CS_beyond_90,
    Pending_90,
    Total_CS
FROM BaseData
WHERE District = @DistrictFilter
ORDER BY PS_NAME;

",
            "ALL" => @";WITH BaseData AS
(
    SELECT 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END AS District,

        ps.PS_CODE,
        ps.PS_NAME,

        -- Total FIRs
        COALESCE(totalFIR.IIF1, 0) AS TotalFIRs,

        -- 60-day BNS
        COALESCE(bns.Cases_60days, 0) AS Cases_60days,
        COALESCE(bns.BNS_60days_out_of_column3, 0) AS CS_within_60,
        COALESCE(bns.BNS_beyond_60days_out_of_column3, 0) AS CS_beyond_60,
        COALESCE(bns.Cases_pending_60days, 0) AS Pending_60,

        -- 90-day BNS
        COALESCE(bns90.Cases_90days, 0) AS Cases_90days,
        COALESCE(bns90.BNS_90days, 0) AS CS_within_90,
        COALESCE(bns90.BNS_beyond_90days, 0) AS CS_beyond_90,
        COALESCE(bns90.Pending_Chargesheet, 0) AS Pending_90,

        -- Total Chargesheets
        COALESCE(totalCS.Total_CS, 0) AS Total_CS

    FROM Puducherry_PS_Name ps

    -----------------------------------------------------------
    -- TOTAL FIR
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT fir.PS_CD AS PS_CODE, COUNT(DISTINCT fir.FIR_REG_NUM) AS IIF1
        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tca 
            ON tca.FIR_REG_NUM = fir.FIR_REG_NUM AND tca.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
        GROUP BY fir.PS_CD
    ) totalFIR ON totalFIR.PS_CODE = ps.PS_CODE

    -----------------------------------------------------------
-- BNS 60-DAY DATA (CORRECTED)
-----------------------------------------------------------
LEFT JOIN (
        SELECT 
            fir.PS_CD AS PS_CODE,
            COUNT(DISTINCT fir.FIR_REG_NUM) AS BNS_cases_registered,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END) AS Cases_60days,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                AND tfr.CHARGESHEET_DT IS NOT NULL 
                                AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60 
                            THEN tfr.FIR_REG_NUM END) AS BNS_60days_out_of_column3,
            COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                AND tfr.CHARGESHEET_DT IS NOT NULL 
                                AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                            THEN tfr.FIR_REG_NUM END) AS BNS_beyond_60days_out_of_column3,
            (
                COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60 THEN fir.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                      AND tfr.CHARGESHEET_DT IS NOT NULL 
                                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                                THEN tfr.FIR_REG_NUM END)
                - COUNT(DISTINCT CASE WHEN DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                      AND tfr.CHARGESHEET_DT IS NOT NULL 
                                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                                THEN tfr.FIR_REG_NUM END)
            ) AS Cases_pending_60days,
            COUNT(DISTINCT tfr.FIR_REG_NUM) AS BNS_chargesheet_registered,
            COUNT(DISTINCT tcd.FIR_REG_NUM) AS BNS_Court_disposal_registered
        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tcas 
            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            WHERE RECORD_STATUS <> 'D'
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
        LEFT JOIN t_court_disposal tcd 
            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM AND tcd.RECORD_STATUS <> 'D'
        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND fir.FIR_REG_NUM IN (
                SELECT DISTINCT FIR_REG_NUM
                FROM t_crime_act_section
                WHERE RECORD_STATUS <> 'D')
          
        GROUP BY fir.PS_CD
    ) bns ON bns.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- BNS 90-DAY DATA
    -----------------------------------------------------------
    LEFT JOIN (
        SELECT 
            fir.PS_CD AS PS_CODE,

            COUNT(DISTINCT fir.FIR_REG_NUM) AS Cases_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90 THEN tfr.FIR_REG_NUM END) AS BNS_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90 THEN tfr.FIR_REG_NUM END) AS BNS_beyond_90days,

            COUNT(DISTINCT CASE WHEN tfr.CHARGESHEET_DT IS NULL THEN fir.FIR_REG_NUM END) AS Pending_Chargesheet

        FROM t_fir_registration fir
        INNER JOIN t_crime_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
        LEFT JOIN (
            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
            FROM t_final_report
            GROUP BY FIR_REG_NUM
        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
          AND fir.FIR_REG_NUM IN (
                SELECT DISTINCT FIR_REG_NUM
                FROM t_crime_act_section T
                WHERE RECORD_STATUS <> 'D'
      )

        GROUP BY fir.PS_CD
    ) bns90 ON bns90.PS_CODE = ps.PS_CODE

-----------------------------------------------------------
-- TOTAL CS (PS-WISE)
-----------------------------------------------------------
LEFT JOIN (
    SELECT 
        fir.PS_CD AS PS_CODE,
        COUNT(DISTINCT tfr.FIR_REG_NUM) AS Total_CS
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tcas 
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
       AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.FIR_REG_NUM IN (
            SELECT DISTINCT FIR_REG_NUM
            FROM t_crime_act_section
            WHERE RECORD_STATUS <> 'D'
      )
    GROUP BY fir.PS_CD
) totalCS ON totalCS.PS_CODE = ps.PS_CODE


    -----------------------------------------------------------
    -- FILTER BY DISTRICT
    -----------------------------------------------------------
    WHERE 
        CASE 
            WHEN ps.PS_CODE LIKE '26001%' THEN 'KARAIKAL'
            WHEN ps.PS_CODE LIKE '26002%' THEN 'PUDUCHERRY'
            ELSE 'OTHER'
        END = @DistrictFilter
)

-------------------------------------------------------------
-- FINAL OUTPUT
-------------------------------------------------------------
SELECT 
District,
    PS_NAME,
    PS_CODE,
    TotalFIRs,
    Cases_60days,
    CS_within_60,
    CS_beyond_60,
    Pending_60,
    Cases_90days,
    CS_within_90,
    CS_beyond_90,
    Pending_90,
    Total_CS
FROM BaseData
WHERE District = @DistrictFilter
ORDER BY PS_NAME;",
                "OTHER" => @"-- Another query for other types",
                _ => throw new ArgumentException("Unknown actType")
            };
            using (SqlConnection con =
            new SqlConnection(_configuration.GetConnectionString("ReportsDB")))

            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 180;

                cmd.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = startDate;
                cmd.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = endDate;
                cmd.Parameters.Add("@DistrictFilter", SqlDbType.VarChar, 50).Value = district;

                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        data.Add(new Tracker
                        {
                            District = reader["District"].ToString(),
                            PSName = reader["PS_NAME"].ToString(),
                            PSCode = reader["PS_CODE"].ToString(),

                            TotalFIR = Convert.ToInt32(reader["TotalFIRs"]),

                            FIRCompletedTimeline = Convert.ToInt32(reader["Cases_60days"]),
                            CSWithinTimeline = Convert.ToInt32(reader["CS_within_60"]),
                            CSBeyondTimeline = Convert.ToInt32(reader["CS_beyond_60"]),
                            CSPending = Convert.ToInt32(reader["Pending_60"]),

                            FIRWithinTimeline = Convert.ToInt32(reader["Cases_90days"]),
                            CSWithinTimeline2 = Convert.ToInt32(reader["CS_within_90"]),
                            CSBeyondTimeline2 = Convert.ToInt32(reader["CS_beyond_90"]),
                            CSPending2 = Convert.ToInt32(reader["Pending_90"]),

                            TotalCS = Convert.ToInt32(reader["Total_CS"])
                        });
                    }
                }
            }

            return View(data);
        }
        public IActionResult BriefDetails( int psCode, string column, DateTime? startDate, DateTime? endDate, string actType)
        {
            if (psCode <= 0 || !startDate.HasValue || !endDate.HasValue)
                return RedirectToAction("Index");

            DateTime fromDate = startDate.Value.Date;
            DateTime toDate = endDate.Value.Date.AddDays(1).AddSeconds(-1);

            // ===== ViewBag for PDF only =====
            ViewBag.StartDate = fromDate.ToString("dd-MM-yyyy");
            ViewBag.EndDate = endDate.Value.ToString("dd-MM-yyyy");
            ViewBag.ActType = actType;
            ViewBag.Column = column;
            ViewBag.PSCode = psCode;

            string sql = "";

            // ===========================================================
            // ******* ACT-TYPE BASED SWITCH STARTS HERE ******************
            // ===========================================================
            switch (actType)
            {
                case "ALL":
                    sql = GetAllActsQuery(column);
                    break;

                case "BNS":
                    sql = GetBnsQuery(column);
                    break;

                case "POCSO":
                    sql = GetPocsoQuery(column);
                    break;

                case "BNSS":
                    sql = GetBnssQuery(column);
                    break;

                default:
                    return RedirectToAction("Index");
            }

            // ===========================================================
            // ************* SQL EXECUTION *******************************
            // ===========================================================
            var result = new List<Dictionary<string, object>>();

            using (SqlConnection con =
                new SqlConnection(_configuration.GetConnectionString("ReportsDB")))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.CommandTimeout = 180;

                cmd.Parameters.Add("@StartDate", SqlDbType.DateTime).Value = fromDate;
                cmd.Parameters.Add("@EndDate", SqlDbType.DateTime).Value = toDate;
                cmd.Parameters.Add("@PSCode", SqlDbType.Int).Value = psCode;

                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var row = new Dictionary<string, object>();

                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            row[reader.GetName(i)] = reader.GetValue(i);
                        }

                        result.Add(row);
                    }
                }
            }

            return View(result);
        }
        private string GetAllActsQuery(string column)
        {
            switch (column)
            {
                case "TotalFIR":
                    return @"SELECT 
    CONCAT(
        fir.fir_srno,
        '/',
        RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
    ) AS fir_srno,
    fir.GD_NUM,
    fir.ASSIGNED_IO_CD,
    fir.RECORD_STATUS,
    CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
    CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
FROM t_fir_registration fir
WHERE fir.PS_CD = @PSCode
  AND fir.REG_DT BETWEEN @StartDate AND @EndDate
ORDER BY fir_srno ASC;
";

                case "FIRCompletedTimeline": return @"
                    SELECT DISTINCT
    CONCAT(
        fir.fir_srno,
        '/',
        RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
    ) AS fir_srno,
    fir.GD_NUM,
    fir.ASSIGNED_IO_CD,
    fir.RECORD_STATUS,
    CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
    CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
FROM t_fir_registration fir
JOIN m_state st 
     ON st.STATE_CD = fir.STATE_CD 
    AND st.lang_cd = 99
JOIN t_crime_act_section tcas 
     ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
    AND tcas.RECORD_STATUS <> 'D'
LEFT JOIN (
    SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
    FROM t_final_report
    GROUP BY FIR_REG_NUM
) tfr 
    ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
LEFT JOIN t_court_disposal tcd 
    ON tcd.fir_reg_num = fir.fir_reg_num
   AND tcd.record_status <> 'D'
WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate 
  AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
  AND fir.PS_CD = @PSCode
  AND fir.FIR_REG_NUM IN (
        SELECT DISTINCT FIR_REG_NUM 
        FROM t_crime_act_section 
        WHERE RECORD_STATUS <> 'D'
  )
ORDER BY fir_srno ASC;";


                 case "CSWithinTimeline": return @"SELECT *
FROM (
    SELECT DISTINCT 
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
    FROM t_fir_registration fir
    INNER JOIN t_crime_act_section tcas
        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
        AND tcas.RECORD_STATUS <> 'D'
    LEFT JOIN (
        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
        FROM t_final_report
        WHERE RECORD_STATUS <> 'D'
        GROUP BY FIR_REG_NUM
    ) tfr 
        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
      AND fir.PS_CD = @PSCode
      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
      AND tfr.CHARGESHEET_DT IS NOT NULL
      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
) AS sub
ORDER BY FIR_SRNO ASC;";

                case "CSBeyondTimeline": return @"
                    SELECT DISTINCT 
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    INNER JOIN t_crime_act_section tcas
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        -- Earliest chargesheet date for each FIR
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr 
                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND fir.PS_CD = @PSCode
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                    ORDER BY fir_srno ASC;
                ";
                 case "CSPending": return @"
                    SELECT DISTINCT
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    INNER JOIN t_crime_act_section tcas
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        -- Earliest chargesheet date for each FIR
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr 
                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60  -- FIR older than 60 days
                      AND tfr.FIR_REG_NUM IS NULL  -- No chargesheet submitted

                    ORDER BY fir_srno ASC ;
                ";

                 case "FIRWithinTimeline": return @"
                    SELECT DISTINCT
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    JOIN m_state st 
                         ON st.STATE_CD = fir.STATE_CD AND st.lang_cd = 99
                    JOIN t_crime_act_section tcas
                         ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                    ORDER BY fir_srno ASC; ";

                case "CSWithinTimeline2": return @"
                    SELECT DISTINCT
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    JOIN m_state st 
                         ON st.STATE_CD = fir.STATE_CD AND st.lang_cd = 99
                    JOIN t_crime_act_section tcas
                         ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
                    ORDER BY fir_srno ASC; ";

                 case "CSBeyondTimeline2": return @"
                        SELECT DISTINCT 
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    INNER JOIN t_crime_act_section tcas
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        -- Earliest chargesheet date for each FIR
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr 
                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
ORDER BY fir_srno ASC;
                ";

                 case "CSPending2": return @"
                    SELECT DISTINCT 
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    JOIN m_state st 
                         ON st.STATE_CD = fir.STATE_CD AND st.lang_cd = 99
                    JOIN t_crime_act_section tcas
                         ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND tfr.CHARGESHEET_DT IS NULL
                    ORDER BY fir_srno ASC; ";

                  case "TotalCS": return @"
                       SELECT DISTINCT 
        CONCAT(fir.fir_srno, '/', RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)) AS fir_srno,
        fir.GD_NUM,
        fir.ASSIGNED_IO_CD,
        fir.RECORD_STATUS,
        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                        FROM t_fir_registration fir
                        JOIN m_state st 
                             ON st.STATE_CD = fir.STATE_CD
                            AND st.lang_cd = 99
                        JOIN t_crime_act_section tcas
                             ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND tcas.RECORD_STATUS <> 'D'
                        JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            WHERE RECORD_STATUS <> 'D'
                            GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                        WHERE fir.PS_CD = @PSCode
                          AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                        ORDER BY fir_srno ASC;";

                default:
                    return null;
            }
        }
        private string GetBnsQuery(string column)
        {
            switch (column)
            {
                case "TotalFIR":
                    return @"SELECT DISTINCT
                               CONCAT(
                                    fir.fir_srno,
                                    '/',
                                    RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                                ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
    
                            FROM t_fir_registration fir
                            JOIN t_crime_act_section cs 
                                ON fir.FIR_REG_NUM = cs.FIR_REG_NUM
                            WHERE fir.PS_CD = @PSCode
                              AND cs.act_cd = '4375'
                              AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                            ORDER BY fir_srno ASC;";

                case "FIRCompletedTimeline": return @"
                    SELECT distinct
                    CONCAT(
                        fir.fir_srno,
                        '/',
                        RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                    ) AS fir_srno,
                    fir.GD_NUM, 
                    fir.ASSIGNED_IO_CD, 
                    fir.RECORD_STATUS, 
                    CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                    CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
    
                FROM t_fir_registration fir
                JOIN t_crime_act_section tcas 
                       ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                      AND tcas.RECORD_STATUS <> 'D'
                WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                  AND fir.PS_CD = @PSCode 
                  AND tcas.act_cd = '4375'                   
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
                            '4375-331(8)','4375-331(7)','4375-332(a)','4375-338',
                            '4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                            '4375-343','4375-80(2)','4375-89','4375-90(2)'
                        )
                        AND RECORD_STATUS <> 'D'
                    )
                  AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                ORDER BY fir_srno ASC;";


                case "CSWithinTimeline": return @"
                    SELECT DISTINCT CONCAT(
       fir.fir_srno,
       '/',
       RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
   ) AS fir_srno, fir.GD_NUM, 
                    fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT FROM t_fir_registration fir
                     LEFT JOIN (
                                        -- Earliest chargesheet date for each FIR
                                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                        FROM t_final_report
                                        WHERE RECORD_STATUS <> 'D'
                                        GROUP BY FIR_REG_NUM
                                    ) tfr 
                                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                JOIN t_crime_act_section tcas 
                       ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                      AND tcas.RECORD_STATUS <> 'D'
                WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                  AND fir.PS_CD = @PSCode AND tcas.act_cd = '4375'                   
                  AND fir.FIR_REG_NUM NOT IN ( SELECT DISTINCT FIR_REG_NUM  FROM t_crime_act_section  WHERE SECTION_CD IN (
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
                            '4375-331(8)','4375-331(7)','4375-332(a)','4375-338',
                            '4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                            '4375-343','4375-80(2)','4375-89','4375-90(2)'
                        ) AND RECORD_STATUS <> 'D' )
                  AND DATEDIFF(DAY,fir.REG_DT,GETDATE()) >=60 AND DATEDIFF(DAY,fir.REG_DT,tfr.CHARGESHEET_DT) <= 60 
                ORDER BY fir_srno ASC; ";

                case "CSBeyondTimeline": return @"
                    SELECT DISTINCT CONCAT(
                       fir.fir_srno,
                       '/',
                       RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                   ) AS fir_srno, 
                    fir.GD_NUM, 
                    fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                     LEFT JOIN (
                                        -- Earliest chargesheet date for each FIR
                                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                        FROM t_final_report
                                        WHERE RECORD_STATUS <> 'D'
                                        GROUP BY FIR_REG_NUM
                                    ) tfr 
                                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                JOIN t_crime_act_section tcas 
                       ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                      AND tcas.RECORD_STATUS <> 'D'
                WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                  AND fir.PS_CD = @PSCode AND tcas.act_cd = '4375'                   
                  AND fir.FIR_REG_NUM NOT IN ( SELECT DISTINCT FIR_REG_NUM  FROM t_crime_act_section  WHERE SECTION_CD IN (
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
                            '4375-331(8)','4375-331(7)','4375-332(a)','4375-338',
                            '4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                            '4375-343','4375-80(2)','4375-89','4375-90(2)'
                        ) AND RECORD_STATUS <> 'D' )
                  AND DATEDIFF(DAY,fir.REG_DT,GETDATE()) >=60 AND DATEDIFF(DAY,fir.REG_DT,tfr.CHARGESHEET_DT) > 60 
                ORDER BY fir_srno ASC; ";
                case "CSPending": return @"
                    SELECT 
                        DISTINCT CONCAT(
       fir.fir_srno,
       '/',
       RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
   ) AS fir_srno, fir.GD_NUM, 
                        fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration AS fir
                    JOIN t_crime_act_section AS tcas 
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
                       AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr 
                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND fir.FIR_REG_NUM NOT IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE SECTION_CD IN (('4375-103(1)'),('4375-103(2)'),('4375-104'),('4375-105'),('4375-107'),
                    ('4375-109(1)'),('4375-109(2)'),('4375-111(2)(a)'),('4375-111(2)(b)'),
                    ('4375-111(3)'),('4375-111(4)'),('4375-111(5)'),('4375-111(6)'),('4375-111(7)'),
                    ('4375-113(2)(a)'),('4375-113(2)(b)'),('4375-113(3)'),('4375-113(4)'),
                    ('4375-113(5)'),('4375-113(6)'),('4375-113(7)'),('4375-117(3)'),('4375-118(2)'),
                    ('4375-119(2)'),('4375-124(1)'),('4375-139(1)'),('4375-139(2)'),('4375-140(1)'),
                    ('4375-140(2)'),('4375-143(3)'),('4375-143(4)'),('4375-143(5)'),('4375-143(6)'),
                    ('4375-143(7)'),('4375-145'),('4375-147'),('4375-148'),('4375-149'),('4375-152'),
                    ('4375-153'),('4375-156'),('4375-158'),('4375-159'),('4375-160'),('4375-178'),
                    ('4375-179'),('4375-181'),('4375-230(1)'),('4375-230(2)'),('4375-231'),
                    ('4375-232(2)'),('4375-260(a)'),('4375-263(e)'),('4375-309(4)'),('4375-309(6)'),
                    ('4375-310(6)'),('4375-310(2)'),('4375-310(3)'),('4375-317(3)'),('4375-317(4)'),
                    ('4375-326(g)'),('4375-327(2)'),('4375-331(4)'),('4375-331(6)'),('4375-331(8)'),
                    ('4375-331(7)'),('4375-332(a)'),('4375-338'),('4375-339'),('4375-341(1)'),
                    ('4375-341(4)'),('4375-342(1)'),('4375-343'),('4375-80(2)'),('4375-89'),
                    ('4375-90(2)'))
                              AND RECORD_STATUS <> 'D'
                      )
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE act_cd = '4375'
                              AND RECORD_STATUS <> 'D'
                      )
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                      AND tfr.FIR_REG_NUM IS NULL;
                ";

                case "FIRWithinTimeline": return @"
                    SELECT DISTINCT
                        CONCAT(
       fir.fir_srno,
       '/',
       RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
   ) AS fir_srno, fir.GD_NUM, 
                        fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                            FROM t_fir_registration fir
                            JOIN m_state st 
                                ON st.STATE_CD = fir.STATE_CD 
                               AND st.lang_cd = 99
                            JOIN Puducherry_PS_Name ps 
                                ON ps.Ps_Code = fir.PS_CD
                            JOIN t_crime_act_section tcas 
                                ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM 
                               AND tcas.RECORD_STATUS <> 'D'
                            WHERE fir.PS_CD = @PSCode
                              AND fir.REG_DT BETWEEN @StartDate 
                                                  AND @EndDate
                              AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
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
                                        '4375-331(8)','4375-331(7)','4375-332(a)','4375-338',
                                        '4375-339','4375-341(1)','4375-341(4)','4375-342(1)',
                                        '4375-343','4375-80(2)','4375-89','4375-90(2)'
                                    )
                                    AND RECORD_STATUS <> 'D'
                                    AND FIR_REG_NUM IS NOT NULL
                              )
                            ORDER BY FIR_SRNO; ";

                case "CSWithinTimeline2": return @"
                    SELECT DISTINCT
                        CONCAT(
       fir.fir_srno,
       '/',
       RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
   ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    JOIN t_crime_act_section tcas
                        ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM
                       AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY fir_reg_num
                    ) tfr
                        ON tfr.fir_reg_num = fir.fir_reg_num
                    WHERE fir.PS_CD = @PSCode   -- remove this line if PS filter not required
                      AND fir.REG_DT BETWEEN @startDate
                                          AND @endDate
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE SECTION_CD IN (
                                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)',
                                '4375-111(7)','4375-113(2)(a)','4375-113(2)(b)',
                                '4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)',
                                '4375-113(7)','4375-117(3)','4375-118(2)','4375-119(2)',
                                '4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)',
                                '4375-143(6)','4375-143(7)','4375-145','4375-147',
                                '4375-148','4375-149','4375-152','4375-153','4375-156',
                                '4375-158','4375-159','4375-160','4375-178','4375-179',
                                '4375-181','4375-230(1)','4375-230(2)','4375-231',
                                '4375-232(2)','4375-260(a)','4375-263(e)','4375-309(4)',
                                '4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)',
                                '4375-317(3)','4375-317(4)','4375-326(g)','4375-327(2)',
                                '4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                                '4375-332(a)','4375-338','4375-339','4375-341(1)',
                                '4375-341(4)','4375-342(1)','4375-343','4375-80(2)',
                                '4375-89','4375-90(2)'
                            )
                            AND RECORD_STATUS <> 'D'
                            AND FIR_REG_NUM IS NOT NULL
                      )
                    ORDER BY FIR_SRNO;;
                    ";

                case "CSBeyondTimeline2": return @"
                   SELECT DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir
                    JOIN t_crime_act_section tcas
                        ON fir.FIR_REG_NUM = tcas.FIR_REG_NUM
                       AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY fir_reg_num
                    ) tfr
                        ON tfr.fir_reg_num = fir.fir_reg_num
                    WHERE (@PSCode IS NULL OR fir.PS_CD = @PSCode)  -- optional PS filter
                      AND fir.REG_DT BETWEEN @startDate AND @endDate
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 90
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90  -- chargesheet beyond 90 days
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE SECTION_CD IN (
                                '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107',
                                '4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)',
                                '4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)',
                                '4375-111(7)','4375-113(2)(a)','4375-113(2)(b)',
                                '4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)',
                                '4375-113(7)','4375-117(3)','4375-118(2)','4375-119(2)',
                                '4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)',
                                '4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)',
                                '4375-143(6)','4375-143(7)','4375-145','4375-147',
                                '4375-148','4375-149','4375-152','4375-153','4375-156',
                                '4375-158','4375-159','4375-160','4375-178','4375-179',
                                '4375-181','4375-230(1)','4375-230(2)','4375-231',
                                '4375-232(2)','4375-260(a)','4375-263(e)','4375-309(4)',
                                '4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)',
                                '4375-317(3)','4375-317(4)','4375-326(g)','4375-327(2)',
                                '4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                                '4375-332(a)','4375-338','4375-339','4375-341(1)',
                                '4375-341(4)','4375-342(1)','4375-343','4375-80(2)',
                                '4375-89','4375-90(2)'
                            )
                            AND RECORD_STATUS <> 'D'
                            AND FIR_REG_NUM IS NOT NULL
                      )
                    ORDER BY FIR_SRNO; ";

                case "CSPending2": return @"
                    SELECT 
                    CONCAT(
       fir.fir_srno,
       '/',
       RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
   ) AS fir_srno,
                    fir.GD_NUM,
                    fir.ASSIGNED_IO_CD,
                    fir.RECORD_STATUS,
                    CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                FROM t_fir_registration fir
                JOIN Puducherry_PS_Name ps 
                    ON ps.PS_Code = fir.PS_CD
                LEFT JOIN (
                    SELECT fir_reg_num, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT 
                    FROM t_final_report 
                    GROUP BY fir_reg_num
                ) AS tfr 
                    ON tfr.fir_reg_num = fir.fir_reg_num
                WHERE fir.PS_CD = @PSCode
                  AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                  AND tfr.CHARGESHEET_DT IS NULL  -- only pending chargesheets
                  AND fir.FIR_REG_NUM IN (
                       SELECT DISTINCT FIR_REG_NUM 
                       FROM t_crime_act_section
                       WHERE SECTION_CD IN (
                           '4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)',
                           '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)',
                           '4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)',
                           '4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)',
                           '4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)',
                           '4375-145','4375-147','4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178',
                           '4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)',
                           '4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)',
                           '4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)',
                           '4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343',
                           '4375-80(2)','4375-89','4375-90(2)'
                       )
                       AND RECORD_STATUS <> 'D'
                       AND FIR_REG_NUM IS NOT NULL
                  )
                ORDER BY FIR_srno;

                ";

                case "TotalCS": return @"
                        SELECT 
                DISTINCT CONCAT(
                   fir.fir_srno,
                   '/',
                   RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
               ) AS fir_srno, fir.GD_NUM, fir.ASSIGNED_IO_CD, fir.RECORD_STATUS, CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                FROM t_fir_registration fir
                INNER JOIN t_crime_act_section tcas 
                    ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM 
                   AND tcas.RECORD_STATUS <> 'D' and tcas.act_cd = '4375'
                INNER JOIN Puducherry_PS_Name ps
                    ON ps.PS_Code = fir.PS_CD 
                LEFT JOIN (
                    SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                    FROM t_final_report
                    WHERE RECORD_STATUS <> 'D' 
                    GROUP BY FIR_REG_NUM
                ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                  AND tfr.CHARGESHEET_DT IS NOT NULL   and @PSCode=fir.PS_CD
                 ORDER BY fir_srno ASC; ";

                default:
                    return null;
            }
        }
        private string GetPocsoQuery(string column)
        {
            switch (column)
            {
                case "TotalFIR":
                    return @"SELECT DISTINCT
                                CONCAT(
                                   fir.fir_srno,
                                   '/',
                                   RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                               ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                            FROM t_fir_registration fir
                            INNER JOIN Puducherry_PS_Name ps
                                ON ps.PS_Code = fir.PS_CD
                            INNER JOIN t_crime_act_section cs
                                ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                                AND cs.RECORD_STATUS <> 'D'
                            LEFT JOIN (
                                SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                FROM t_final_report
                                WHERE RECORD_STATUS <> 'D'
                                GROUP BY FIR_REG_NUM
                            ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                            WHERE fir.PS_CD = @PSCode
                              AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                              AND fir.FIR_REG_NUM IN (
                                    SELECT DISTINCT FIR_REG_NUM
                                    FROM t_crime_act_section
                                    WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' OR SECTION_CD LIKE '4375-66%'
                                           OR SECTION_CD LIKE '4375-67%' OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%'
                                           OR SECTION_CD LIKE '4375-71%'
                                           OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
                                      AND RECORD_STATUS <> 'D'
                                      AND FIR_REG_NUM IS NOT NULL
                              )
                            ORDER BY fir_srno;";

                case "FIRCompletedTimeline": return @"
                    SELECT DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section cs
                        ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND cs.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' OR SECTION_CD LIKE '4375-66%'
                                           OR SECTION_CD LIKE '4375-67%' OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%'
                                           OR SECTION_CD LIKE '4375-71%'
                                           OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
                                      AND RECORD_STATUS <> 'D'
                                      AND FIR_REG_NUM IS NOT NULL
                              )
                    ORDER BY fir_srno;";


                case "CSWithinTimeline": return @"SELECT DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section cs
                        ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND cs.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 60
                      AND cs.SECTION_CD IN (
                            '4375-64%', '4375-65%', '4375-66%', '4375-67%', '4375-68%',
                            '4375-70%', '4375-71%',
                            '3039-4', '3039-6', '3039-8', '3039-10'
                      )
                    ORDER BY fir_srno; ";

                case "CSBeyondTimeline": return @"
                    SELECT DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section cs
                        ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND cs.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 60
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' OR SECTION_CD LIKE '4375-66%'
                                   OR SECTION_CD LIKE '4375-67%' OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%'
                                   OR SECTION_CD LIKE '4375-71%' 
                                   OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
                              AND RECORD_STATUS <> 'D'
                              AND FIR_REG_NUM IS NOT NULL
                      )
                    ORDER BY fir_srno; ";

                case "CSPending":
                    return @"SELECT DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section cs
                        ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND cs.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND tfr.CHARGESHEET_DT IS NULL     -- 🔴 Pending chargesheet
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE (SECTION_CD LIKE '4375-64%' OR SECTION_CD LIKE '4375-65%' OR SECTION_CD LIKE '4375-66%'
                                   OR SECTION_CD LIKE '4375-67%' OR SECTION_CD LIKE '4375-68%' OR SECTION_CD LIKE '4375-70%'
                                   OR SECTION_CD LIKE '4375-71%'
                                   OR SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10'))
                              AND RECORD_STATUS <> 'D'
                              AND FIR_REG_NUM IS NOT NULL
                      )
                    ORDER BY fir_srno;
                    ";

                case "FIRWithinTimeline": return @"
                    SELECT DISTINCT
                                CONCAT(
                                   fir.fir_srno,
                                   '/',
                                   RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                               ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                FROM t_fir_registration fir
                INNER JOIN Puducherry_PS_Name ps
                    ON ps.PS_Code = fir.PS_CD
                INNER JOIN t_crime_act_section cs
                    ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                    AND cs.RECORD_STATUS <> 'D'
                    AND (
                           cs.SECTION_CD LIKE '4375-64%'
                        OR cs.SECTION_CD LIKE '4375-65%'
                        OR cs.SECTION_CD LIKE '4375-66%'
                        OR cs.SECTION_CD LIKE '4375-67%'
                        OR cs.SECTION_CD LIKE '4375-68%'
                        OR cs.SECTION_CD LIKE '4375-70%'
                        OR cs.SECTION_CD LIKE '4375-71%'
                        OR cs.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                    )
                LEFT JOIN (
                    SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                    FROM t_final_report
                    WHERE RECORD_STATUS <> 'D'
                    GROUP BY FIR_REG_NUM
                ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                WHERE fir.PS_CD = @PSCode
                  AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                  AND DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60   -- 🔑 SAME CONDITION AS COUNT QUERY
                ORDER BY fir_srno; ";

                case "CSWithinTimeline2": return @"
                    SELECT DISTINCT
                                CONCAT(
                                   fir.fir_srno,
                                   '/',
                                   RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                               ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section cs
                        ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND cs.RECORD_STATUS <> 'D'
                        AND (
                               cs.SECTION_CD LIKE '4375-64%'
                            OR cs.SECTION_CD LIKE '4375-65%'
                            OR cs.SECTION_CD LIKE '4375-66%'
                            OR cs.SECTION_CD LIKE '4375-67%'
                            OR cs.SECTION_CD LIKE '4375-68%'
                            OR cs.SECTION_CD LIKE '4375-70%'
                            OR cs.SECTION_CD LIKE '4375-71%'
                            OR cs.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                        )
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
                    ORDER BY fir_srno; ";

                case "CSBeyondTimeline2": return @"
                   SELECT DISTINCT
                                CONCAT(
                                   fir.fir_srno,
                                   '/',
                                   RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                               ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN t_crime_act_section tcas
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                    LEFT JOIN (
                        -- Earliest chargesheet date for each FIR
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr 
                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND tfr.CHARGESHEET_DT IS NOT NULL
                      AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
                        ORDER BY fir_srno;
                ";

                case "CSPending2": return @"
                    SELECT DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section cs
                        ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND cs.RECORD_STATUS <> 'D'
                        AND (
                               cs.SECTION_CD LIKE '4375-64%'
                            OR cs.SECTION_CD LIKE '4375-65%'
                            OR cs.SECTION_CD LIKE '4375-66%'
                            OR cs.SECTION_CD LIKE '4375-67%'
                            OR cs.SECTION_CD LIKE '4375-68%'
                            OR cs.SECTION_CD LIKE '4375-70%'
                            OR cs.SECTION_CD LIKE '4375-71%'
                            OR cs.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                        )
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                    WHERE fir.PS_CD = @PSCode
                      AND fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND tfr.CHARGESHEET_DT IS NULL              -- 🔴 Pending
                    ORDER BY fir_srno;";

                case "TotalCS": return @"
                        SELECT distinct
                            CONCAT(
                               fir.fir_srno,
                               '/',
                               RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                           ) AS fir_srno,
                                fir.GD_NUM,
                                fir.ASSIGNED_IO_CD,
                                fir.RECORD_STATUS,
                                CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                                CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  
                        FROM t_fir_registration fir
                        INNER JOIN t_crime_act_section cs
                            ON cs.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND cs.RECORD_STATUS <> 'D'
                            AND (
                                   cs.SECTION_CD LIKE '4375-64%'
                                OR cs.SECTION_CD LIKE '4375-65%'
                                OR cs.SECTION_CD LIKE '4375-66%'
                                OR cs.SECTION_CD LIKE '4375-67%'
                                OR cs.SECTION_CD LIKE '4375-68%'
                                OR cs.SECTION_CD LIKE '4375-70%'
                                OR cs.SECTION_CD LIKE '4375-71%'
                                OR cs.SECTION_CD IN ('3039-4','3039-6','3039-8','3039-10')
                            )
                        LEFT JOIN (
                            SELECT
                                FIR_REG_NUM,
                                MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            WHERE RECORD_STATUS <> 'D'
                            GROUP BY FIR_REG_NUM
                        ) tfr
                            ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                          AND fir.PS_CD = @PSCode
                          AND tfr.CHARGESHEET_DT IS NOT NULL ";

                default:
                    return null;
            }
        }
            private string GetBnssQuery(string column)
        {
            switch (column)
            {
                case "TotalFIR":
                    return @"SELECT 
                                DISTINCT
                        CONCAT(
                           fr.fir_srno,
                           '/',
                           RIGHT(YEAR(fr.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fr.GD_NUM,
                        fr.ASSIGNED_IO_CD,
                        fr.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fr.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                CONVERT(VARCHAR(10), fr.REG_DT, 105) AS REG_DT  
                            FROM 
                                t_fir_act_section fas
                            JOIN 
                                t_fir_registration fr ON fas.FIR_REG_NUM = fr.FIR_REG_NUM
                                join Puducherry_PS_Name ps on ps.Ps_Code = fr.PS_CD
                            WHERE 
                                fas.ACT_CD = '4377' and @pscode=fr.PS_CD
                                AND fas.SECTION_CD = '4377-194'
                                AND fr.RECORD_CREATED_ON BETWEEN @StartDate AND @EndDate;";

                case "FIRCompletedTimeline": return @"
                    SELECT  DISTINCT
                        CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  

                    FROM t_fir_registration fir
                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_Code = fir.PS_CD
                    INNER JOIN t_crime_act_section tcas
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcas.RECORD_STATUS <> 'D'
                        AND tcas.SECTION_CD = '4377-194'

                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                    LEFT JOIN t_court_disposal tcd
                        ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
                        AND tcd.RECORD_STATUS <> 'D'

                    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and @PSCode = fir.PS_CD 
                    and DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60";


                case "CSWithinTimeline": return @"
                        SELECT  DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno, fir.GD_NUM, fir.ASSIGNED_IO_CD, fir.RECORD_STATUS,
                            CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  

                            FROM t_fir_registration fir
                            INNER JOIN Puducherry_PS_Name ps
                                ON ps.PS_Code = fir.PS_CD
                            INNER JOIN t_crime_act_section tcas
                                ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                                AND tcas.RECORD_STATUS <> 'D'
                                AND tcas.SECTION_CD = '4377-194'

                            LEFT JOIN (
                                SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                                FROM t_final_report
                                GROUP BY FIR_REG_NUM
                            ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                            LEFT JOIN t_court_disposal tcd
                                ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
                                AND tcd.RECORD_STATUS <> 'D'

                            WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and @PSCode = fir.PS_CD 
                            and DATEDIFF(DAY,fir.REG_DT,GETDATE()) >=60 AND DATEDIFF(DAY,fir.REG_DT,tfr.CHARGESHEET_DT) <= 60 ";

                case "CSBeyondTimeline": return @"
                   SELECT  DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno, fir.GD_NUM, fir.ASSIGNED_IO_CD, fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  

                        FROM t_fir_registration fir
                        INNER JOIN Puducherry_PS_Name ps
                            ON ps.PS_Code = fir.PS_CD
                        INNER JOIN t_crime_act_section tcas
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND tcas.RECORD_STATUS <> 'D'
                            AND tcas.SECTION_CD = '4377-194'

                        LEFT JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        LEFT JOIN t_court_disposal tcd
                            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND tcd.RECORD_STATUS <> 'D'

                        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and @PSCode = fir.PS_CD and
                        DATEDIFF(DAY,fir.REG_DT,GETDATE()) >=60 AND DATEDIFF(DAY,fir.REG_DT,tfr.CHARGESHEET_DT) > 60;   ";
                case "CSPending": return @"
                    SELECT  DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno, fir.GD_NUM, fir.ASSIGNED_IO_CD, fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT  

                        FROM t_fir_registration fir
                        INNER JOIN Puducherry_PS_Name ps
                            ON ps.PS_Code = fir.PS_CD
                        INNER JOIN t_crime_act_section tcas
                            ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND tcas.RECORD_STATUS <> 'D'
                            AND tcas.SECTION_CD = '4377-194'

                        LEFT JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        LEFT JOIN t_court_disposal tcd
                            ON tcd.FIR_REG_NUM = fir.FIR_REG_NUM
                            AND tcd.RECORD_STATUS <> 'D'

                        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and @PSCode = fir.PS_CD and
                        DATEDIFF(DAY, fir.REG_DT, GETDATE()) >= 60
                                 AND tfr.CHARGESHEET_DT IS NULL ";

                case "FIRWithinTimeline": return @"
                    SELECT DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT,
                        CONVERT(VARCHAR(10), tfr.CHARGESHEET_DT, 105) AS CHARGESHEET_DT
                        
                    FROM t_fir_registration fir
                    INNER JOIN t_fir_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
                    and @pscode = fir.PS_CD
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                            AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE ( tcas.SECTION_CD LIKE '4377-194')
                                AND RECORD_STATUS <> 'D' )";

                case "CSWithinTimeline2": return @"
                        SELECT DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                            fir.GD_NUM,
                            fir.ASSIGNED_IO_CD,
                            fir.RECORD_STATUS,
                            CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                            CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT,
                            CONVERT(VARCHAR(10), tfr.CHARGESHEET_DT, 105) AS CHARGESHEET_DT
                        FROM t_fir_registration fir
                        INNER JOIN t_fir_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
                        and @pscode = fir.PS_CD
                        LEFT JOIN (
                            SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                            FROM t_final_report
                            GROUP BY FIR_REG_NUM
                        ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                        WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and tfr.CHARGESHEET_DT IS NOT NULL 
                        AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) <= 90
                                AND fir.FIR_REG_NUM IN (
                                SELECT DISTINCT FIR_REG_NUM
                                FROM t_crime_act_section
                                WHERE ( tcas.SECTION_CD LIKE '4377-194')
                                  AND RECORD_STATUS <> 'D' )";

                case "CSBeyondTimeline2": return @"
                   SELECT DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT,
                        CONVERT(VARCHAR(10), tfr.CHARGESHEET_DT, 105) AS CHARGESHEET_DT
                    FROM t_fir_registration fir
                    INNER JOIN t_fir_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
                    and @pscode = fir.PS_CD
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and tfr.CHARGESHEET_DT IS NOT NULL 
                    AND DATEDIFF(DAY, fir.REG_DT, tfr.CHARGESHEET_DT) > 90
                            AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE ( tcas.SECTION_CD LIKE '4377-194')
                              AND RECORD_STATUS <> 'D' ) ";

                case "CSPending2": return @"
                    SELECT DISTINCT  CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT,
                        CONVERT(VARCHAR(10), tfr.CHARGESHEET_DT, 105) AS CHARGESHEET_DT
                    FROM t_fir_registration fir
                    INNER JOIN t_fir_act_section tcas ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM AND tcas.RECORD_STATUS <> 'D'
                    and @pscode = fir.PS_CD
                    LEFT JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        GROUP BY FIR_REG_NUM
                    ) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM

                    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate and tfr.CHARGESHEET_DT IS NULL
                            AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE ( tcas.SECTION_CD LIKE '4377-194')
                              AND RECORD_STATUS <> 'D' ) ;";

                case "TotalCS": return @"
                       SELECT DISTINCT
                         CONCAT(
                           fir.fir_srno,
                           '/',
                           RIGHT(YEAR(fir.RECORD_CREATED_ON), 2)
                       ) AS fir_srno,
                        fir.GD_NUM,
                        fir.ASSIGNED_IO_CD,
                        fir.RECORD_STATUS,
                        CONVERT(VARCHAR(10), fir.RECORD_CREATED_ON, 105) AS RECORD_CREATED_ON,
                        CONVERT(VARCHAR(10), fir.REG_DT, 105) AS REG_DT
                    FROM t_fir_registration fir

                    INNER JOIN Puducherry_PS_Name ps
                        ON ps.PS_CODE = fir.PS_CD

                    INNER JOIN t_fir_act_section tcas
                        ON tcas.FIR_REG_NUM = fir.FIR_REG_NUM
                       AND tcas.RECORD_STATUS <> 'D'

                    INNER JOIN (
                        SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT
                        FROM t_final_report
                        WHERE RECORD_STATUS <> 'D'
                        GROUP BY FIR_REG_NUM
                    ) tfr
                        ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM   -- 🔑 ensures TOTAL CS only

                    WHERE fir.REG_DT BETWEEN @StartDate AND @EndDate
                      AND fir.PS_CD = @PSCode
                      AND fir.FIR_REG_NUM IN (
                            SELECT DISTINCT FIR_REG_NUM
                            FROM t_crime_act_section
                            WHERE SECTION_CD LIKE '4377-194'
                              AND RECORD_STATUS <> 'D'
                      )

                    ORDER BY fir_srno; ";

                default:
                    return null;
            }
        }
    
    }
}
