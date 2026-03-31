using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;
using Microsoft.Extensions.Configuration;

namespace ReportsApp.Controllers
{
    public class PragatiForm3Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm3Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ✅ GET: Default Page Load (Now loads data automatically)
        [HttpGet]
        public IActionResult Index()
        {
            // Default to current year and month
            int year = DateTime.Now.Year;
            int month = DateTime.Now.Month;

            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            // Permanent table: Fetch data immediately on load
            var model = GetPragatiData(year, month);
            return View(model);
        }

        // ✅ POST: When user selects Year & Month and clicks Generate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = GetPragatiData(year, month);
            return View(model);
        }

        // ✅ Shared Logic to Fetch Data
        private PragatiForm3Model GetPragatiData(int year, int month)
        {
            var model = new PragatiForm3Model();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using var conn = new SqlConnection(connStr);
                conn.Open();

                // Total FIR Registered
                model.TotalFIRRegistered = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM t_fir_registration
                    WHERE YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);

                model.TotalFIREnteredInCAS = model.TotalFIRRegistered; // Usually same for this report logic

                // FORM 2: Crime Detail
                model.TotalCrimeFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM T_CRIME_DETAIL WHERE FIR_REG_NUM IS NOT NULL AND record_status = 'c'
                    AND YEAR(crime_detail_prep_dt) = @Year AND MONTH(crime_detail_prep_dt) = @Month",
                    year, month);
                model.TotalCrimeFormsEnteredCAS = model.TotalCrimeFormsFilled;

                // FORM 3: Arrest Memo
                model.TotalArrestFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(*) FROM t_arrest_memo 
                    WHERE IS_ARRESTED_SURRENDER IN ('A','S')
                    AND YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);
                model.TotalArrestFormsEnteredCAS = model.TotalArrestFormsFilled;

                model.TotalArrestPhotosUploaded = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT am.accused_srno)
                    FROM t_arrest_memo am
                    INNER JOIN t_accused_files af ON am.accused_srno = af.accused_srno
                    WHERE YEAR(am.RECORD_CREATED_ON) = @Year AND MONTH(am.RECORD_CREATED_ON) = @Month
                    AND af.file_belongs_to = 'Arrest memo Preparation' AND af.file_name IS NOT NULL",
                    year, month);

                // FORM 4: Seizure Memo
                model.TotalCasePropertyFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(*) FROM t_seizure_memo WHERE 
                    YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month
                    AND IS_FIR_NCR_REGISTERED = 'Y'",
                    year, month);
                model.TotalCasePropertyFormsEnteredCAS = model.TotalCasePropertyFormsFilled;

                // FORM 5: Final Report
                model.TotalFinalReportFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(FIR_REG_NUM) FROM T_FINAL_REPORT
                    WHERE YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);
                model.TotalFinalReportFormsEnteredCAS = model.TotalFinalReportFormsFilled;

                // FORM 6: Court Disposal
                model.TotalCourtDisposalFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM t_court_disposal
                    WHERE YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);
                model.TotalCourtDisposalFormsEnteredCAS = model.TotalCourtDisposalFormsFilled;

                // FORM 8: Missing Person
                model.TotalMissingPersonFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(mpr.mperson_reg_num) FROM t_missing_person_registration mpr
                    WHERE YEAR(mpr.MPERS_REG_DT) = @Year AND MONTH(mpr.MPERS_REG_DT) = @Month",
                    year, month);
                model.TotalMissingPersonFormsEnteredCAS = model.TotalMissingPersonFormsFilled;

                model.TotalMissingPersonPhotosUploaded = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT MPERSON_REG_NUM) FROM t_missing_person_file_uploads 
                    WHERE YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);

                // Add other forms (9, 10, 11, etc) following the same pattern...
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database error: " + ex.Message;
            }

            return model;
        }

        private static int ExecuteCount(SqlConnection conn, string query, int year, int month)
        {
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Year", year);
            cmd.Parameters.AddWithValue("@Month", month);
            var result = cmd.ExecuteScalar();
            return result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }
    }
}


















