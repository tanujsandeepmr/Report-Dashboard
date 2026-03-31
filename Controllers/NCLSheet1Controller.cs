using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ReportsApp.Models;
using System.Data;

namespace ReportsApp.Controllers
{
    public class NCLSheet1Controller : BaseController
    {
        private readonly IConfiguration _configuration;

        public NCLSheet1Controller(IConfiguration configuration)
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
            ViewBag.PoliceStations = GetPoliceStations();
            ViewBag.SelectedStation = "ALL POLICE STATIONS";

            // Return empty list on first load or call ProcessFetch to show data immediately
            return ProcessFetch(fromDt, toDt, "ALL POLICE STATIONS");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(DateTime fromDate, DateTime toDate, string policeStation)
        {
            ViewBag.FromDate = fromDate.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate.ToString("yyyy-MM-dd");
            ViewBag.PoliceStations = GetPoliceStations();
            ViewBag.SelectedStation = policeStation ?? "ALL POLICE STATIONS";

            return ProcessFetch(fromDate, toDate, policeStation);
        }

        private IActionResult ProcessFetch(DateTime fromDt, DateTime toDt, string station)
        {
            var list = new List<NCLSheet1>();
            string connStr = _configuration.GetConnectionString("ReportsDB");

            // SQL with Dynamic WHERE clause for Station
            string query = @";WITH BaseFIR AS
            (
                SELECT DISTINCT
                    st.STATE,
                    fir.FIR_REG_NUM,
                    CAST(fir.FIR_SRNO AS VARCHAR(50)) + '/' + RIGHT(CAST(YEAR(fir.REG_DT) AS VARCHAR(4)), 2) AS FIR_SRNO,
                    fir.REG_DT,
                    mps.PS,
                    tfr.CHARGESHEET_DT,
                    CASE WHEN tfr.CHARGESHEET_DT IS NOT NULL THEN 'Filed' ELSE 'Pending' END AS Chargesheet_Status,
                    STUFF((SELECT DISTINCT ', ' + t3.SECTION_CD FROM t_crime_act_section t3 WHERE t3.FIR_REG_NUM = fir.FIR_REG_NUM AND t3.RECORD_STATUS <> 'D' FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, '') AS Sections
                FROM t_fir_registration fir
                JOIN m_state st ON st.STATE_CD = fir.STATE_CD AND st.LANG_CD = 99
                JOIN m_police_station mps ON mps.PS_CD = fir.PS_CD AND mps.LANG_CD = 99
                LEFT JOIN (SELECT FIR_REG_NUM, MIN(CHARGESHEET_DT) AS CHARGESHEET_DT FROM t_final_report GROUP BY FIR_REG_NUM) tfr ON tfr.FIR_REG_NUM = fir.FIR_REG_NUM
                WHERE fir.REG_DT BETWEEN @FromDate AND @ToDate
                AND EXISTS (SELECT 1 FROM t_crime_act_section a WHERE a.FIR_REG_NUM = fir.FIR_REG_NUM AND a.ACT_CD = '4375' AND a.RECORD_STATUS <> 'D')
            ),
            FinalData AS
            (
                SELECT *, '60 Days' AS Case_Days FROM BaseFIR bf
                WHERE NOT EXISTS (SELECT 1 FROM t_crime_act_section s WHERE s.FIR_REG_NUM = bf.FIR_REG_NUM AND s.SECTION_CD IN ('4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)','4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178','4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)') AND s.RECORD_STATUS <> 'D')
                UNION ALL
                SELECT *, '90 Days' AS Case_Days FROM BaseFIR bf
                WHERE EXISTS (SELECT 1 FROM t_crime_act_section s WHERE s.FIR_REG_NUM = bf.FIR_REG_NUM AND s.SECTION_CD IN ('4375-103(1)','4375-103(2)','4375-104','4375-105','4375-107','4375-109(1)','4375-109(2)','4375-111(2)(a)','4375-111(2)(b)','4375-111(3)','4375-111(4)','4375-111(5)','4375-111(6)','4375-111(7)','4375-113(2)(a)','4375-113(2)(b)','4375-113(3)','4375-113(4)','4375-113(5)','4375-113(6)','4375-113(7)','4375-117(3)','4375-118(2)','4375-119(2)','4375-124(1)','4375-139(1)','4375-139(2)','4375-140(1)','4375-140(2)','4375-143(3)','4375-143(4)','4375-143(5)','4375-143(6)','4375-143(7)','4375-145','4375-147','4375-148','4375-149','4375-152','4375-153','4375-156','4375-158','4375-159','4375-160','4375-178','4375-179','4375-181','4375-230(1)','4375-230(2)','4375-231','4375-232(2)','4375-260(a)','4375-263(e)','4375-309(4)','4375-309(6)','4375-310(6)','4375-310(2)','4375-310(3)','4375-317(3)','4375-317(4)','4375-326(g)','4375-327(2)','4375-331(4)','4375-331(6)','4375-331(8)','4375-331(7)','4375-332(a)','4375-338','4375-339','4375-341(1)','4375-341(4)','4375-342(1)','4375-343','4375-80(2)','4375-89','4375-90(2)') AND s.RECORD_STATUS <> 'D')
            )
            SELECT * FROM FinalData ";

            // Dynamic Filter Logic
            if (!string.IsNullOrEmpty(station) && station != "ALL POLICE STATIONS")
            {
                query += " WHERE PS = @Station ";
            }

            query += " ORDER BY CASE WHEN Case_Days = '60 Days' THEN 1 ELSE 2 END, REG_DT DESC";

            try
            {
                using (var conn = new SqlConnection(connStr))
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.Add("@FromDate", SqlDbType.DateTime).Value = fromDt.Date;
                    cmd.Parameters.Add("@ToDate", SqlDbType.DateTime).Value = toDt.Date.AddDays(1).AddSeconds(-1);

                    if (!string.IsNullOrEmpty(station) && station != "ALL POLICE STATIONS")
                        cmd.Parameters.Add("@Station", SqlDbType.NVarChar).Value = station;

                    cmd.CommandTimeout = 2500;
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            list.Add(new NCLSheet1
                            {
                                State = reader["STATE"]?.ToString(),
                                PS = reader["PS"]?.ToString(),
                                FIRRegNum = reader["FIR_SRNO"]?.ToString(),
                                RegDt = Convert.ToDateTime(reader["REG_DT"]),
                                Sections = reader["Sections"]?.ToString(),
                                ChargesheetStatus = reader["Chargesheet_Status"]?.ToString(),
                                ChargesheetDt = reader["CHARGESHEET_DT"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(reader["CHARGESHEET_DT"]),
                                CaseDays = reader["Case_Days"]?.ToString()
                            });
                        }
                    }
                }
            }
            catch (Exception ex) { ViewBag.Error = ex.Message; }

            return View("Index", list);
        }

        private List<string> GetPoliceStations()
        {
            var stations = new List<string> { "ALL POLICE STATIONS" };
            string connectionString = _configuration.GetConnectionString("ReportsDB");

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    // We use the table from your working example because we know it has data
                    string sql = "SELECT ps_name FROM Puducherry_PS_Name ORDER BY ps_name";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.CommandTimeout = 60;
                        conn.Open();
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                stations.Add(reader["ps_name"].ToString());
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log the error so you can see it in the Output window
                System.Diagnostics.Debug.WriteLine("Error fetching stations: " + ex.Message);
            }

            return stations;
        }
    }
}