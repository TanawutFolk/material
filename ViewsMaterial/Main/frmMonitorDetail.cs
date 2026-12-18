using RawMat.Services;
using RawMat.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.Main
{
    /// <summary>
    /// Modal รายละเอียด Mcode Monitor (กดจากคอลัมน์ Monitor หน้า Home)
    ///   Good : ผ่านมาแล้วกี่ครั้ง วันไหน เมื่อไหร่
    ///   NG   : เจอ NG วันไหน ขั้นตอนไหน และแนะนำให้เพิ่ม M-Code เข้า List ZZ5
    /// สร้างหน้าจอด้วยโค้ด (ไม่มีไฟล์ Designer)
    /// </summary>
    public class frmMonitorDetail : Form
    {
        private static readonly Color NgBackColor = Color.FromArgb(255, 220, 220);
        private static readonly Color GoodBackColor = Color.FromArgb(220, 245, 220);

        private readonly string mCode;
        private readonly int cycleNo;
        private readonly string reportNo;

        private readonly Label lblHeader;
        private readonly Label lblSummary;
        private readonly DataGridView grid;

        public frmMonitorDetail(string mCode, int cycleNo, string reportNo)
        {
            this.mCode = mCode ?? string.Empty;
            this.cycleNo = cycleNo;
            this.reportNo = reportNo ?? string.Empty;

            Text = "Mcode Monitor : " + this.mCode;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            Size = new Size(960, 540);
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.White;

            lblHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Padding = new Padding(12, 10, 12, 0),
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                BackColor = Color.Pink
            };

            lblSummary = new Label
            {
                Dock = DockStyle.Top,
                Height = 110,
                Padding = new Padding(12, 8, 12, 8),
                Font = new Font("Segoe UI", 11.5f)
            };

            grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                EnableHeadersVisualStyles = false
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.ForestGreen;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            grid.DataBindingComplete += Grid_DataBindingComplete;

            var btnClose = new Button
            {
                Text = "ปิด",
                Dock = DockStyle.Bottom,
                Height = 42,
                FlatStyle = FlatStyle.Popup,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold)
            };
            btnClose.Click += (s, e) => Close();

            // Dock : ตัวที่ Add ทีหลังจัดก่อน → ปุ่มล่าง , หัว , สรุป แล้ว grid เต็มที่เหลือ
            Controls.Add(grid);
            Controls.Add(lblSummary);
            Controls.Add(lblHeader);
            Controls.Add(btnClose);

            CancelButton = btnClose;
            Load += frmMonitorDetail_Load;
        }

        private void frmMonitorDetail_Load(object sender, EventArgs e)
        {
            DataRow monitor;
            DataTable results;

            try
            {
                monitor = MonitorServices.SearchMonitor(mCode);
                results = MonitorServices.SearchResultsOfCycle(mCode, cycleNo);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error ไม่สามารถเชื่อมต่อ Database ได้\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
                return;
            }

            lblHeader.Text = $"M-Code : {mCode}      รอบที่ {cycleNo}      สถานะ : {StatusText(monitor)}";
            ClearStreakFromFirstNg(results);
            grid.DataSource = results;
            ShowSummary(monitor, results);
        }

        private string StatusText(DataRow monitor)
        {
            if (monitor == null)
            {
                return "ไม่มีใน Setting Monitor";
            }

            int currentCycle = Convert.ToInt32(monitor["CYCLE_NO"]);
            if (currentCycle != cycleNo)
            {
                return $"รอบนี้จบแล้ว (ตอนนี้รอบที่ {currentCycle})";
            }

            return Convert.ToInt32(monitor["ACTIVE"]) == 1 ? "Active (กำลัง Monitor)" : "Inactive (หลุด Monitor แล้ว)";
        }

        private void ShowSummary(DataRow monitor, DataTable results)
        {
            DataRow selected = results.AsEnumerable()
                                      .FirstOrDefault(row => string.Equals(Cell(row, "Report No"), reportNo, StringComparison.OrdinalIgnoreCase));

            List<DataRow> ngRows = results.AsEnumerable().Where(row => Cell(row, "Result") == MonitorServices.ResultNg).ToList();

            // เจอ NG แม้ใบเดียว = Monitor รอบนี้ NG : ขึ้น NG ทั้งรอบ ไม่ขึ้น Good n/3 (ตกลงกับผู้ใช้ 2026-12-17)
            if (ngRows.Count > 0)
            {
                // แสดงใบ NG ที่เลือกอยู่ ถ้าเลือกใบ GOOD หรือใบที่ยังไม่ครบ แสดงใบ NG ใบแรกของรอบ
                DataRow ng = selected != null && Cell(selected, "Result") == MonitorServices.ResultNg ? selected : ngRows[0];

                string ngText = $"Monitor รอบนี้ : NG   (พบ NG ที่ Report No. {Cell(ng, "Report No")}   ขั้นตอน : {Cell(ng, "NG Process")})" + Environment.NewLine +
                                $"วันที่ตรวจครบ : {DateText(ng["Completed Date"], "dd/MM/yyyy HH:mm")}   วันที่รับ : {DateText(ng["Receive Date"], "dd/MM/yyyy")}";
                if (ngRows.Count > 1)
                {
                    ngText += $"   (รอบนี้ NG ทั้งหมด {ngRows.Count} ใบ)";
                }
                if (selected == null)
                {
                    ngText += Environment.NewLine + $"Report No. {reportNo} ยังตรวจไม่ครบ";
                }

                lblSummary.BackColor = NgBackColor;
                lblSummary.ForeColor = Color.DarkRed;
                lblSummary.Text = ngText + Environment.NewLine +
                                  "ควรเพิ่ม M-Code นี้เข้า List การเช็คใน ZZ5 (Setting > M-Code Inspection ตั้ง INUSE = 1)";
                return;
            }

            if (selected == null)
            {
                lblSummary.BackColor = Color.WhiteSmoke;
                lblSummary.ForeColor = Color.Black;
                lblSummary.Text = $"Report No. {reportNo} ยังตรวจไม่ครบ จึงยังไม่นับผล";
                return;
            }

            int.TryParse(Cell(selected, "Good Streak"), out int streak);
            string text = $"Good {Math.Min(streak, MonitorCounter.GoodTarget)}/{MonitorCounter.GoodTarget}   ผ่านติดกัน {streak} ครั้ง (นับถึง Report No. {reportNo})";

            if (monitor != null
                && Convert.ToInt32(monitor["CYCLE_NO"]) == cycleNo
                && Convert.ToInt32(monitor["ACTIVE"]) == 0
                && Cell(monitor, "INACTIVE_BY") == MonitorServices.AutoInactiveBy)
            {
                text += Environment.NewLine +
                        $"ครบ {MonitorCounter.GoodTarget} ครั้ง ระบบเปลี่ยนเป็น Inactive แล้วเมื่อ {DateText(monitor["INACTIVE_DATE"], "dd/MM/yyyy HH:mm")}";
            }

            lblSummary.BackColor = GoodBackColor;
            lblSummary.ForeColor = Color.DarkGreen;
            lblSummary.Text = text;
        }

        /// <summary>
        /// ตั้งแต่ใบ NG ใบแรกของรอบ ไม่โชว์จำนวน Good ติดกัน (รอบนี้ NG แล้ว ไม่นับต่อ)
        /// ข้อมูลเก่าที่บันทึกก่อนกฎนี้อาจมี SEQ ต่อจาก NG อยู่ จึงล้างตอนแสดงผล
        /// </summary>
        private static void ClearStreakFromFirstNg(DataTable results)
        {
            if (results == null || !results.Columns.Contains("Good Streak") || !results.Columns.Contains("Result")) return;

            DataColumn streak = results.Columns["Good Streak"];
            streak.ReadOnly = false;
            streak.AllowDBNull = true;

            bool afterNg = false;
            foreach (DataRow row in results.Rows)
            {
                if (Convert.ToString(row["Result"]) == MonitorServices.ResultNg) afterNg = true;
                if (afterNg) row[streak] = DBNull.Value;
            }
        }

        private void Grid_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            SetHeader("Good Streak", "Good ติดกัน");
            SetHeader("NG Process", "NG ที่ขั้นตอน");
            SetHeader("Completed Date", "วันที่ตรวจครบ");

            SetFormat("Completed Date", "dd/MM/yyyy HH:mm");
            SetFormat("Receive Date", "dd/MM/yyyy");

            foreach (DataGridViewRow row in grid.Rows)
            {
                bool isNg = Convert.ToString(row.Cells["Result"].Value) == MonitorServices.ResultNg;
                row.DefaultCellStyle.BackColor = isNg ? NgBackColor : Color.White;

                if (string.Equals(Convert.ToString(row.Cells["Report No"].Value), reportNo, StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.Font = new Font(grid.Font, FontStyle.Bold);
                }
            }

            grid.ClearSelection();
        }

        private void SetHeader(string column, string headerText)
        {
            if (grid.Columns.Contains(column))
            {
                grid.Columns[column].HeaderText = headerText;
            }
        }

        private void SetFormat(string column, string format)
        {
            if (grid.Columns.Contains(column))
            {
                grid.Columns[column].DefaultCellStyle.Format = format;
            }
        }

        private static string Cell(DataRow row, string column)
        {
            if (row == null || !row.Table.Columns.Contains(column) || row[column] == DBNull.Value)
            {
                return string.Empty;
            }

            return Convert.ToString(row[column]).Trim();
        }

        private static string DateText(object value, string format)
        {
            if (value == null || value == DBNull.Value)
            {
                return "-";
            }

            return value is DateTime date ? date.ToString(format) : Convert.ToString(value);
        }
    }
}
