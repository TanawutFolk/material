using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace RawMat.Utilities
{
    /// <summary>
    /// Export ตารางบนหน้าจอเป็นไฟล์ .xlsx ตามที่เห็น : เรียงคอลัมน์ตามจอ ไม่เอาคอลัมน์ที่ซ่อน และคอลัมน์ปุ่ม (Action / Revise)
    /// แถวที่ได้คือผลค้นหาที่โชว์อยู่ตอนกดปุ่ม
    /// </summary>
    internal static class GridExcelExporter
    {
        private static readonly Color HeaderBackColor = Color.ForestGreen;
        private static readonly Color HeaderForeColor = Color.White;

        public static void Export(DataGridView grid, string name, IWin32Window owner)
        {
            List<DataGridViewColumn> columns = grid.Columns.Cast<DataGridViewColumn>()
                .Where(col => col.Visible && !(col is DataGridViewButtonColumn))
                .OrderBy(col => col.DisplayIndex)
                .ToList();
            List<DataGridViewRow> rows = grid.Rows.Cast<DataGridViewRow>()
                .Where(row => !row.IsNewRow)
                .ToList();

            if (columns.Count == 0 || rows.Count == 0)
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

            // เขียนลง Excel ทีละช่องผ่าน COM ช้ามาก จึงเตรียมค่าทั้งตารางไว้ก่อนแล้วเขียนครั้งเดียว
            var values = new object[rows.Count + 1, columns.Count];
            for (int c = 0; c < columns.Count; c++)
            {
                values[0, c] = columns[c].HeaderText;
                for (int r = 0; r < rows.Count; r++)
                {
                    values[r + 1, c] = Convert.ToString(rows[r].Cells[columns[c].Index].FormattedValue) ?? string.Empty;
                }
            }

            if (!WriteWorkbook(filePath, name, values, owner))
            {
                return;
            }

            DialogResult open = MessageBox.Show(owner,
                $"Export เรียบร้อย {rows.Count} แถว\n{filePath}\n\nต้องการเปิดไฟล์เลยหรือไม่?",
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

        private static bool WriteWorkbook(string filePath, string sheetName, object[,] values, IWin32Window owner)
        {
            int rowCount = values.GetLength(0);
            int columnCount = values.GetLength(1);
            string lastColumn = ColumnLetter(columnCount);

            Excel.Application app = null;
            Excel.Workbooks books = null;
            Excel.Workbook book = null;
            Excel.Worksheet sheet = null;
            Excel.Range range = null;
            Excel.Range header = null;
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
                sheet = (Excel.Worksheet)book.Worksheets[1];
                sheet.Name = sheetName.Length > 31 ? sheetName.Substring(0, 31) : sheetName;

                range = sheet.Range[$"A1:{lastColumn}{rowCount}"];
                // ตั้งเป็น Text ก่อนใส่ค่า : รหัสพนักงาน / Serial ที่ขึ้นต้นด้วย 0 จะไม่หาย และค่าที่ขึ้นต้นด้วย = จะไม่กลายเป็นสูตร
                range.NumberFormat = "@";
                range.Value2 = values;
                range.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;

                header = sheet.Range[$"A1:{lastColumn}1"];
                header.Font.Bold = true;
                header.Font.Color = ColorTranslator.ToOle(HeaderForeColor);
                header.Interior.Color = ColorTranslator.ToOle(HeaderBackColor);

                range.Columns.AutoFit();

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

                Release(header);
                Release(range);
                Release(sheet);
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
