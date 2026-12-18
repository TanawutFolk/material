using RawMat.Services;
using RawMat.ViewsMaterial.ReceiveWH;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;

namespace RawMat.Utilities
{
    /// <summary>
    /// นับผลใบ Monitor (Report_Type 2) ของ Mcode Monitor
    ///
    /// นับเมื่อใบ "ตรวจครบ" ตามกฎเดียวกับการสร้าง B08 อัตโนมัติ (B08Export.IsComplete)
    ///   มีขั้นไหนเป็น 0 (NG) → NG , ไม่มี → GOOD
    ///   ใบที่ยัง Pending (6) ยังไม่นับ รอ Admin ตัดสินก่อน
    /// ใบ Replacement ไม่นับ
    /// GOOD ครบ GoodTarget ครั้ง (รอบนี้ยังไม่เคย NG) → ปิด Monitor ของ M-Code นั้นอัตโนมัติ
    /// เจอ NG แม้ใบเดียว (ตกลงกับผู้ใช้ 2026-12-17) → Monitor รอบนี้ = NG
    ///   ทุกหน้าขึ้น "NG" ไม่ขึ้น Good n/3 อีก , ใบ GOOD หลังจากนั้นไม่นับต่อ (SEQ = 0) และไม่ปิดเอง
    ///   (ต้องเพิ่ม M-Code เข้า ZZ5 หรือปิดเองที่หน้า Setting)
    /// </summary>
    internal static class MonitorCounter
    {
        public const int GoodTarget = 3;

        private static readonly KeyValuePair<string, string>[] Steps =
        {
            new KeyValuePair<string, string>("Packing_Check", "Packing"),
            new KeyValuePair<string, string>("Regular_Check", "Regular"),
            new KeyValuePair<string, string>("Inspection_Data_Check", "Inspection Data"),
            new KeyValuePair<string, string>("Function_Check", "Function"),
            new KeyValuePair<string, string>("Dimension_Check", "Dimension"),
            new KeyValuePair<string, string>("Appearance_Check", "Appearance"),
        };

        /// <summary>เรียกหลังบันทึกผลทุกขั้น (ผ่าน B08Export.TryAutoExport) : พังก็ไม่ขวางงานตรวจ หน้า Home จะนับซ้ำให้ภายหลัง</summary>
        public static void TryRecord(string reportNo)
        {
            if (string.IsNullOrWhiteSpace(reportNo))
            {
                return;
            }

            try
            {
                Record(reportNo);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("MonitorCounter.TryRecord " + reportNo + " : " + ex.Message);
            }
        }

        /// <summary>
        /// ตามเก็บใบ Monitor ที่ครบแล้วแต่ยังไม่ได้นับ (เช่น ขั้นสุดท้ายไม่ได้ผ่านหน้าที่เรียก TryRecord หรือตอนนั้นต่อฐานไม่ได้)
        /// เรียกตอนโหลดหน้า Home , คืนจำนวนใบที่นับเพิ่ม
        /// </summary>
        public static int RecordPending()
        {
            int recorded = 0;
            foreach (string reportNo in MonitorServices.SearchUncountedMonitorReports())
            {
                if (Record(reportNo))
                {
                    recorded++;
                }
            }

            return recorded;
        }

        /// <summary>คืน true เมื่อบันทึกผลใบนี้ได้ในครั้งนี้</summary>
        private static bool Record(string reportNo)
        {
            DataRow report = MonitorServices.SearchReportForCount(reportNo);
            if (report == null
                || Text(report, "Report_Type") != "2"
                || Text(report, "Invoice_No").Equals("Replacement", StringComparison.OrdinalIgnoreCase)
                || !B08Export.IsComplete(report))
            {
                return false;
            }

            string mCode = Text(report, "M_CODE");
            DataRow monitor = MonitorServices.SearchMonitor(mCode);
            if (monitor == null)
            {
                return false;
            }

            int monitorId = Convert.ToInt32(monitor["ID"]);
            int cycleNo = Convert.ToInt32(monitor["CYCLE_NO"]);
            bool active = Convert.ToInt32(monitor["ACTIVE"]) == 1;

            List<string> ngSteps = Steps.Where(step => Text(report, step.Key) == "0")
                                        .Select(step => step.Value)
                                        .ToList();
            bool isNg = ngSteps.Count > 0;

            // รอบนี้เคย NG แล้ว = Monitor รอบนี้ NG : ไม่นับ Good ต่อ และไม่ปิดเอง
            bool cycleNg = isNg || MonitorServices.CountNg(mCode, cycleNo) > 0;
            int seq = cycleNg ? 0 : MonitorServices.CountConsecutiveGood(mCode, cycleNo) + 1;
            bool autoInactive = !cycleNg && active && seq >= GoodTarget;

            return MonitorServices.InsertResult(
                reportNo,
                mCode,
                monitorId,
                cycleNo,
                isNg ? MonitorServices.ResultNg : MonitorServices.ResultGood,
                seq,
                string.Join(", ", ngSteps),
                autoInactive,
                $"Good {GoodTarget} ครั้งติดกัน (ใบล่าสุด {reportNo})");
        }

        /// <summary>
        /// ข้อความในคอลัมน์ Monitor หน้า Home
        /// ngBefore = รอบนี้มีใบ NG ก่อนใบนี้แล้ว → ใบ GOOD หลังจากนั้นก็ขึ้น NG (Monitor รอบนี้ NG ไปแล้ว)
        /// </summary>
        public static string DisplayText(string reportType, string invoiceNo, string result, string seq, bool ngBefore = false)
        {
            if (reportType != "2")
            {
                return string.Empty;
            }

            if (string.Equals(invoiceNo, "Replacement", StringComparison.OrdinalIgnoreCase))
            {
                return "Replacement (ไม่นับ)";
            }

            if (result == MonitorServices.ResultNg || (result == MonitorServices.ResultGood && ngBefore))
            {
                return "NG";
            }

            if (result == MonitorServices.ResultGood)
            {
                int.TryParse(seq, out int goodCount);
                return $"Good {Math.Min(goodCount, GoodTarget)}/{GoodTarget}";
            }

            return "รอผล";
        }

        private static string Text(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            {
                return string.Empty;
            }

            return Convert.ToString(row[column]).Trim();
        }
    }
}
