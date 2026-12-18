using RawMat.Property;
using RawMat.Services;
using RawMat.Utilities;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.Setting.UserControl
{
    /// <summary>
    /// Setting > Monitor : M-Code ที่ต้อง Monitor (วัตถุดิบที่ไปเจอ NG มาจากที่อื่นนอกโปรแกรม Material)
    ///   Active   → หน้า Issue Check Sheet / Replacement ออกใบเป็น Report_Type 2 และตรวจตามค่าใน M-Code Inspection
    ///   Good ครบ 3 ครั้ง (รอบนี้ไม่เคย NG) ระบบเปลี่ยนเป็น InActive เอง , ต้องการ Monitor อีกให้กดเปิดใหม่ (ขึ้นรอบใหม่ นับใหม่จาก 0)
    ///   เจอ NG แม้ใบเดียว → Progress ขึ้น NG ทั้งรอบ ไม่นับ Good ต่อ และไม่ปิดเอง (ควรเพิ่ม M-Code เข้า ZZ5)
    /// หน้าตาและการทำงานของตารางลอกมาจากหน้า M-Code Inspection (InspectionSettingControl)
    /// </summary>
    public partial class MonitorSettingControl : System.Windows.Forms.UserControl
    {
        private const string ColEdit = "Edit";
        private const string ColAction = "Action";
        private const string ColId = "ID";
        private const string ColMCode = "M Code";
        private const string ColStatus = "Status";
        private const string ColProgress = "Progress";

        private const string StatusActive = "1";
        private const string StatusInactive = "0";

        // สีชุดเดียวกับหน้า M-Code Inspection
        private static readonly Color HeaderBackColor = Color.ForestGreen;
        private static readonly Color HeaderForeColor = Color.White;
        private static readonly Color SelectionBackColor = Color.Pink;
        private static readonly Color AlternateRowBackColor = Color.FromArgb(245, 250, 245);
        private static readonly Color ActiveBackColor = Color.FromArgb(210, 245, 210);
        private static readonly Color ActiveForeColor = Color.DarkGreen;
        private static readonly Color InactiveBackColor = Color.Orange;
        private static readonly Color InactiveForeColor = Color.FromArgb(255, 230, 200);
        private static readonly Color NgBackColor = Color.FromArgb(255, 220, 220);
        private static readonly Color NgForeColor = Color.Red;

        private static readonly Dictionary<string, int> ColumnWidths = new Dictionary<string, int>
        {
            { ColAction,         110 },
            { ColMCode,          110 },
            { "Material Name",   200 },
            { "Vendor",          180 },
            { ColStatus,         80  },
            { ColProgress,       150 },
            { "Cycle",           60  },
            { "Reason",          220 },
            { "Active Date",     140 },
            { "Active By",       90  },
            { "Inactive Date",   140 },
            { "Inactive By",     90  },
            { "Inactive Reason", 220 }
        };

        private static readonly string[] CenterColumns = { ColAction, ColStatus, ColProgress, "Cycle", "Active By", "Inactive By" };

        private static readonly string[] HiddenColumns = { ColId, "LAST_SEQ", "LAST_RESULT", "NG_COUNT" };

        private int _statusColumnIndex = -1;
        private int _progressColumnIndex = -1;
        private bool _gridConfigured;
        private bool _isLoadingData;

        public MonitorSettingControl()
        {
            InitializeComponent();
        }

        private void MonitorSettingControl_Load(object sender, EventArgs e)
        {
            BindStatusCombo();
            ConfigureGrid();
            LoadData();
        }

        private void ConfigureGrid()
        {
            if (_gridConfigured) return;

            var grid = dtgMonitorSetting;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            grid.AutoGenerateColumns = true;

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderBackColor;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = HeaderForeColor;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersHeight = 35;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            grid.DefaultCellStyle.ForeColor = Color.Black;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.SelectionBackColor = SelectionBackColor;
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.DefaultCellStyle.Font = grid.Font;
            grid.AlternatingRowsDefaultCellStyle.BackColor = AlternateRowBackColor;

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.GridColor = Color.DarkGray;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            grid.AdvancedCellBorderStyle.Left = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedCellBorderStyle.Right = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedCellBorderStyle.Top = DataGridViewAdvancedCellBorderStyle.Single;
            grid.AdvancedCellBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.Single;

            grid.CellFormatting += OnCellFormatting;
            _gridConfigured = true;
        }

        private void LoadData()
        {
            if (_isLoadingData) return;

            _isLoadingData = true;
            btnSearch.Enabled = false;

            string searchMCode = txtMCodeSearch.Text.Trim();
            string searchStatus = Convert.ToString(cboStatus.SelectedValue);

            Cursor = Cursors.WaitCursor;

            Task.Run(() => MonitorServices.SearchMonitorSetting(searchStatus, searchMCode))
                .ContinueWith(task =>
                {
                    if (IsDisposed || Disposing) return;

                    try
                    {
                        if (task.IsFaulted)
                        {
                            MessageBox.Show(
                                "Error ไม่สามารถเชื่อมต่อ Database ได้\n" + (task.Exception?.GetBaseException().Message ?? string.Empty),
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        BindGrid(task.Result);
                    }
                    finally
                    {
                        _isLoadingData = false;
                        btnSearch.Enabled = true;
                        Cursor = Cursors.Default;
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void BindGrid(DataTable dt)
        {
            AddProgressColumn(dt);

            var grid = dtgMonitorSetting;
            grid.SuspendLayout();
            try
            {
                grid.DataSource = dt;
                EnsureActionButtonColumn();
                ApplyColumnFormat();
            }
            finally
            {
                grid.ResumeLayout();
            }
        }

        private void ApplyColumnFormat()
        {
            if (dtgMonitorSetting.Columns.Count == 0)
            {
                _statusColumnIndex = -1;
                _progressColumnIndex = -1;
                return;
            }

            foreach (var pair in ColumnWidths)
                SetColumnWidth(pair.Key, pair.Value);

            foreach (string name in CenterColumns)
                SetColumnAlignment(name, DataGridViewContentAlignment.MiddleCenter);

            foreach (string name in HiddenColumns)
            {
                DataGridViewColumn col = FindColumn(name);
                if (col != null) col.Visible = false;
            }

            foreach (string name in new[] { "Active Date", "Inactive Date" })
            {
                DataGridViewColumn col = FindColumn(name);
                if (col != null) col.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
            }

            _statusColumnIndex = FindColumn(ColStatus)?.Index ?? -1;
            _progressColumnIndex = FindColumn(ColProgress)?.Index ?? -1;
        }

        /// <summary>
        /// Progress ของรอบปัจจุบัน : Good n/3 , รอบนี้เจอ NG แม้ใบเดียว → NG (ไม่ขึ้น Good n/3 อีก ตกลงกับผู้ใช้ 2026-12-17)
        /// </summary>
        private static void AddProgressColumn(DataTable dt)
        {
            if (dt == null || dt.Columns.Contains(ColProgress)) return;

            DataColumn progress = dt.Columns.Add(ColProgress, typeof(string));
            foreach (DataRow row in dt.Rows)
            {
                string lastResult = Convert.ToString(row["LAST_RESULT"]);
                int.TryParse(Convert.ToString(row["LAST_SEQ"]), out int seq);
                int.TryParse(Convert.ToString(row["NG_COUNT"]), out int ngCount);

                string text;
                if (ngCount > 0 || lastResult == MonitorServices.ResultNg)
                {
                    text = "NG";
                }
                else if (string.IsNullOrEmpty(lastResult))
                {
                    text = $"Good 0/{MonitorCounter.GoodTarget}";
                }
                else
                {
                    text = $"Good {Math.Min(seq, MonitorCounter.GoodTarget)}/{MonitorCounter.GoodTarget}";
                }

                row[progress] = text;
            }

            if (dt.Columns.Contains(ColStatus))
            {
                progress.SetOrdinal(dt.Columns[ColStatus].Ordinal + 1);
            }
        }

        // ปุ่มในแถวแบบเดียวกับปุ่ม Revise หน้า M-Code Inspection : Active → ปิด Monitor , InActive → เปิด Monitor ใหม่
        // Edit = แก้ค่าการตรวจของ Monitor (หน้าเดียวกับ M-Code Inspection แบบ Monitor)
        private void EnsureActionButtonColumn()
        {
            if (!dtgMonitorSetting.Columns.Contains(ColEdit))
            {
                dtgMonitorSetting.Columns.Insert(0, new DataGridViewButtonColumn
                {
                    Name = ColEdit,
                    HeaderText = "",
                    Text = "Edit",
                    UseColumnTextForButtonValue = true,
                    Width = 60
                });
            }

            if (!dtgMonitorSetting.Columns.Contains(ColAction))
            {
                dtgMonitorSetting.Columns.Insert(1, new DataGridViewButtonColumn
                {
                    Name = ColAction,
                    HeaderText = "",
                    UseColumnTextForButtonValue = false,
                    Width = 110
                });
            }

            dtgMonitorSetting.Columns[ColEdit].DisplayIndex = 0;
            dtgMonitorSetting.Columns[ColAction].DisplayIndex = 1;
        }

        private void OnCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            if (dtgMonitorSetting.Columns[e.ColumnIndex].Name == ColAction)
            {
                e.Value = IsActiveRow(e.RowIndex) ? "ปิด Monitor" : "เปิด Monitor";
                e.FormattingApplied = true;
                return;
            }

            if (e.ColumnIndex == _progressColumnIndex)
            {
                if (Convert.ToString(e.Value) == "NG")
                {
                    e.CellStyle.BackColor = NgBackColor;
                    e.CellStyle.ForeColor = NgForeColor;
                }
                return;
            }

            if (e.ColumnIndex != _statusColumnIndex)
                return;

            string status = Convert.ToString(e.Value).Trim();
            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            if (status.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                e.CellStyle.BackColor = ActiveBackColor;
                e.CellStyle.ForeColor = ActiveForeColor;
            }
            else if (status.Equals("InActive", StringComparison.OrdinalIgnoreCase))
            {
                e.CellStyle.BackColor = InactiveBackColor;
                e.CellStyle.ForeColor = InactiveForeColor;
            }
        }

        private void BindStatusCombo()
        {
            var dt = new DataTable();
            dt.Columns.Add("TEXT");
            dt.Columns.Add("VALUE");
            dt.Rows.Add("All", "");
            dt.Rows.Add("Active", StatusActive);
            dt.Rows.Add("InActive", StatusInactive);

            cboStatus.DataSource = dt;
            cboStatus.DisplayMember = "TEXT";
            cboStatus.ValueMember = "VALUE";
            cboStatus.SelectedValue = "";
        }

        private DataGridViewColumn FindColumn(string name) =>
            dtgMonitorSetting.Columns.Contains(name)
                ? dtgMonitorSetting.Columns[name]
                : null;

        private void SetColumnWidth(string name, int width)
        {
            DataGridViewColumn col = FindColumn(name);
            if (col != null) col.Width = width;
        }

        private void SetColumnAlignment(string name, DataGridViewContentAlignment alignment)
        {
            DataGridViewColumn col = FindColumn(name);
            if (col != null) col.DefaultCellStyle.Alignment = alignment;
        }

        private void btnSearch_Click(object sender, EventArgs e) => LoadData();

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtMCodeSearch.Text = "";
            cboStatus.SelectedValue = "";
            LoadData();
        }

        // Add / Edit ใช้ฟอร์มของ Monitor เอง (frmMonitorInspectionSetting ก๊อปหน้าตามาจาก M-Code Inspection , INUSE = 0)
        private void btnAddNew_Click(object sender, EventArgs e)
        {
            using (var frm = new frmMonitorInspectionSetting())
            {
                if (frm.ShowDialog(this) == DialogResult.OK)
                    LoadData();
            }
        }

        private void dtgMonitorSetting_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            string columnName = dtgMonitorSetting.Columns[e.ColumnIndex].Name;
            string mCode = GetCellText(e.RowIndex, ColMCode);

            if (columnName == ColEdit)
            {
                EditInspectionSetting(mCode);
                return;
            }

            if (columnName != ColAction)
                return;

            if (!int.TryParse(GetCellText(e.RowIndex, ColId), out int id))
                return;

            bool changed = IsActiveRow(e.RowIndex)
                ? DeactivateMonitor(id, mCode)
                : ActivateMonitor(id, mCode);

            if (changed)
                LoadData();
        }

        private void EditInspectionSetting(string mCode)
        {
            if (string.IsNullOrEmpty(mCode)) return;

            bool? inZz5;
            try
            {
                inZz5 = MonitorServices.SearchInspectionInZz5(mCode);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error ไม่สามารถเชื่อมต่อ Database ได้\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (inZz5 == true)
            {
                MessageBox.Show($"M-Code : {mCode}\nอยู่ใน Inspection List (ZZ5) แล้ว (ตรวจปกติ ออกใบเป็น Type 1)\nแก้ค่าการตรวจที่หน้า M-Code Inspection",
                    "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var frm = new frmMonitorInspectionSetting(mCode))
            {
                if (frm.ShowDialog(this) == DialogResult.OK)
                    LoadData();
            }
        }

        // เปิด Monitor ใหม่ : ขึ้นรอบใหม่ นับ Good ใหม่จาก 0 (ต้องมีค่าการตรวจ และไม่อยู่ใน ZZ5)
        private bool ActivateMonitor(int id, string mCode)
        {
            using (var frm = new frmConfirm($"เปิด Monitor M-Code {mCode} ?\n(ขึ้นรอบใหม่ นับ Good ใหม่จาก 0)"))
            {
                if (frm.ShowDialog(this) != DialogResult.Yes) return false;
            }

            try
            {
                bool? inZz5 = MonitorServices.SearchInspectionInZz5(mCode);
                if (inZz5 == null)
                {
                    MessageBox.Show($"M-Code : {mCode}\nยังไม่มีค่าการตรวจ กรุณากด Edit ตั้งค่าการตรวจก่อน",
                        "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
                if (inZz5 == true)
                {
                    MessageBox.Show($"M-Code : {mCode}\nอยู่ใน Inspection List (ZZ5) แล้ว ตรวจปกติทุก Lot อยู่แล้ว ไม่ต้อง Monitor",
                        "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                if (!MonitorServices.ActivateMonitor(id, null, EmployeeManager.CurrentEmployee?.EMP_CODE ?? string.Empty))
                {
                    MessageBox.Show($"M-Code : {mCode} กำลัง Monitor อยู่แล้ว", "Warning",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error ไม่สามารถเชื่อมต่อ Database ได้\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private bool DeactivateMonitor(int id, string mCode)
        {
            using (var frm = new frmConfirm($"ปิด Monitor M-Code {mCode} ?"))
            {
                if (frm.ShowDialog(this) != DialogResult.Yes) return false;
            }

            try
            {
                MonitorServices.DeactivateMonitor(id, EmployeeManager.CurrentEmployee?.EMP_CODE ?? string.Empty, "ปิดเองที่หน้า Setting");
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error ไม่สามารถเชื่อมต่อ Database ได้\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private bool IsActiveRow(int rowIndex)
        {
            return GetCellText(rowIndex, ColStatus).Equals("Active", StringComparison.OrdinalIgnoreCase);
        }

        private string GetCellText(int rowIndex, string columnName)
        {
            if (!dtgMonitorSetting.Columns.Contains(columnName)) return string.Empty;

            object value = dtgMonitorSetting.Rows[rowIndex].Cells[columnName].Value;
            return (value == null || value == DBNull.Value)
                ? string.Empty
                : Convert.ToString(value).Trim();
        }
    }
}
