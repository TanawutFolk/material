using RawMat.Controllers;
using RawMat.Property;
using RawMat.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.Setting
{
    /// <summary>
    /// Export ค่าตั้ง Inspection ของ M-CODE ที่โชว์อยู่ในตารางหน้า Inspection Setting ครบทุกรายละเอียดที่หน้า Revise มี
    ///   Summary          : 1 แถว = 1 M-CODE (เช็คขั้นไหนบ้าง + วิธีสุ่มตัวอย่างของแต่ละขั้น + จำนวนจุดวัด)
    ///   Regular Points   : 1 แถว = 1 จุดวัด
    ///   Function Points  : 1 แถว = 1 จุดวัด
    ///   Function Methods : 1 แถว = 1 ข้อวิธีทดสอบ
    ///   Dimension Points : 1 แถว = 1 จุดวัด
    /// จำนวนจุดวัดต่อ M-CODE ไม่เท่ากัน (1 - 30 จุด) จึงแยก sheet ไม่ยัดรวมไว้แถวเดียว ใช้ปุ่มกรอง M Code ใน Excel ดูทีละตัว
    /// ขั้นที่ปิดไว้ (No) ไม่แสดงรายละเอียด ตรงกับหน้า Revise เพราะ DB ยังเก็บค่าเก่าของขั้นที่ปิดไปแล้วไว้ได้
    /// </summary>
    internal static class InspectionSettingExport
    {
        private const string CheckText = "Check";

        // CHECK_KIND จาก SettingSQL.SearchInspectionPointExport
        private const string KindRegular = "Regular";
        private const string KindFunction = "Function";
        private const string KindDimension = "Dimension";

        // ชื่อใน info_sampling_type ตัวเดียวกับที่หน้า Revise (frmMCodeInspectionSetting) ใช้ตัดสินหน่วยของ Qty
        private const string SamplingAll = "All";
        private const string SamplingFix = "Fix";
        private const string SamplingTable = "Sampling Table";
        private const string SamplingPerCavity = "Pc/Cavity";
        private const string SamplingPercent = "% Lot Size Receive";

        // prefix คอลัมน์จาก SettingSQL.SearchInspectionSettingExport เรียงตามแท็บในหน้า Revise
        private static readonly string[] SamplingPrefixes = { "REG", "FUNC", "DIM", "APP" };

        private static readonly string[] SamplingHeaders = { "Check", "Inspection Type", "Qty", "Normal/Reduce", "S1-III" };

        public static void Export(IEnumerable<string> mCodes, IWin32Window owner)
        {
            List<string> codes = (mCodes ?? Enumerable.Empty<string>())
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Select(code => code.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (codes.Count == 0)
            {
                MessageBox.Show(owner, "ไม่มีข้อมูลในตารางให้ Export", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<ExcelSheetData> sheets;
            Cursor previousCursor = Cursor.Current;

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                sheets = BuildSheets(codes);
            }
            finally
            {
                Cursor.Current = previousCursor;
            }

            // null = ดึงข้อมูลไม่สำเร็จ Controller แจ้ง error ไปแล้ว
            if (sheets == null)
            {
                return;
            }

            GridExcelExporter.Export(sheets, "Inspection Setting Detail", owner);
        }

        /// <summary>ดึงข้อมูลจาก DB แล้วจัดเป็น 5 sheet คืน null ถ้าดึงไม่สำเร็จ</summary>
        internal static List<ExcelSheetData> BuildSheets(IList<string> mCodes)
        {
            var controller = new SettingControllers();
            var filter = new SettingProperty { Export_M_CODE_List = mCodes.ToList() };

            DataTable summary = controller.SearchInspectionSettingExport(filter);
            if (summary == null) { return null; }

            DataTable points = controller.SearchInspectionPointExport(filter);
            if (points == null) { return null; }

            DataTable methods = controller.SearchFunctionCheckMethodExport(filter);
            if (methods == null) { return null; }

            List<DataRow> pointRows = points.Rows.Cast<DataRow>().ToList();
            List<DataRow> regularPoints = pointRows.Where(row => Text(row, "CHECK_KIND") == KindRegular).ToList();
            List<DataRow> functionPoints = pointRows.Where(row => Text(row, "CHECK_KIND") == KindFunction).ToList();
            List<DataRow> dimensionPoints = pointRows.Where(row => Text(row, "CHECK_KIND") == KindDimension).ToList();
            List<DataRow> methodRows = methods.Rows.Cast<DataRow>().ToList();

            return new List<ExcelSheetData>
            {
                BuildSummary(summary, CountByMCode(regularPoints), CountByMCode(functionPoints),
                             CountByMCode(methodRows), CountByMCode(dimensionPoints)),
                BuildPoints("Regular Points", regularPoints, true),
                BuildPoints("Function Points", functionPoints, false),
                BuildMethods(methodRows),
                BuildPoints("Dimension Points", dimensionPoints, true)
            };
        }

        private static ExcelSheetData BuildSummary(DataTable summary,
            Dictionary<string, int> regularPointCount, Dictionary<string, int> functionPointCount,
            Dictionary<string, int> functionMethodCount, Dictionary<string, int> dimensionPointCount)
        {
            var headers = new List<string> { "M Code", "Status", "Keep Data", "Packing Check", "Q'ty Cavity", "Cavity Name" };
            headers.AddRange(SamplingHeaders); headers.Add("Points");                       // Regular
            headers.AddRange(SamplingHeaders); headers.Add("Points"); headers.Add("Test Methods"); // Function
            headers.AddRange(SamplingHeaders); headers.Add("Points");                       // Dimension
            headers.AddRange(SamplingHeaders);                                              // Appearance

            var sheet = new ExcelSheetData("Summary", headers.ToArray()) { AutoFilter = true };
            sheet.AddGroup("M-CODE", 6);
            sheet.AddGroup("Regular Check", SamplingHeaders.Length + 1);
            sheet.AddGroup("Function Check", SamplingHeaders.Length + 2);
            sheet.AddGroup("Dimension Check", SamplingHeaders.Length + 1);
            sheet.AddGroup("Appearance Check", SamplingHeaders.Length);

            // ทุกคอลัมน์ยกเว้น M Code (B ถึงคอลัมน์สุดท้าย) จัดกึ่งกลาง
            for (int column = 1; column < headers.Count; column++)
            {
                sheet.CenteredColumns.Add(column);
            }

            foreach (DataRow row in summary.Rows)
            {
                string mCode = Text(row, "M_CODE");

                var cells = new List<object>
                {
                    mCode,
                    Text(row, "STATUS_TEXT"),
                    Text(row, "KEEP_DATA_TEXT"),
                    Text(row, "PACKING_TEXT"),
                    // จำนวน/ชื่อ Cavity หน้า Revise ใช้ชุดเดียวกันทุกแท็บ เอาค่าแรกที่ไม่ว่างแบบเดียวกับหน้านั้น
                    FirstCavityValue(row, "CAVITY_QTY"),
                    FirstCavityValue(row, "CAVITY_NAME")
                };

                bool regular = AddSampling(cells, row, "REG");
                cells.Add(Count(regular, regularPointCount, mCode));

                bool function = AddSampling(cells, row, "FUNC");
                cells.Add(Count(function, functionPointCount, mCode));
                cells.Add(Count(function, functionMethodCount, mCode));

                bool dimension = AddSampling(cells, row, "DIM");
                cells.Add(Count(dimension, dimensionPointCount, mCode));

                AddSampling(cells, row, "APP");

                sheet.Rows.Add(cells.ToArray());
            }

            return sheet;
        }

        /// <summary>เติม 5 ช่องของขั้นนี้ คืน true ถ้าขั้นนี้เปิดเช็คอยู่</summary>
        private static bool AddSampling(List<object> cells, DataRow row, string prefix)
        {
            bool enabled = Text(row, prefix + "_CHECK") == CheckText;
            cells.Add(enabled ? CheckText : "No");

            if (!enabled)
            {
                cells.AddRange(new object[SamplingHeaders.Length - 1]);
                return false;
            }

            string samplingType = Text(row, prefix + "_SAMPLING_TYPE");
            // Normal/Reduce กับ S1-III ใช้เฉพาะ Sampling Table หน้า Revise ปิดสองช่องนี้ถ้าเป็นแบบอื่น
            bool isSamplingTable = samplingType == SamplingTable;

            cells.Add(NullIfEmpty(samplingType));
            cells.Add(QtyText(samplingType, row[prefix + "_SAMPLING_QTY"]));
            cells.Add(isSamplingTable ? NullIfEmpty(Text(row, prefix + "_STRICTNESS_TYPE")) : null);
            cells.Add(isSamplingTable ? NullIfEmpty(Text(row, prefix + "_STRICTNESS_LEVEL")) : null);

            return true;
        }

        /// <summary>
        /// เลขช่อง Qty หมายความคนละอย่างตาม Inspection Type เขียนพร้อมหน่วยแบบที่หน้า Revise โชว์
        /// ไม่งั้นคนอ่านแยกไม่ออกว่าเป็นจำนวนชิ้น จำนวนต่อ cavity หรือเปอร์เซ็นต์
        /// </summary>
        private static string QtyText(string samplingType, object rawQty)
        {
            int qty = int.TryParse(Convert.ToString(rawQty, CultureInfo.InvariantCulture), out int value) ? value : 0;
            string pieces = qty == 1 ? "Pc." : "Pcs.";

            switch (samplingType)
            {
                case SamplingAll:
                    return "ตรวจทุกชิ้น";
                case SamplingFix:
                    return $"{qty} Pcs";
                case SamplingPerCavity:
                    return qty == 0 ? "ไม่มี Cavity" : $"{qty} {pieces} / Cavity";
                case SamplingTable:
                    // ค่านี้เป็นขั้นต่ำต่อ cavity ผลจริงไปชนกับตาราง AQL อีกชั้น
                    return qty == 0 ? "ไม่มี Cavity" : $"Cavity ≥ {qty} {pieces}";
                case SamplingPercent:
                    return $"{qty} % ของ Lot";
                default:
                    return null;   // N/A = ยังไม่ได้ตั้งค่า
            }
        }

        private static ExcelSheetData BuildPoints(string name, List<DataRow> rows, bool hasJudge)
        {
            var headers = new List<string> { "M Code", "Order", "Equipment", "Point Name", "Min", "Max", "Unit" };
            if (hasJudge)
            {
                headers.Add("Judge");
            }

            var sheet = new ExcelSheetData(name, headers.ToArray()) { AutoFilter = true };

            foreach (DataRow row in rows)
            {
                object min = Value(row, "CRITERIA_MIN");
                object max = Value(row, "CRITERIA_MAX");

                // จุดแบบ Pass/Fail เก็บ Min/Max เป็น 1/1 ไว้เฉยๆ ไม่ใช่เกณฑ์จริง ไม่เขียนออกไปให้เข้าใจผิด
                bool passFail = hasJudge && PointJudgeType.IsPassFail(Value(row, "JUDGE_TYPE"), min, max);

                var cells = new List<object>
                {
                    Text(row, "M_CODE"),
                    Value(row, "POINT_ORDER"),
                    NullIfEmpty(Text(row, "EQUIPMENT_NAME")),
                    NullIfEmpty(Text(row, "POINT_NAME")),
                    passFail ? null : min,
                    passFail ? null : max,
                    NullIfEmpty(Text(row, "UNIT"))
                };

                if (hasJudge)
                {
                    cells.Add(NullIfEmpty(Text(row, "JUDGE_TYPE_NAME")));
                }

                sheet.Rows.Add(cells.ToArray());
            }

            return sheet;
        }

        private static ExcelSheetData BuildMethods(List<DataRow> rows)
        {
            var sheet = new ExcelSheetData("Function Methods", "M Code", "Order", "Test Method") { AutoFilter = true };

            foreach (DataRow row in rows)
            {
                sheet.Rows.Add(new[]
                {
                    Text(row, "M_CODE"),
                    Value(row, "CHECK_ORDER"),
                    NullIfEmpty(Text(row, "CHECK_DETAIL"))
                });
            }

            return sheet;
        }

        private static Dictionary<string, int> CountByMCode(IEnumerable<DataRow> rows)
        {
            return rows
                .GroupBy(row => Text(row, "M_CODE"), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>ขั้นที่ปิดไว้เว้นว่าง ขั้นที่เปิดอยู่ใส่จำนวน (0 ก็ใส่ จะได้เห็นว่ายังไม่ได้ตั้งจุดวัด)</summary>
        private static object Count(bool enabled, Dictionary<string, int> counts, string mCode)
        {
            if (!enabled)
            {
                return null;
            }

            return counts.TryGetValue(mCode, out int count) ? count : 0;
        }

        private static object FirstCavityValue(DataRow row, string suffix)
        {
            foreach (string prefix in SamplingPrefixes)
            {
                object value = Value(row, $"{prefix}_{suffix}");
                string text = Convert.ToString(value, CultureInfo.InvariantCulture)?.Trim();

                if (!string.IsNullOrEmpty(text) && text != "0" && text != "-")
                {
                    return value is string ? text : value;
                }
            }

            return null;
        }

        private static object Value(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            {
                return null;
            }

            return row[column];
        }

        private static string Text(DataRow row, string column)
        {
            return Convert.ToString(Value(row, column), CultureInfo.InvariantCulture)?.Trim() ?? string.Empty;
        }

        private static string NullIfEmpty(string text)
        {
            return string.IsNullOrEmpty(text) ? null : text;
        }
    }
}