/*using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System;

namespace ReportsApp.Controllers
{
    public class PragatiForm3Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public PragatiForm3Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // ✅ GET: Default Page Load
        [HttpGet]
        public ViewResult Index()
        {
            var model = new PragatiForm3Model();
            ViewBag.SelectedYear = DateTime.Now.Year;
            ViewBag.SelectedMonth = DateTime.Now.Month;
            return View(model);
        }

        // ✅ POST: When user selects Year & Month
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ViewResult Index(int year, int month)
        {
            ViewBag.SelectedYear = year;
            ViewBag.SelectedMonth = month;

            var model = new PragatiForm3Model();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using var conn = new SqlConnection(connStr);
                conn.Open();

                // Total FIR Registered
                model.TotalFIRRegistered = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM t_fir_registration
                    WHERE YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                   year, month);

                // Total FIR Entered in CAS (separate query)
                model.TotalFIREnteredInCAS = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM t_fir_registration
                    WHERE YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month",
                   year, month);


                model.TotalCrimeFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM T_CRIME_DETAIL WHERE FIR_REG_NUM IS NOT NULL AND record_status = 'c'
                    AND YEAR(crime_detail_prep_dt) = @Year AND MONTH(crime_detail_prep_dt) = @Month",
                    year, month);


                // Separate query for CAS
                model.TotalCrimeFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) FROM T_CRIME_DETAIL WHERE FIR_REG_NUM IS NOT NULL AND record_status = 'c'
                    AND YEAR(crime_detail_prep_dt) = @Year AND MONTH(crime_detail_prep_dt) = @Month",
                    year, month);
                    


                // ✅ FORM 3 (IIF-3: Arrest Memo)
                model.TotalArrestFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(*) 
                    FROM t_arrest_memo 
                    WHERE IS_ARRESTED_SURRENDER IN ('A','S')
                      AND YEAR(RECORD_CREATED_ON) = @Year
                      AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);


                // Separate query for CAS entries
                model.TotalArrestFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(*) 
                        FROM t_arrest_memo 
                        WHERE IS_ARRESTED_SURRENDER IN ('A','S')
                          AND YEAR(RECORD_CREATED_ON) = @Year
                          AND MONTH(RECORD_CREATED_ON) = @Month",
                        year, month);

                // Total arrest photos uploaded (already separate)
                model.TotalArrestPhotosUploaded = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                        FROM (
                            SELECT DISTINCT
                                am.RECORD_CREATED_ON,
                                tr.chargesheet_dt
                            FROM t_arrest_memo am
                            INNER JOIN t_accused_files af
                                ON am.accused_srno = af.accused_srno
                               AND af.file_belongs_to = 'Arrest memo Preparation'
                            LEFT JOIN m_police_station ps
                                ON am.ps_cd = ps.ps_cd
                            LEFT JOIN t_crime_act_section cas
                                ON am.fir_reg_num = cas.fir_reg_num
                               AND cas.ACT_CD = 4375
                            LEFT JOIN t_final_report tr
                                ON am.fir_reg_num = tr.fir_reg_num
                            WHERE YEAR(am.RECORD_CREATED_ON) = @Year AND MONTH(am.RECORD_CREATED_ON) = @Month
                              AND ps.lang_cd = 99
                              AND af.file_name IS NOT NULL
                        ) x",
                        year, month);


                // ✅ FORM 4 (Seizure Memo)
                model.TotalCasePropertyFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(*) FROM t_seizure_memo WHERE 
                        YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month
                        AND IS_FIR_NCR_REGISTERED = 'Y'",
                        year, month);


                model.TotalCasePropertyFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(*) FROM t_seizure_memo WHERE 
                        YEAR(RECORD_CREATED_ON) = @Year AND MONTH(RECORD_CREATED_ON) = @Month
                        AND IS_FIR_NCR_REGISTERED = 'Y'",
                        year, month);


                // ✅ FORM 5 (Final Report)
                model.TotalFinalReportFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(FIR_REG_NUM) FROM T_FINAL_REPORT
                        WHERE 
                            YEAR(RECORD_CREATED_ON) = @Year 
                            AND MONTH(RECORD_CREATED_ON) = @Month",
                        year, month);


                model.TotalFinalReportFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(FIR_REG_NUM) FROM T_FINAL_REPORT
                        WHERE 
                            YEAR(RECORD_CREATED_ON) = @Year 
                            AND MONTH(RECORD_CREATED_ON) = @Month",
                        year, month);


                // ✅ FORM 6 (Court Disposal)
                model.TotalCourtDisposalFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) 
                    FROM t_court_disposal
                    WHERE YEAR(RECORD_CREATED_ON) = @Year
                      AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);

                model.TotalCourtDisposalFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(DISTINCT FIR_REG_NUM) 
                    FROM t_court_disposal
                    WHERE YEAR(RECORD_CREATED_ON) = @Year
                      AND MONTH(RECORD_CREATED_ON) = @Month",
                    year, month);


                // ✅ FORM 7 (Result of Appeal)
                model.TotalResultOfAppealFormsFilled = ExecuteCount(conn, @"
                    SELECT * 
                        FROM t_court_appeal
                        WHERE YEAR(RECORD_CREATED_ON) = @Year
                          AND MONTH(RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalResultOfAppealFormsEnteredCAS = ExecuteCount(conn, @"
                        SELECT * 
                            FROM t_court_appeal
                            WHERE YEAR(RECORD_CREATED_ON) = @Year
                              AND MONTH(RECORD_CREATED_ON) = @Month",
                            year, month);


                // ✅ FORM 8 (Missing Person)
                model.TotalMissingPersonFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(mpr.mperson_reg_num)
                        FROM t_missing_person_registration mpr
                        JOIN m_police_station ps 
                            ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE YEAR(mpr.MPERS_REG_DT) = @Year
                          AND MONTH(mpr.MPERS_REG_DT) = @Month",
                        year, month);

                model.TotalMissingPersonFormsEnteredCAS = ExecuteCount(conn, @"
                     SELECT COUNT(mpr.mperson_reg_num)
                        FROM t_missing_person_registration mpr
                        JOIN m_police_station ps 
                            ON mpr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE YEAR(mpr.MPERS_REG_DT) = @Year
                          AND MONTH(mpr.MPERS_REG_DT) = @Month",
                        year, month);

                model.TotalMissingPersonPhotosUploaded = ExecuteCount(conn, @"
                    select count(distinct MPERSON_REG_NUM) from t_missing_person_file_uploads where YEAR(RECORD_CREATED_ON) = @Year
                      AND MONTH(RECORD_CREATED_ON) = @Month",
                        year, month);



                // ✅ FORM 9 (Unidentified Person)
                model.TotalUnidentifiedPersonFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(up.unident_reg_num)
                        FROM t_unidentified_person up
                        JOIN m_police_station ps 
                            ON up.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE YEAR(up.RECORD_CREATED_ON) = @Year
                          AND MONTH(up.RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalUnidentifiedPersonFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(up.unident_reg_num)
                        FROM t_unidentified_person up
                        JOIN m_police_station ps 
                            ON up.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE YEAR(up.RECORD_CREATED_ON) = @Year
                          AND MONTH(up.RECORD_CREATED_ON) = @Month",
                        year, month);


                // ✅ FORM 10 (Unidentified Dead Body)
                model.TotalUnidentifiedDeadBodyFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(dbr.db_inquest_num)
                        FROM t_dead_body_registration dbr
                        JOIN m_police_station ps 
                            ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE dbr.IS_DB_IDENTIFIED = 'N'
                          AND YEAR(dbr.RECORD_CREATED_ON) = @Year
                          AND MONTH(dbr.RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalUnidentifiedDeadBodyFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(dbr.db_inquest_num)
                        FROM t_dead_body_registration dbr
                        JOIN m_police_station ps 
                            ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE dbr.IS_DB_IDENTIFIED = 'N'
                          AND YEAR(dbr.RECORD_CREATED_ON) = @Year
                          AND MONTH(dbr.RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalUnidentifiedDeadBodyPhotosUploaded = ExecuteCount(conn, @"
                   SELECT COUNT(dbr.db_inquest_num)
                        FROM t_dead_body_registration dbr
                        JOIN m_police_station ps 
                            ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE dbr.IS_DB_IDENTIFIED = 'N'
                          AND YEAR(dbr.RECORD_CREATED_ON) = @Year
                          AND MONTH(dbr.RECORD_CREATED_ON) = @Month",
                        year, month);

                // ✅ FORM 11 (Unnatural Death)
                model.TotalUnnaturalDeathFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(dbr.db_inquest_num)
                        FROM t_dead_body_registration dbr
                        JOIN m_police_station ps 
                            ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE dbr.IS_DEATH_NATURAL = 'N'
                          AND YEAR(dbr.RECORD_CREATED_ON) = @Year
                          AND MONTH(dbr.RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalUnnaturalDeathFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(dbr.db_inquest_num)
                        FROM t_dead_body_registration dbr
                        JOIN m_police_station ps 
                            ON dbr.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE dbr.IS_DEATH_NATURAL = 'N'
                          AND YEAR(dbr.RECORD_CREATED_ON) = @Year
                          AND MONTH(dbr.RECORD_CREATED_ON) = @Month",
                        year, month);


                // ✅ OCIS-1 (Gang Profile)
                // Total Gang Profile Forms Filled
                model.TotalGangProfileFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(gfd.gang_fir_srno)
                    FROM t_gang_fir_details gfd
                    JOIN m_police_station ps 
                        ON gfd.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                    WHERE YEAR(gfd.RECORD_CREATED_ON) = @Year
                      AND MONTH(gfd.RECORD_CREATED_ON) = @Month",
                                    year, month);

                // Total Gang Profile Forms Entered in CAS
                model.TotalGangProfileFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(gfd.gang_fir_srno)
                    FROM t_gang_fir_details gfd
                    JOIN m_police_station ps 
                        ON gfd.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                    WHERE YEAR(gfd.RECORD_CREATED_ON) = @Year
                      AND MONTH(gfd.RECORD_CREATED_ON) = @Month",
                                    year, month);



                // ✅ OCIS-2 (Gang Activity)
                model.TotalGangActivityFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                    FROM (
                        SELECT distinct voc.*, ps.PS
                                        FROM VIEW_REG_GET_GANG_ORG_CRIME_REGISTER_DETAILS voc
                                        LEFT JOIN m_police_station ps 
                                            ON voc.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                                        WHERE YEAR(voc.RECORD_CREATED_ON) = @Year
                                          AND MONTH(voc.RECORD_CREATED_ON) = @Month
                    ) x;",
                    year, month);

                model.TotalGangActivityFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                    FROM (
                        SELECT distinct voc.*, ps.PS
                                        FROM VIEW_REG_GET_GANG_ORG_CRIME_REGISTER_DETAILS voc
                                        LEFT JOIN m_police_station ps 
                                            ON voc.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                                        WHERE YEAR(voc.RECORD_CREATED_ON) = @Year
                                          AND MONTH(voc.RECORD_CREATED_ON) = @Month
                    ) x ",
                        year, month);


                // ✅ OCIS-3 (Member Details)
                model.TotalMemberDetailsFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(gm.gang_memb_srno)
                        FROM t_gang_members gm
                        JOIN m_police_station ps 
                            ON gm.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE YEAR(gm.RECORD_CREATED_ON) = @Year
                          AND MONTH(gm.RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalMemberDetailsFormsEnteredCAS = ExecuteCount(conn, @"
                        SELECT COUNT(gm.gang_memb_srno)
                        FROM t_gang_members gm
                        JOIN m_police_station ps 
                            ON gm.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE YEAR(gm.RECORD_CREATED_ON) = @Year
                          AND MONTH(gm.RECORD_CREATED_ON) = @Month",
                        year, month);


                // ✅ Unclaimed Property
                model.TotalUnclaimedPropertyFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(pi.PROP_REG_NUM)
                        FROM t_property_info pi
                        JOIN m_police_station ps 
                            ON pi.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE pi.PROP_BELONG_TO_CD IN ('4', '3')
                          AND YEAR(pi.RECORD_CREATED_ON) = @Year
                          AND MONTH(pi.RECORD_CREATED_ON) = @Month",
                        year, month);

                model.TotalUnclaimedPropertyFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(pi.PROP_REG_NUM)
                        FROM t_property_info pi
                        JOIN m_police_station ps 
                            ON pi.PS_CD = ps.PS_CD AND ps.LANG_CD = 99
                        WHERE pi.PROP_BELONG_TO_CD IN ('4', '3')
                          AND YEAR(pi.RECORD_CREATED_ON) = @Year
                          AND MONTH(pi.RECORD_CREATED_ON) = @Month",
                        year, month);


                model.TotalPreventiveActionFormsFilled = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                    FROM VIEW_REG_PREVENTIVE_ACTION_DETAILS vpad
                    JOIN m_police_station ps 
                        ON vpad.ps_id = ps.PS_CD AND ps.LANG_CD = 99
                    WHERE YEAR(vpad.RECORD_CREATED_ON) = @Year
                      AND MONTH(vpad.RECORD_CREATED_ON) = @Month",
                    year, month);
                model.TotalPreventiveActionFormsEnteredCAS = ExecuteCount(conn, @"
                    SELECT COUNT(*)
                    FROM VIEW_REG_PREVENTIVE_ACTION_DETAILS vpad
                    JOIN m_police_station ps 
                        ON vpad.ps_id = ps.PS_CD AND ps.LANG_CD = 99
                    WHERE YEAR(vpad.RECORD_CREATED_ON) = @Year
                      AND MONTH(vpad.RECORD_CREATED_ON) = @Month",
                                    year, month);


            }
            catch (Exception ex)
            {
                ViewBag.Error = "Database error: " + ex.Message;
            }

            return View(model);
        }

        private static int ExecuteCount(SqlConnection conn, string query, int year, int month)
        {
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Year", year);
            cmd.Parameters.AddWithValue("@Month", month);
            return Convert.ToInt32(cmd.ExecuteScalar() ?? 0);
        }
    }
}
*/