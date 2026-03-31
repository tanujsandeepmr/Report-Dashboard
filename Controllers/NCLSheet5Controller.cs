using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet5Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet5Controller(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // GET: Loads data automatically for the last 1 month on page entry
        [HttpGet]
        public IActionResult Index()
        {
            DateTime fromDt = DateTime.Now.AddMonths(-1);
            DateTime toDt = DateTime.Now;

            ViewBag.FromDate = fromDt.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDt.ToString("yyyy-MM-dd");

            return ProcessFetch(fromDt, toDt);
        }

        // POST: Reloads data based on user filter selection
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
            var list = new List<NCLSheet5>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                string query = @"SELECT DISTINCT
                                    fir.FIR_REG_NUM,
                                    fir.REG_DT AS FIR_Registration_Date,
                                    tfr.CHARGESHEET_DT AS Chargesheet_Date,
                                    CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL THEN 'Chargesheet Filed' ELSE 'Pending' END AS Chargesheet_Filed,
                                    cas.ACT_CD AS Act_Code,
                                    cas.SECTION_CD AS Section_Code,
                                    ps.PS AS Police_Station
                                FROM t_fir_registration fir
                                LEFT JOIN t_final_report tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                                JOIN t_crime_act_section cas ON cas.FIR_REG_NUM = fir.FIR_REG_NUM
                                JOIN m_police_station ps ON ps.PS_CD = fir.PS_CD AND ps.LANG_CD = 99
                                WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
                                  AND cas.SECTION_CD IN (
                                    '4375-103(1)','4375-103(2)','4375-105','4375-107','4375-108','4375-109(1)',
                                    '4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)',
                                    '4375-111(6)','4375-111(7)','4375-112','4375-113(3)','4375-113(4)','4375-113(5)',
                                    '4375-113(6)','4375-113(7)','4375-117(2)','4375-117(4)','4375-119(1)','4375-119(2)',
                                    '4375-120(1)','4375-120(2)','4375-121(2)','4375-123','4375-124(1)','4375-124(2)',
                                    '4375-139(1)','4375-140(1)','4375-140(2)','4375-140(3)','4375-140(4)','4375-141',
                                    '4375-143(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-144(1)','4375-144(2)',
                                    '4375-145','4375-147','4375-148','4375-149','4375-150','4375-151','4375-152',
                                    '4375-153','4375-154','4375-155','4375-156','4375-158','4375-159','4375-160',
                                    '4375-162','4375-178','4375-179','4375-180','4375-181','4375-187','4375-188',
                                    '4375-229(1)','4375-230(1)','4375-230(2)','4375-232','4375-238(a)','4375-248(b)',
                                    '4375-250(a)','4375-251(a)','4375-253(a)','4375-254','4375-257','4375-258',
                                    '4375-259(a)','4375-260(a)','4375-260(b)','4375-263(c)','4375-263(d)','4375-263(e)',
                                    '4375-283','4375-295','4375-305','4375-306','4375-307','4375-308(2)','4375-308(4)',
                                    '4375-308(5)','4375-308(6)','4375-308(7)','4375-309(4)','4375-309(5)','4375-309(6)',
                                    '4375-310(2)','4375-310(3)','4375-310(4)','4375-310(5)','4375-310(6)','4375-311',
                                    '4375-312','4375-313','4375-316(3)','4375-316(4)','4375-316(5)','4375-317(3)',
                                    '4375-317(4)','4375-318(4)','4375-326(d)','4375-326(f)','4375-326(g)','4375-327(1)',
                                    '4375-327(2)','4375-328','4375-331(5)','4375-331(6)','4375-331(7)','4375-331(8)',
                                    '4375-332(a)','4375-332(b)','4375-333','4375-336(3)','4375-337','4375-338',
                                    '4375-339','4375-341(1)','4375-341(2)','4375-342(1)','4375-342(2)','4375-343',
                                    '4375-344','4375-351(3)','4375-55','4375-57','4375-58(a)','4375-59(b)','4375-64(1)',
                                    '4375-67','4375-69','4375-76','4375-80(2)','4375-81','4375-82(1)','4375-82(2)',
                                    '4375-83','4375-87','4375-89','4375-90(1)','4375-90(2)','4375-91','4375-92','4375-93',
                                    '4375-95','4375-96','4375-97','4375-98','4375-99'
                                  )
                                  AND fir.FIR_REG_NUM IS NOT NULL
                                  AND fir.RECORD_STATUS <> 'D'
                                ORDER BY fir.REG_DT DESC, fir.FIR_REG_NUM;";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);
                    cmd.CommandTimeout = 2500;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet5
                            {
                                FIR_REG_NUM = reader["FIR_REG_NUM"].ToString(),
                                FIR_Registration_Date = Convert.ToDateTime(reader["FIR_Registration_Date"]),
                                Chargesheet_Date = reader["Chargesheet_Date"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["Chargesheet_Date"]),
                                Chargesheet_Filed = reader["Chargesheet_Filed"].ToString(),
                                Act_Code = reader["Act_Code"].ToString(),
                                Section_Code = reader["Section_Code"].ToString(),
                                Police_Station = reader["Police_Station"].ToString()
                            });
                        }
                    }
                }
            }
            return View("Index", list);
        }
    }
}