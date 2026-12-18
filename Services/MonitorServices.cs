using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;

namespace RawMat.Services
{
    /// <summary>
    /// ตัวช่วยต่อฐานข้อมูลสำหรับงาน Mcode Monitor และ 1st Lot
    ///
    /// ไม่ใช้ DatabaseAction / TransMysqlModels เหมือนส่วนอื่น เพราะ connection string ตรงนั้นเป็น static ตัวเดียว
    /// ใช้ร่วมกันทุก thread (หน้า Check Sheet ค้นใน Task.Run , ตัวนับหัวเมนูก็ค้นใน background)
    /// ถ้าส่วนนี้ไปตั้งเป็นฐาน 1st Lot ระหว่างที่ thread อื่นกำลัง query ฐาน QA จะ query ผิดฐาน
    /// ที่นี่เปิด connection ของตัวเองทุกครั้ง และส่งค่าเป็น parameter (ไม่ต่อ string)
    /// </summary>
    internal static class MonitorDb
    {
        public const string QaConnectionName = "ConnectionStrMysqlQA";
        public const string FirstLotConnectionName = "ConnectionStrMysql1stlot";

        private const int CommandTimeoutSeconds = 15;

        public static string Connection(string name)
        {
            ConnectionStringSettings setting = ConfigurationManager.ConnectionStrings[name];
            if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
            {
                throw new InvalidOperationException($"ไม่พบ connection string '{name}' ใน App.config");
            }

            return setting.ConnectionString;
        }

        public static MySqlParameter P(string name, object value)
        {
            return new MySqlParameter(name, value ?? DBNull.Value);
        }

        public static DataTable Query(string connectionName, string sql, params MySqlParameter[] parameters)
        {
            using (var connection = new MySqlConnection(Connection(connectionName)))
            using (var command = new MySqlCommand(sql, connection))
            {
                command.CommandTimeout = CommandTimeoutSeconds;
                if (parameters != null)
                {
                    command.Parameters.AddRange(parameters);
                }

                connection.Open();
                var table = new DataTable();
                using (var adapter = new MySqlDataAdapter(command))
                {
                    adapter.Fill(table);
                }

                return table;
            }
        }

        public static int Execute(string connectionName, string sql, params MySqlParameter[] parameters)
        {
            using (var connection = new MySqlConnection(Connection(connectionName)))
            using (var command = new MySqlCommand(sql, connection))
            {
                command.CommandTimeout = CommandTimeoutSeconds;
                if (parameters != null)
                {
                    command.Parameters.AddRange(parameters);
                }

                connection.Open();
                return command.ExecuteNonQuery();
            }
        }
    }

    /// <summary>
    /// อ่านฐานของโปรแกรม 1st Lot (connection "ConnectionStrMysql1stlot")
    /// เงื่อนไขเดียวกับโปรแกรม 1050 : มีใบขอ 1st Lot ของ M-Code นี้ที่ Status = 'Doing' และยังใช้งานอยู่ (Inuse = 1)
    /// </summary>
    internal static class FirstLotServices
    {
        /// <summary>คืนชุด M-Code ที่กำลังทำ 1st Lot อยู่ , ต่อฐานไม่ได้จะโยน exception ให้หน้าจอแจ้ง Error</summary>
        public static HashSet<string> SearchDoingMCodes()
        {
            const string sql = @"SELECT DISTINCT TRIM(M_Code) AS M_CODE
                                 FROM request_lot
                                 WHERE Status = 'Doing' AND Inuse = 1";

            DataTable table = MonitorDb.Query(MonitorDb.FirstLotConnectionName, sql);

            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in table.Rows)
            {
                string mCode = Convert.ToString(row["M_CODE"])?.Trim();
                if (!string.IsNullOrEmpty(mCode))
                {
                    result.Add(mCode);
                }
            }

