using RawMat.Controllers;
using RawMat.Property;
using System;
using System.Configuration;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.ReceiveWH
{
    /// <summary>
    /// สร้างไฟล์ FM-QA-B08-F Receiving Inspection Check Sheet ของ 1 Report No.
    ///   อัตโนมัติ : ทุกหน้าที่บันทึกผลเรียก TryAutoExport หลังบันทึกสำเร็จ ถ้าทุกขั้นที่ใบนี้ต้องทำจบแล้วจึงสร้าง
    ///               ขั้นไหนจบทีหลังสุดก็เป็นคนสร้าง (Function / Dimension / Appearance ทำพร้อมกันได้ จึงผูกกับหน้าใดหน้าหนึ่งไม่ได้)
    ///   กดเอง    : ปุ่ม B08 หน้า Home (Admin) สร้างใหม่ทับไฟล์เดิมได้ทุกเมื่อ
    /// ไฟล์อยู่ที่ App.config B08ReportPath\ปีที่รับเข้า\ReportNo_MCODE.xlsx
    /// </summary>
    internal static class B08Export
    {
        public const string PathKey = "B08ReportPath";

        // ExportExcellB08 เก็บ sheet ที่กำลังวาดไว้ใน field static วาดพร้อมกัน 2 ใบในโปรแกรมเดียวไม่ได้
        private static readonly object ExportLock = new object();

        // สถานะที่ถือว่าขั้นนั้นจบแล้ว : 0 NG ที่ Admin ตัดสินแล้ว , 1 OK , 3 ข้าม , 4 รอ Approve (Regular) , 9 ตรวจครบ (Appearance)
        // 6 Pending ยังไม่จบ เพราะยังรอ Admin ตัดสิน
        private static readonly string[] DoneStatuses = { "0", "1", "3", "4", "9" };

        private static readonly string[] InspectionColumns =
        {
            "Packing_Check", "Regular_Check", "Inspection_Data_Check", "Function_Check", "Dimension_Check", "Appearance_Check"
        };

        public static string ConfiguredFolder
        {
            get { return (ConfigurationManager.AppSettings[PathKey] ?? string.Empty).Trim(); }
        }

        public static bool IsConfigured
        {
            get { return ConfiguredFolder.Length > 0; }
        }

        public static string NotConfiguredMessage
        {
            get { return $"ยังไม่ได้ตั้งที่เก็บไฟล์ FM-QA-B08 (key {PathKey} ใน App.config)"; }
        }

        /// <summary>ทุกขั้นที่ใบนี้ต้องทำจบแล้ว : รับเข้า WH แล้ว และทุกคอลัมน์ตรวจเป็นสถานะจบ (ดู DoneStatuses)</summary>
        public static bool IsComplete(DataRow header)
        {
            if (header == null)
            {
                return false;
            }

            string keepData = Text(header, "Keep_Data");
            if ((keepData != "1" && keepData != "3") || Text(header, "Receive_WH") != "1")
            {
                return false;
            }

            return InspectionColumns.All(column => DoneStatuses.Contains(Text(header, column)));
        }

        public static bool IsComplete(QAdataControllers conQA, string reportNo)
        {
            DataTable header = conQA.B08Header(new QAdataProperty { Report_No = reportNo });
            return header.Rows.Count > 0 && IsComplete(header.Rows[0]);
        }

        // ---------- ขั้นไหนที่ใบนี้ต้องตรวจ : ยึดสถานะในใบ ไม่ใช่ Setting ปัจจุบัน ----------
        // ตอนออกใบ (Issue Check Sheet / Replacement) ตัดสินจาก Setting ไว้แล้ว : ต้องตรวจ = ว่าง , ไม่ต้อง = 3
        // Setting อาจถูกแก้หลังออกใบ ถ้ายังอ่าน *_Need ใบจะค้างหรือข้ามขั้นผิดไปจากตอนออกใบ
        // ช่องว่างในใบที่ปิดไปแล้ว (รับเข้า WH / ยกเลิก) อาจเป็นข้อมูลเก่า จึงถอยไปใช้ *_Need แบบเดิม
        // ต้องตรงกับ OpenReportCondition ใน QAdataSQL

        /// <summary>แถวสถานะของใบ (B08Header) : null ถ้าหาไม่เจอ ให้ผู้เรียกถอยไปใช้ *_Need แบบเดิม</summary>
        public static DataRow LoadReportHeader(QAdataControllers conQA, string reportNo)
        {
            if (conQA == null || string.IsNullOrWhiteSpace(reportNo))
            {
                return null;
            }

            DataTable header = conQA.B08Header(new QAdataProperty { Report_No = reportNo });
            return header != null && header.Rows.Count > 0 ? header.Rows[0] : null;
        }

        /// <summary>ใบยังเปิดอยู่ : ยังไม่รับเข้า WH (1) และไม่ถูกยกเลิก (5)</summary>
        public static bool IsOpenReport(DataRow header)
        {
            string receiveWh = Text(header, "Receive_WH");
            return receiveWh != "1" && receiveWh != "5" && Text(header, "Keep_Data") != "5";
        }

        /// <summary>
        /// ใบนี้ต้องตรวจขั้นนี้ไหม : 3 = ข้าม , มีสถานะอื่น = ต้องตรวจ (ตรวจแล้วหรือกำลังตรวจ)
        /// ว่าง = ใบที่เปิดอยู่ถือว่าต้องตรวจตามตอนออกใบ , ใบที่ปิดแล้วใช้ *_Need
        /// </summary>
        public static bool StepNeeded(DataRow header, string statusColumn, string needColumn)
        {
            string status = Text(header, statusColumn);

            if (status == "3")
            {
                return false;
            }

            if (status.Length > 0)
            {
                return true;
            }

            return IsOpenReport(header) || Text(header, needColumn) == "1";
        }

        /// <summary>สถานะของขั้นในใบ ("" = ยังไม่ได้ตั้ง)</summary>
        public static string StepStatus(DataRow header, string statusColumn)
        {
            return Text(header, statusColumn);
        }

        public static string BuildFilePath(QAdataProperty dataItem)
        {
            int year = DateTime.TryParse(dataItem.Receive_Date, out DateTime receiveDate) ? receiveDate.Year : DateTime.Now.Year;
            string fileName = SanitizeFileName($"{dataItem.Report_No}_{dataItem.M_CODE}") + ".xlsx";

            return Path.Combine(ConfiguredFolder, year.ToString(), fileName);
        }

        /// <summary>สร้างไฟล์ทับของเดิม คืน path ของไฟล์ (โยน exception ถ้าไม่สำเร็จ ให้ผู้เรียกแจ้งผู้ใช้)</summary>
        public static string Export(string reportNo)
        {
            if (!IsConfigured)
            {
                throw new InvalidOperationException(NotConfiguredMessage);
            }

            lock (ExportLock)
            {
                QAdataControllers conQA = new QAdataControllers();
                QAdataProperty dataItem = new QAdataProperty { Report_No = reportNo };

                // Build เติม M_CODE , Receive_Date และข้อมูลหัวใบกลับเข้า dataItem
                B08CheckSheetContent content = B08ContentBuilder.Build(conQA, dataItem);

                if (string.IsNullOrWhiteSpace(dataItem.M_CODE))
                {
                    throw new InvalidOperationException($"ไม่พบข้อมูล Report No. {reportNo}");
                }

                try
                {
                    return ExportExcellB08.CreateCheckSheet(dataItem, content, BuildFilePath(dataItem));
                }
                finally
                {
                    // Range / Font / Borders ที่ระหว่างวาดไม่ได้ release ทีละตัว ยังจับ Excel ไว้จนกว่า GC จะเก็บ
                    // ไม่เก็บตรงนี้ EXCEL.exe จะค้างหลังสร้างทุกใบ (แบบเดียวกับ userControlPackingPrint)
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }
        }

        /// <summary>
        /// เรียกหลังบันทึกผลสำเร็จ : ใบยังตรวจไม่ครบก็ไม่ทำอะไร , ครบแล้วสร้างไฟล์ใน thread แยก
        /// Excel ใช้เวลาหลายวินาที ผู้ตรวจไปทำใบถัดไปได้เลย แจ้งเฉพาะตอนสร้างไม่สำเร็จ
        /// ยังไม่ได้ตั้ง B08ReportPath ก็ข้ามไปเงียบ ๆ (Admin เห็นข้อความตอนกดปุ่ม B08 หน้า Home)
        /// </summary>
        public static void TryAutoExport(Control owner, string reportNo)
        {
            // Mcode Monitor : ใบ Type 2 ที่ตรวจครบแล้วนับ Good / NG (ไม่เกี่ยวกับ B08 แต่ทุกหน้าที่บันทึกผลเรียกตรงนี้อยู่แล้ว)
            // ต้องอยู่ก่อนเช็ค IsConfigured : เครื่องที่ไม่ได้ตั้ง B08ReportPath ก็ยังต้องนับ
            RawMat.Utilities.MonitorCounter.TryRecord(reportNo);

            if (!IsConfigured || string.IsNullOrWhiteSpace(reportNo))
            {
                return;
            }

            bool complete;
            try
            {
                complete = IsComplete(new QAdataControllers(), reportNo);
            }
            catch (Exception)
            {
                return; // อ่านสถานะไม่ได้ ไม่ขวางงานตรวจ Admin สร้างเองที่หน้า Home ได้
            }

            if (!complete)
            {
                return;
            }

            // จับ form ไว้ก่อน หน้าตรวจจะถูกเปลี่ยนทิ้งทันทีหลังบันทึก
            Form form = owner?.FindForm() ?? Application.OpenForms.OfType<frmMain>().FirstOrDefault();

            Thread worker = new Thread(() =>
            {
                try
                {
                    Export(reportNo);
                }
                catch (Exception ex)
                {
                    Notify(form,
                        $"บันทึกผลเรียบร้อยแล้ว แต่สร้างไฟล์ FM-QA-B08 ของ {reportNo} ไม่สำเร็จ\n{ex.Message}\n\nAdmin สร้างใหม่ได้ที่ปุ่ม B08 หน้า Home");
                }
            });

            // Excel COM ต้องการ STA , ไม่ใช่ background thread เพื่อให้วาดจนเสร็จและปิด Excel เรียบร้อยแม้ผู้ใช้ปิดโปรแกรม
            worker.SetApartmentState(ApartmentState.STA);
            worker.IsBackground = false;
            worker.Name = "B08Export " + reportNo;
            worker.Start();
        }

        private static void Notify(Form form, string message)
        {
            if (form != null && !form.IsDisposed && form.IsHandleCreated)
            {
                form.BeginInvoke(new Action(() =>
                    MessageBox.Show(form, message, "FM-QA-B08", MessageBoxButtons.OK, MessageBoxIcon.Warning)));
                return;
            }

            MessageBox.Show(message, "FM-QA-B08", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private static string SanitizeFileName(string value)
        {
            string result = string.IsNullOrWhiteSpace(value) ? "B08" : value.Trim();

            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                result = result.Replace(invalid, '_');
            }

            return result;
        }

        private static string Text(DataRow row, string column)
        {
            if (row == null || !row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            {
                return string.Empty;
            }

            return row[column].ToString().Trim();
        }
    }
}
