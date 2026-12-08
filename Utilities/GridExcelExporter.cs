using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace RawMat.Utilities
{
    /// <summary>ข้อมูล 1 sheet ที่จะเขียนลงไฟล์ Export</summary>
    internal sealed class ExcelSheetData
    {
        public ExcelSheetData(string name, params string[] headers)
        {
            Name = name;
            Headers = headers ?? new string[0];
        }

        public string Name { get; }

        public string[] Headers { get; }

        /// <summary>
        /// ค่าแต่ละช่อง : null = ช่องว่าง
        /// คอลัมน์ที่ทุกค่าเป็นตัวเลข (int / short / decimal / double ...) เขียนเป็นตัวเลข เอาไปเรียงหรือคำนวณต่อได้
        /// คอลัมน์อื่นเขียนเป็น Text ทั้งหมด
        /// </summary>
        public List<object[]> Rows { get; } = new List<object[]>();

        /// <summary>แถบหัวกลุ่มเหนือหัวคอลัมน์ ไม่ใส่ก็ได้ ใส่ตามลำดับคอลัมน์ด้วย AddGroup</summary>
        public List<ExcelColumnGroup> Groups { get; } = new List<ExcelColumnGroup>();

        /// <summary>เปิดปุ่มกรองที่หัวคอลัมน์</summary>
        public bool AutoFilter { get; set; }

        /// <summary>คอลัมน์ที่จัดกึ่งกลาง (นับจาก 0) ทั้งหัวคอลัมน์และข้อมูล</summary>
        public HashSet<int> CenteredColumns { get; } = new HashSet<int>();

        public void AddGroup(string title, int columnCount)
        {
            ExcelColumnGroup last = Groups.LastOrDefault();
            int firstColumn = last == null ? 0 : last.FirstColumn + last.ColumnCount;

            Groups.Add(new ExcelColumnGroup(title, firstColumn, columnCount));
        }
    }

    internal sealed class ExcelColumnGroup
    {
        public ExcelColumnGroup(string title, int firstColumn, int columnCount)
        {
            Title = title;
            FirstColumn = firstColumn;
            ColumnCount = columnCount;
        }

        public string Title { get; }

        /// <summary>คอลัมน์แรกของกลุ่ม นับจาก 0</summary>
        public int FirstColumn { get; }

        public int ColumnCount { get; }
    }

    /// <summary>
    /// Export เป็นไฟล์ .xlsx
    ///   Export(grid ...)   : ตารางบนหน้าจอตามที่เห็น เรียงคอลัมน์ตามจอ ไม่เอาคอลัมน์ที่ซ่อน และคอลัมน์ปุ่ม (Action / Revise)
    ///                        แถวที่ได้คือผลค้นหาที่โชว์อยู่ตอนกดปุ่ม
    ///   Export(sheets ...) : หลาย sheet ในไฟล์เดียว ผู้เรียกเตรียมข้อมูลเอง (เช่น InspectionSettingExport)
    /// </summary>
    internal static class GridExcelExporter
    {
        private static readonly Color HeaderBackColor = Color.ForestGreen;
        private static readonly Color HeaderForeColor = Color.White;

        // แถบหัวกลุ่มวนสีตามลำดับ กลุ่มที่อยู่ติดกันจะได้แยกออกด้วยตา
        private static readonly Color[] GroupBackColors =
        {
            Color.DarkSlateGray, Color.SteelBlue, Color.DarkOrange, Color.SeaGreen, Color.MediumPurple
        };

        // คอลัมน์ข้อความยาว (เช่นวิธีทดสอบ) กว้างไม่เกินนี้ ส่วนที่เกินตัดขึ้นบรรทัดใหม่ในช่อง
        private const double MaxColumnWidth = 60;

        // AutoFit ไม่เผื่อที่ให้ปุ่มกรองบนหัวคอลัมน์ ถ้าไม่บวกเพิ่ม ปุ่มจะบังท้ายชื่อคอลัมน์
        private const double AutoFilterButtonWidth = 3;

        public static void Export(DataGridView grid, string name, IWin32Window owner)
        {
            List<DataGridViewColumn> columns = grid.Columns.Cast<DataGridViewColumn>()
                .Where(col => col.Visible && !(col is DataGridViewButtonColumn))
                .OrderBy(col => col.DisplayIndex)
                .ToList();

            var sheet = new ExcelSheetData(name, columns.Select(col => col.HeaderText).ToArray());

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow)
                {
                    continue;
                }

                // เอาค่าตามที่จอแสดง (FormattedValue) เป็นข้อความทั้งหมด ไฟล์จะได้หน้าตาเหมือนจอ
                sheet.Rows.Add(columns
                    .Select(col => (object)(Convert.ToString(row.Cells[col.Index].FormattedValue) ?? string.Empty))
                    .ToArray());
            }

            Export(new[] { sheet }, name, owner);
        }

        /// <summary>ถามที่เก็บไฟล์ แล้วเขียนทุก sheet ลงไฟล์เดียว</summary>
        public static void Export(IList<ExcelSheetData> sheets, string name, IWin32Window owner)
        {
            if (sheets == null || sheets.All(sheet => sheet.Headers.Length == 0 || sheet.Rows.Count == 0))
            {
                MessageBox.Show(owner, "ไม่มีข้อมูลในตารางให้ Export", "Export", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string filePath;
            using (var dialog = new SaveFileDialog
            {
                Title = "Export to Excel",
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = $"{name.Replace(' ', '_')}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK)
                {
                    return;
                }

                filePath = dialog.FileName;
            }

            if (!WriteWorkbook(filePath, sheets, owner))
            {
                return;
            }

            string result = sheets.Count == 1
                ? $"Export เรียบร้อย {sheets[0].Rows.Count} แถว\n{filePath}"
                : "Export เรียบร้อย\n"
                  + string.Join("\n", sheets.Select(sheet => $"   {sheet.Name} : {sheet.Rows.Count} แถว"))
                  + $"\n\n{filePath}";

            DialogResult open = MessageBox.Show(owner,
                $"{result}\n\nต้องการเปิดไฟล์เลยหรือไม่?",
                "Export", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

            if (open == DialogResult.Yes)
            {
                try
                {
                    Process.Start(filePath);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner, "เปิดไฟล์ไม่ได้ : " + ex.Message, "Export", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        /// <summary>เขียนไฟล์ทับของเดิม คืน false ถ้าไม่สำเร็จ (แจ้งผู้ใช้ไปแล้ว)</summary>
        internal static bool WriteWorkbook(string filePath, IList<ExcelSheetData> sheets, IWin32Window owner)
        {
            Excel.Application app = null;
            Excel.Workbooks books = null;
            Excel.Workbook book = null;
            Excel.Sheets worksheets = null;
            // COM ทุกตัวที่หยิบออกมาระหว่างทาง คืนทีเดียวตอนจบ
            var comObjects = new List<object>();
            Cursor previousCursor = Cursor.Current;

            try
            {
                Cursor.Current = Cursors.WaitCursor;

                try
                {
                    app = new Excel.Application();
                }
                catch (COMException)
                {
                    MessageBox.Show(owner, "เปิด Microsoft Excel ไม่ได้ เครื่องนี้อาจไม่ได้ติดตั้ง Excel", "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }

                app.Visible = false;
                app.DisplayAlerts = false;
                app.ScreenUpdating = false;

                books = app.Workbooks;
                book = books.Add();
                worksheets = book.Worksheets;

                for (int i = 0; i < sheets.Count; i++)
                {
                    Excel.Worksheet sheet;

                    if (i < worksheets.Count)
                    {
                        sheet = (Excel.Worksheet)worksheets[i + 1];
                    }
                    else
                    {
                        var last = (Excel.Worksheet)worksheets[worksheets.Count];
                        comObjects.Add(last);
                        sheet = (Excel.Worksheet)worksheets.Add(After: last);
                    }

                    comObjects.Add(sheet);
                    WriteSheet(sheet, sheets[i], comObjects);
                }

                // จำนวน sheet ตั้งต้นของ workbook ใหม่ขึ้นกับ Option ของ Excel แต่ละเครื่อง ลบส่วนที่เกินทิ้ง
                // (ไม่แก้ SheetsInNewWorkbook เพราะเป็นค่าที่ Excel จำไว้ให้ผู้ใช้)
                while (worksheets.Count > sheets.Count)
                {
                    var extra = (Excel.Worksheet)worksheets[worksheets.Count];
                    comObjects.Add(extra);
                    extra.Delete();
                }

                // เปิดไฟล์มาให้เจอ sheet แรก
                var first = (Excel.Worksheet)worksheets[1];
                comObjects.Add(first);
                first.Activate();

                book.SaveAs(filePath, Excel.XlFileFormat.xlOpenXMLWorkbook);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner,
                    "Export ไม่สำเร็จ : " + ex.Message + "\n(ถ้าไฟล์ชื่อนี้เปิดค้างอยู่ใน Excel ให้ปิดก่อนแล้วลองใหม่)",
                    "Export", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                // ต้องปิดและคืน COM ทุกตัว ไม่งั้น EXCEL.EXE ค้างอยู่เบื้องหลังและล็อกไฟล์ไว้
                try { book?.Close(false); } catch { }
                try { app?.Quit(); } catch { }

                for (int i = comObjects.Count - 1; i >= 0; i--)
                {
                    Release(comObjects[i]);
                }

                Release(worksheets);
                Release(book);
                Release(books);
                Release(app);

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                GC.WaitForPendingFinalizers();

                Cursor.Current = previousCursor;
            }
        }

        private static void WriteSheet(Excel.Worksheet sheet, ExcelSheetData data, List<object> comObjects)
        {
            sheet.Name = data.Name.Length > 31 ? data.Name.Substring(0, 31) : data.Name;

            int columnCount = Math.Max(1, data.Headers.Length);
            int headerRow = data.Groups.Count > 0 ? 2 : 1;   // แถวหัวคอลัมน์ นับแบบ Excel (เริ่มที่ 1)
            int lastRow = headerRow + data.Rows.Count;
            string lastColumn = ColumnLetter(columnCount);

            bool[] numericColumns = Enumerable.Range(0, columnCount)
                .Select(column => IsNumericColumn(data.Rows, column))
                .ToArray();

            // เขียนลง Excel ทีละช่องผ่าน COM ช้ามาก จึงเตรียมค่าทั้ง sheet ไว้ก่อนแล้วเขียนครั้งเดียว
            var values = new object[lastRow, columnCount];

            foreach (ExcelColumnGroup group in data.Groups)
            {
                values[0, group.FirstColumn] = group.Title;
            }

            for (int c = 0; c < data.Headers.Length; c++)
            {
                values[headerRow - 1, c] = data.Headers[c];
            }

            for (int r = 0; r < data.Rows.Count; r++)
            {
                object[] row = data.Rows[r];

                for (int c = 0; c < columnCount && c < row.Length; c++)
                {
                    values[headerRow + r, c] = ToCellValue(row[c], numericColumns[c]);
                }
            }

            Excel.Range all = Track(sheet.Range[$"A1:{lastColumn}{lastRow}"], comObjects);
            // ตั้งเป็น Text ก่อนใส่ค่า : รหัสพนักงาน / Serial ที่ขึ้นต้นด้วย 0 จะไม่หาย และค่าที่ขึ้นต้นด้วย = จะไม่กลายเป็นสูตร
            all.NumberFormat = "@";

            for (int c = 0; c < columnCount; c++)
            {
                if (!numericColumns[c])
                {
                    continue;
                }

                string letter = ColumnLetter(c + 1);
                Track(sheet.Range[$"{letter}{headerRow + 1}:{letter}{lastRow}"], comObjects).NumberFormat = "General";
            }

            all.Value2 = values;
            all.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;

            // คอลัมน์ที่ติดกันรวบเป็นช่วงเดียว จะได้สั่ง Excel ครั้งเดียวต่อช่วง
            foreach (var (firstColumn, lastColumnInRun) in ColumnRuns(data.CenteredColumns, columnCount))
            {
                Track(sheet.Range[$"{ColumnLetter(firstColumn + 1)}{headerRow}:{ColumnLetter(lastColumnInRun + 1)}{lastRow}"], comObjects)
                    .HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
            }

            Excel.Range header = Track(sheet.Range[$"A{headerRow}:{lastColumn}{headerRow}"], comObjects);
            header.Font.Bold = true;
            header.Font.Color = ColorTranslator.ToOle(HeaderForeColor);
            header.Interior.Color = ColorTranslator.ToOle(HeaderBackColor);

            for (int g = 0; g < data.Groups.Count; g++)
            {
                ExcelColumnGroup group = data.Groups[g];
                string from = ColumnLetter(group.FirstColumn + 1);
                string to = ColumnLetter(group.FirstColumn + group.ColumnCount);

                Excel.Range band = Track(sheet.Range[$"{from}1:{to}1"], comObjects);
                band.Merge();
                band.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
                band.Font.Bold = true;
                band.Font.Color = ColorTranslator.ToOle(Color.White);
                band.Interior.Color = ColorTranslator.ToOle(GroupBackColors[g % GroupBackColors.Length]);
            }

            bool autoFilter = data.AutoFilter && data.Rows.Count > 0;
            if (autoFilter)
            {
                Track(sheet.Range[$"A{headerRow}:{lastColumn}{lastRow}"], comObjects)
                    .AutoFilter(1, Type.Missing, Excel.XlAutoFilterOperator.xlAnd, Type.Missing, true);
            }

            Excel.Range allColumns = Track(all.Columns, comObjects);
            allColumns.AutoFit();

            bool wrapped = false;
            for (int c = 1; c <= columnCount; c++)
            {
                Excel.Range column = Track((Excel.Range)allColumns[c], comObjects);
                double width = Convert.ToDouble(column.ColumnWidth, CultureInfo.InvariantCulture);

                if (autoFilter)
                {
                    width += AutoFilterButtonWidth;
                }

                if (width > MaxColumnWidth)
                {
                    width = MaxColumnWidth;
                    column.WrapText = true;
                    wrapped = true;
                }

                column.ColumnWidth = width;
            }

            // มีช่องที่ตัดบรรทัด แถวจะสูงขึ้น ชิดบนทุกช่องจะได้อ่านแถวเดียวกันง่าย
            if (wrapped)
            {
                all.VerticalAlignment = Excel.XlVAlign.xlVAlignTop;
            }
        }

        /// <summary>รวบเลขคอลัมน์ที่ติดกันเป็นช่วง (เริ่ม , จบ) เช่น 1,2,3,7 ได้ (1,3) กับ (7,7)</summary>
        private static List<(int First, int Last)> ColumnRuns(IEnumerable<int> columns, int columnCount)
        {
            var runs = new List<(int First, int Last)>();

            foreach (int column in columns.Where(c => c >= 0 && c < columnCount).Distinct().OrderBy(c => c))
            {
                if (runs.Count > 0 && runs[runs.Count - 1].Last == column - 1)
                {
                    runs[runs.Count - 1] = (runs[runs.Count - 1].First, column);
                }
                else
                {
                    runs.Add((column, column));
                }
            }

            return runs;
        }

        private static T Track<T>(T comObject, List<object> comObjects)
        {
            comObjects.Add(comObject);
            return comObject;
        }

        private static bool IsNumber(object value)
        {
            return value is byte || value is sbyte || value is short || value is ushort
                || value is int || value is uint || value is long || value is ulong
                || value is float || value is double || value is decimal;
        }

        private static bool IsBlank(object value)
        {
            return value == null || value == DBNull.Value;
        }

        /// <summary>เป็นคอลัมน์ตัวเลขเมื่อมีค่าอย่างน้อย 1 ช่อง และทุกช่องที่มีค่าเป็นตัวเลข</summary>
        private static bool IsNumericColumn(List<object[]> rows, int column)
        {
            bool hasValue = false;

            foreach (object[] row in rows)
            {
                object value = column < row.Length ? row[column] : null;

                if (IsBlank(value))
                {
                    continue;
                }

                if (!IsNumber(value))
                {
                    return false;
                }

                hasValue = true;
            }

            return hasValue;
        }

        private static object ToCellValue(object value, bool numericColumn)
        {
            if (IsBlank(value))
            {
                return null;
            }

            if (numericColumn)
            {
                return Convert.ToDouble(value, CultureInfo.InvariantCulture);
            }

            // ตัวเลขที่ตกอยู่ในคอลัมน์ข้อความ ตัดศูนย์ท้ายทิ้ง (decimal จาก DB มาเป็น 1.500000)
            if (value is decimal number)
            {
                return number.ToString("0.############", CultureInfo.InvariantCulture);
            }

            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static void Release(object comObject)
        {
            if (comObject != null && Marshal.IsComObject(comObject))
            {
                Marshal.ReleaseComObject(comObject);
            }
        }

        // 1 = A, 26 = Z, 27 = AA
        private static string ColumnLetter(int columnNumber)
        {
            string letters = string.Empty;
            while (columnNumber > 0)
            {
                int remainder = (columnNumber - 1) % 26;
                letters = (char)('A' + remainder) + letters;
                columnNumber = (columnNumber - 1) / 26;
            }

            return letters;
        }
    }
}