            return result;
        }
    }

    /// <summary>ตาราง info_mcode_monitor / db_mcode_monitor_result (ฐาน QA)</summary>
    internal static class MonitorServices
    {
        public const string ResultGood = "GOOD";
        public const string ResultNg = "NG";
        public const string AutoInactiveBy = "AUTO";

        // ---------------- Setting ----------------

        /// <param name="status">"" = ทั้งหมด , "1" = Active , "0" = InActive (เหมือน combo หน้า M-Code Inspection)</param>
        public static DataTable SearchMonitorSetting(string status, string mCodeFilter)
        {
            string sql = @"SELECT m.ID,
                                  m.M_CODE AS `M Code`,
                                  MAX(b.ITEM_EXTERNAL_SHORT_NAME) AS `Material Name`,
                                  MAX(c.VENDOR_NAME) AS `Vendor`,
                                  CASE WHEN m.ACTIVE = 1 THEN 'Active' ELSE 'InActive' END AS `Status`,
                                  m.CYCLE_NO AS `Cycle`,
                                  (SELECT x.SEQ FROM db_mcode_monitor_result x
                                    WHERE x.M_CODE = m.M_CODE AND x.CYCLE_NO = m.CYCLE_NO
                                    ORDER BY x.ID DESC LIMIT 1) AS LAST_SEQ,
                                  (SELECT x.RESULT FROM db_mcode_monitor_result x
                                    WHERE x.M_CODE = m.M_CODE AND x.CYCLE_NO = m.CYCLE_NO
                                    ORDER BY x.ID DESC LIMIT 1) AS LAST_RESULT,
                                  (SELECT COUNT(*) FROM db_mcode_monitor_result x
                                    WHERE x.M_CODE = m.M_CODE AND x.CYCLE_NO = m.CYCLE_NO AND x.RESULT = 'NG') AS NG_COUNT,
                                  m.REASON AS `Reason`,
                                  m.ACTIVE_DATE AS `Active Date`,
                                  m.ACTIVE_BY AS `Active By`,
                                  m.INACTIVE_DATE AS `Inactive Date`,
                                  m.INACTIVE_BY AS `Inactive By`,
                                  m.INACTIVE_REASON AS `Inactive Reason`
                           FROM info_mcode_monitor m
                           LEFT JOIN mes.item_manufacturing b ON TRIM(b.ITEM_CODE_FOR_SUPPORT_MES) = m.M_CODE
                           LEFT JOIN mes.vendor c ON c.VENDOR_ID = b.VENDOR_ID
                           WHERE (@status = '' OR m.ACTIVE = @status)
                             AND (@mcode = '' OR m.M_CODE LIKE CONCAT('%', @mcode, '%'))
                           GROUP BY m.ID, m.M_CODE, m.ACTIVE, m.CYCLE_NO, m.REASON, m.ACTIVE_DATE, m.ACTIVE_BY,
                                    m.INACTIVE_DATE, m.INACTIVE_BY, m.INACTIVE_REASON
                           ORDER BY m.ACTIVE DESC, m.M_CODE";

            return MonitorDb.Query(MonitorDb.QaConnectionName, sql,
                MonitorDb.P("@status", status ?? string.Empty),
                MonitorDb.P("@mcode", (mCodeFilter ?? string.Empty).Trim()));
        }

        /// <summary>M-Code นี้มีค่าการตรวจใน M-Code Inspection (info_mat_inspection_list) แล้วหรือยัง (ไม่สน INUSE)</summary>
        public static bool HasInspectionSetting(string mCode)
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                "SELECT COUNT(*) AS CNT FROM info_mat_inspection_list WHERE TRIM(M_CODE) = @mcode",
                MonitorDb.P("@mcode", mCode.Trim()));

            return Convert.ToInt32(table.Rows[0]["CNT"]) > 0;
        }

        /// <summary>
        /// สถานะค่าการตรวจของ M-Code : null = ยังไม่มีค่าการตรวจ , true = อยู่ใน ZZ5 (INUSE = 1) ,
        /// false = มีค่าการตรวจแต่ไม่อยู่ใน ZZ5 (ค่าการตรวจของ Monitor อยู่แบบนี้)
        /// </summary>
        public static bool? SearchInspectionInZz5(string mCode)
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                @"SELECT COUNT(*) AS CNT, MAX(CASE WHEN INUSE = 1 THEN 1 ELSE 0 END) AS IN_ZZ5
                    FROM info_mat_inspection_list WHERE TRIM(M_CODE) = @mcode",
                MonitorDb.P("@mcode", mCode.Trim()));

            if (Convert.ToInt32(table.Rows[0]["CNT"]) == 0) return null;
            return Convert.ToInt32(table.Rows[0]["IN_ZZ5"]) == 1;
        }

        /// <summary>คืนแถว info_mcode_monitor ของ M-Code นี้ (ไม่มีคืน null)</summary>
        public static DataRow SearchMonitor(string mCode)
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                "SELECT ID, M_CODE, ACTIVE, CYCLE_NO, REASON, ACTIVE_DATE, INACTIVE_DATE, INACTIVE_BY, INACTIVE_REASON FROM info_mcode_monitor WHERE M_CODE = @mcode",
                MonitorDb.P("@mcode", mCode.Trim()));

            return table.Rows.Count > 0 ? table.Rows[0] : null;
        }

        /// <summary>M-Code นี้กำลัง Monitor อยู่ (Active) และมีค่าการตรวจแล้ว</summary>
        public static bool IsActiveMonitor(string mCode)
        {
            DataRow monitor = SearchMonitor(mCode);
            return monitor != null && Convert.ToInt32(monitor["ACTIVE"]) == 1 && HasInspectionSetting(mCode);
        }

        public static void InsertMonitor(string mCode, string reason, string empCode)
        {
            MonitorDb.Execute(MonitorDb.QaConnectionName,
                @"INSERT INTO info_mcode_monitor (M_CODE, ACTIVE, CYCLE_NO, REASON, ACTIVE_DATE, ACTIVE_BY)
                  VALUES (@mcode, 1, 1, @reason, NOW(), @emp)",
                MonitorDb.P("@mcode", mCode.Trim()),
                MonitorDb.P("@reason", NullIfEmpty(reason)),
                MonitorDb.P("@emp", empCode));
        }

        /// <summary>เปิด Monitor ใหม่ : ขึ้นรอบใหม่ (CYCLE_NO + 1) แล้วนับ Good ใหม่จาก 0</summary>
        public static bool ActivateMonitor(int id, string reason, string empCode)
        {
            return MonitorDb.Execute(MonitorDb.QaConnectionName,
                @"UPDATE info_mcode_monitor
                     SET ACTIVE = 1, CYCLE_NO = CYCLE_NO + 1,
                         REASON = COALESCE(@reason, REASON),
                         ACTIVE_DATE = NOW(), ACTIVE_BY = @emp,
                         INACTIVE_DATE = NULL, INACTIVE_BY = NULL, INACTIVE_REASON = NULL
                   WHERE ID = @id AND ACTIVE = 0",
                MonitorDb.P("@id", id),
                MonitorDb.P("@reason", NullIfEmpty(reason)),
                MonitorDb.P("@emp", empCode)) > 0;
        }

        /// <summary>แก้เหตุผล (หน้า Edit ค่าการตรวจของ Monitor)</summary>
        public static void UpdateMonitorReason(string mCode, string reason)
        {
            MonitorDb.Execute(MonitorDb.QaConnectionName,
                "UPDATE info_mcode_monitor SET REASON = @reason WHERE M_CODE = @mcode",
                MonitorDb.P("@mcode", mCode.Trim()),
                MonitorDb.P("@reason", NullIfEmpty(reason)));
        }

        public static bool DeactivateMonitor(int id, string empCode, string reason)
        {
            return MonitorDb.Execute(MonitorDb.QaConnectionName,
                @"UPDATE info_mcode_monitor
                     SET ACTIVE = 0, INACTIVE_DATE = NOW(), INACTIVE_BY = @emp, INACTIVE_REASON = @reason
                   WHERE ID = @id AND ACTIVE = 1",
                MonitorDb.P("@id", id),
                MonitorDb.P("@emp", empCode),
                MonitorDb.P("@reason", NullIfEmpty(reason))) > 0;
        }

        // ---------------- ผลการนับ ----------------

        /// <summary>หัวใบ + สถานะทุกขั้น ใช้ตัดสินว่าใบครบหรือยัง (ชื่อคอลัมน์ตรงกับ B08Export.IsComplete)</summary>
        public static DataRow SearchReportForCount(string reportNo)
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                @"SELECT r.Report_No, TRIM(r.M_Code) AS M_CODE, r.Report_Type, r.Invoice_No,
                         s.Keep_Data, s.Receive_WH, s.Packing_Check, s.Regular_Check, s.Inspection_Data_Check,
                         s.Function_Check, s.Dimension_Check, s.Appearance_Check
                  FROM db_receive_mat r
                  JOIN db_report_status s ON s.Report_No = r.Report_No
                  WHERE r.Report_No = @report",
                MonitorDb.P("@report", reportNo));

            return table.Rows.Count > 0 ? table.Rows[0] : null;
        }

        /// <summary>ใบ Monitor (ไม่ใช่ Replacement) ที่ยังไม่มีผลบันทึก เรียงตามเลขใบ</summary>
        public static List<string> SearchUncountedMonitorReports()
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                @"SELECT r.Report_No
                  FROM db_receive_mat r
                  JOIN info_mcode_monitor m ON m.M_CODE = TRIM(r.M_Code)
                  LEFT JOIN db_mcode_monitor_result x ON x.REPORT_NO = r.Report_No
                  WHERE r.Report_Type = 2
                    AND r.Invoice_No <> 'Replacement'
                    AND x.ID IS NULL
                  ORDER BY r.Report_No");

            var result = new List<string>();
            foreach (DataRow row in table.Rows)
            {
                result.Add(Convert.ToString(row["Report_No"]));
            }

            return result;
        }

        /// <summary>จำนวน Good ติดกันล่าสุดของรอบนี้ (นับหลัง NG ตัวล่าสุด)</summary>
        public static int CountConsecutiveGood(string mCode, int cycleNo)
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                @"SELECT COUNT(*) AS CNT
                  FROM db_mcode_monitor_result
                  WHERE M_CODE = @mcode AND CYCLE_NO = @cycle AND RESULT = 'GOOD'
                    AND ID > COALESCE((SELECT MAX(n.ID) FROM db_mcode_monitor_result n
                                        WHERE n.M_CODE = @mcode AND n.CYCLE_NO = @cycle AND n.RESULT = 'NG'), 0)",
                MonitorDb.P("@mcode", mCode),
                MonitorDb.P("@cycle", cycleNo));

            return Convert.ToInt32(table.Rows[0]["CNT"]);
        }

        /// <summary>จำนวนใบ NG ในรอบนี้ (มีแม้ใบเดียว = Monitor รอบนี้ NG)</summary>
        public static int CountNg(string mCode, int cycleNo)
        {
            DataTable table = MonitorDb.Query(MonitorDb.QaConnectionName,
                @"SELECT COUNT(*) AS CNT
                  FROM db_mcode_monitor_result
                  WHERE M_CODE = @mcode AND CYCLE_NO = @cycle AND RESULT = 'NG'",
                MonitorDb.P("@mcode", mCode),
                MonitorDb.P("@cycle", cycleNo));

            return Convert.ToInt32(table.Rows[0]["CNT"]);
        }

        /// <summary>
        /// บันทึกผล 1 ใบ และปิด Monitor อัตโนมัติเมื่อ Good ครบ (ทำใน transaction เดียว)
        /// คืน false ถ้าใบนี้มีผลอยู่แล้ว (REPORT_NO ซ้ำ)
        /// </summary>
        public static bool InsertResult(string reportNo, string mCode, int monitorId, int cycleNo, string result, int seq,
                                        string ngProcess, bool autoInactive, string autoInactiveReason)
        {
            using (var connection = new MySqlConnection(MonitorDb.Connection(MonitorDb.QaConnectionName)))
            {
                connection.Open();
                using (MySqlTransaction transaction = connection.BeginTransaction())
                {
                    int inserted;
                    using (var insert = new MySqlCommand(
                        @"INSERT IGNORE INTO db_mcode_monitor_result (REPORT_NO, M_CODE, CYCLE_NO, RESULT, SEQ, NG_PROCESS, RESULT_DATE)
                          VALUES (@report, @mcode, @cycle, @result, @seq, @ng, NOW())", connection, transaction))
                    {
                        insert.Parameters.Add(MonitorDb.P("@report", reportNo));
                        insert.Parameters.Add(MonitorDb.P("@mcode", mCode));
                        insert.Parameters.Add(MonitorDb.P("@cycle", cycleNo));
                        insert.Parameters.Add(MonitorDb.P("@result", result));
                        insert.Parameters.Add(MonitorDb.P("@seq", seq));
                        insert.Parameters.Add(MonitorDb.P("@ng", NullIfEmpty(ngProcess)));
                        inserted = insert.ExecuteNonQuery();
                    }

                    if (inserted == 0)
                    {
                        transaction.Rollback();
                        return false;
                    }

                    if (autoInactive)
                    {
                        using (var update = new MySqlCommand(
                            @"UPDATE info_mcode_monitor
                                 SET ACTIVE = 0, INACTIVE_DATE = NOW(), INACTIVE_BY = @by, INACTIVE_REASON = @reason
                               WHERE ID = @id AND ACTIVE = 1 AND CYCLE_NO = @cycle", connection, transaction))
                        {
                            update.Parameters.Add(MonitorDb.P("@by", AutoInactiveBy));
                            update.Parameters.Add(MonitorDb.P("@reason", autoInactiveReason));
                            update.Parameters.Add(MonitorDb.P("@id", monitorId));
                            update.Parameters.Add(MonitorDb.P("@cycle", cycleNo));
                            update.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                    return true;
                }
            }
        }

        /// <summary>ผลทุกใบในรอบนี้ ใช้แสดงใน Modal หน้า Home</summary>
        public static DataTable SearchResultsOfCycle(string mCode, int cycleNo)
        {
            return MonitorDb.Query(MonitorDb.QaConnectionName,
                @"SELECT x.REPORT_NO AS `Report No`,
                         r.Receive_Date AS `Receive Date`,
                         r.Invoice_No AS `Invoice No`,
                         x.RESULT AS `Result`,
                         x.SEQ AS `Good Streak`,
                         x.NG_PROCESS AS `NG Process`,
                         x.RESULT_DATE AS `Completed Date`
                  FROM db_mcode_monitor_result x
                  LEFT JOIN db_receive_mat r ON r.Report_No = x.REPORT_NO
                  WHERE x.M_CODE = @mcode AND x.CYCLE_NO = @cycle
                  ORDER BY x.ID",
                MonitorDb.P("@mcode", mCode),
                MonitorDb.P("@cycle", cycleNo));
        }

        private static object NullIfEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
