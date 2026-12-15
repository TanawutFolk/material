using RawMat.Controllers;
using RawMat.Property;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.Setting
{
    public partial class InspectionSettingControl : System.Windows.Forms.UserControl
    {
        private readonly SettingControllers _controller = new SettingControllers();

        private const string ColRevise = "Revise";
        private const string ColMCode = "M Code";
        private const string ColKeepData = "Keep Data";
        private const string ColPackingCheck = "Packing Check";
        private const string ColRegularCheck = "Regular Check";
        private const string ColRegularRef = "Regular Ref";
        private const string ColFunctionCheck = "Function Check";
        private const string ColDimensionCheck = "Dimension Check";
        private const string ColAppearanceCheck = "Appearance Check";
        private const string ColStatus = "Status";

        // ค่าตั้งยังไม่ครบพอให้หน้าตรวจรับใช้ได้ (ดู SettingSQL.MissingSetupSql) ว่าง = ครบ
        private const string ColMissingSetup = "Missing Setup";
        private const string MissingSetupTip =
            "ต้องไปเติมที่ Revise ก่อน หน้าตรวจรับถึงจะใช้ได้\n" +
            "Regular Point / Dimension Point : เปิดเช็คแต่ยังไม่มีจุดวัด\n" +
            "Function Method : เปิดเช็คแต่ยังไม่มีวิธีทดสอบ\n" +
            "Cavity : Pc/Cavity หรือ Cavity ≥ n แต่ไม่มี Cavity , ชื่อ Cavity ไม่ครบ , Fix ที่มี Cavity\n" +
            "Sampling : เปิดเช็คแต่ยังตั้งวิธีสุ่มไม่ครบ";

        private const string StatusActive = "1";
        private const string StatusInactive = "0";

        private static readonly Color HeaderBackColor = Color.ForestGreen;
        private static readonly Color HeaderForeColor = Color.White;
        private static readonly Color SelectionBackColor = Color.Pink;
        private static readonly Color AlternateRowBackColor = Color.FromArgb(245, 250, 245);
        private static readonly Color ActiveBackColor = Color.FromArgb(210, 245, 210);
        private static readonly Color ActiveForeColor = Color.DarkGreen;
        private static readonly Color InactiveBackColor = Color.Orange;
        private static readonly Color InactiveForeColor = Color.FromArgb(255, 230, 200);
        private static readonly Color MissingBackColor = Color.FromArgb(255, 236, 210);
        private static readonly Color MissingForeColor = Color.FromArgb(170, 60, 0);

        private static readonly Dictionary<string, int> ColumnWidths = new Dictionary<string, int>
        {
            { ColRevise,          80  },
            { ColMCode,           110 },
            { ColKeepData,        110 },
            { ColPackingCheck,    125 },
            { ColRegularCheck,    125 },
            { ColRegularRef,      110 },
            { ColFunctionCheck,   125 },
            { ColDimensionCheck,  130 },
            { ColAppearanceCheck, 140 },
            { ColStatus,          80  },
            { ColMissingSetup,    240 }
        };

        private static readonly string[] CenterColumns =
        {
            ColRevise, ColKeepData, ColPackingCheck, ColRegularCheck,
            ColRegularRef, ColFunctionCheck, ColDimensionCheck,
            ColAppearanceCheck, ColStatus
        };

        private int _statusColumnIndex = -1;
        private int _missingColumnIndex = -1;
        private bool _gridConfigured;
        private bool _isLoadingData;

        public InspectionSettingControl()
        {
            InitializeComponent();
        }

        private void InspectionSettingControl_Load(object sender, EventArgs e)
        {
            BindStatusCombo();
            ConfigureGrid();
            LoadData();
        }

        private void ConfigureGrid()
        {
            if (_gridConfigured) return;

            var grid = dtgInspectionSetting;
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
            chkMissingSetup.Enabled = false;

            string searchMCode = txtMCodeSearch.Text.Trim();
            string searchStatus = Convert.ToString(cboStatus.SelectedValue);
            bool missingOnly = chkMissingSetup.Checked;

            Cursor = Cursors.WaitCursor;

            Task.Run(() => FetchData(searchMCode, searchStatus, missingOnly))
                .ContinueWith(task =>
                {
                    if (IsDisposed || Disposing) return;

                    try
                    {
                        if (task.IsFaulted)
                        {
                            MessageBox.Show(
                                task.Exception?.GetBaseException().Message ?? "Load inspection setting failed.",
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        BindGrid(task.Result);
                    }
                    finally
                    {
                        _isLoadingData = false;
                        btnSearch.Enabled = true;
                        chkMissingSetup.Enabled = true;
                        Cursor = Cursors.Default;
                    }
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private DataTable FetchData(string searchMCode, string searchStatus, bool missingOnly)
        {
            var filter = new SettingProperty
            {
                Search_M_CODE = searchMCode,
                Search_Status = searchStatus,
                Search_Missing_Setup = missingOnly
            };
            return _controller.SearchInspectionSettingList(filter);
        }

        private void BindGrid(DataTable dt)
        {
            var grid = dtgInspectionSetting;
            grid.SuspendLayout();
            try
            {
                grid.DataSource = dt;
                EnsureEditButtonColumn();
                ApplyColumnFormat();
            }
            finally
            {
                grid.ResumeLayout();
            }
        }

        private void ApplyColumnFormat()
        {
            if (dtgInspectionSetting.Columns.Count == 0)
            {
                _statusColumnIndex = -1;
                return;
            }

            foreach (var pair in ColumnWidths)
                SetColumnWidth(pair.Key, pair.Value);

            foreach (string name in CenterColumns)
                SetColumnAlignment(name, DataGridViewContentAlignment.MiddleCenter);

            DataGridViewColumn statusCol = FindColumn(ColStatus);
            _statusColumnIndex = statusCol?.Index ?? -1;

            DataGridViewColumn missingCol = FindColumn(ColMissingSetup);
            _missingColumnIndex = missingCol?.Index ?? -1;
            if (missingCol != null)
            {
                missingCol.ToolTipText = MissingSetupTip;
            }
        }

        private void EnsureEditButtonColumn()
        {
            if (dtgInspectionSetting.Columns.Contains(ColRevise))
            {
                dtgInspectionSetting.Columns[ColRevise].DisplayIndex = 0;
                return;
            }

            var btn = new DataGridViewButtonColumn
            {
                Name = ColRevise,
                HeaderText = "",
                Text = "Revise",
                UseColumnTextForButtonValue = true,
                Width = 80
            };
            dtgInspectionSetting.Columns.Insert(0, btn);
        }

        private void OnCellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == _missingColumnIndex && e.ColumnIndex >= 0)
            {
                if (!string.IsNullOrWhiteSpace(Convert.ToString(e.Value)))
                {
                    e.CellStyle.BackColor = MissingBackColor;
                    e.CellStyle.ForeColor = MissingForeColor;
                }
                return;
            }

            if (e.RowIndex < 0 || e.ColumnIndex != _statusColumnIndex)
                return;

            string status = Convert.ToString(e.Value).Trim();
            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            bool isActive = status == StatusActive
                           || status.Equals("Active", StringComparison.OrdinalIgnoreCase);
            bool isInactive = status == StatusInactive
                           || status.Equals("InActive", StringComparison.OrdinalIgnoreCase);

            if (isActive)
            {
                e.CellStyle.BackColor = ActiveBackColor;
                e.CellStyle.ForeColor = ActiveForeColor;
            }
            else if (isInactive)
            {
                e.CellStyle.BackColor = InactiveBackColor;
                e.CellStyle.ForeColor = InactiveForeColor;
            }
            else
            {
                e.CellStyle.BackColor = dtgInspectionSetting.DefaultCellStyle.BackColor;
                e.CellStyle.ForeColor = dtgInspectionSetting.DefaultCellStyle.ForeColor;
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
            cboStatus.SelectedValue = StatusActive;
        }

        private DataGridViewColumn FindColumn(string name) =>
            dtgInspectionSetting.Columns.Contains(name)
                ? dtgInspectionSetting.Columns[name]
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

        private void chkMissingSetup_CheckedChanged(object sender, EventArgs e) => LoadData();

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtMCodeSearch.Text = "";
            cboStatus.SelectedValue = "";

            if (chkMissingSetup.Checked)
            {
                chkMissingSetup.Checked = false;   // CheckedChanged โหลดใหม่ให้แล้ว
                return;
            }

            LoadData();
        }

        private void btnExportInspection_Click(object sender, EventArgs e)
        {
            // ปุ่ม Search ยังโหลดไม่เสร็จ ตารางยังเป็นผลค้นหาชุดเก่า
            if (_isLoadingData)
            {
                MessageBox.Show(this, "กำลังโหลดข้อมูล รอสักครู่แล้วกด Export อีกครั้ง", "Export",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Export ครบทุกรายละเอียดของ M-CODE ที่โชว์อยู่ในตาราง (ตามคำค้นและ Status ที่เลือกไว้)
            InspectionSettingExport.Export(GetMCodesOnGrid(), this);
        }

        /// <summary>
        /// Import ค่าตั้งจากไฟล์ ST-QA-ZZ5 Raw Material Receive Inspection List
        /// แสดงหน้า Preview ให้เลือกรายการก่อน บันทึกแล้วโหลดตารางใหม่
        /// </summary>
        private void btnImportInspection_Click(object sender, EventArgs e)
        {
            string filePath;
            using (var dialog = new OpenFileDialog
            {
                Title = "เลือกไฟล์ ST-QA-ZZ5 Raw Material Receive Inspection List",
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                Multiselect = false
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                filePath = dialog.FileName;
            }

            ImportPreview preview;
            Cursor previousCursor = Cursor.Current;

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                preview = InspectionSettingImport.LoadPreview(filePath, this);
            }
            finally
            {
                Cursor.Current = previousCursor;
            }

            if (preview == null)
            {
                return;
            }

            using (var frm = new form.frmInspectionImportPreview(preview))
            {
                if (frm.ShowDialog(this) == DialogResult.OK)
                {
                    LoadData();
                }
            }
        }

        private List<string> GetMCodesOnGrid()
        {
            var mCodes = new List<string>();

            if (!dtgInspectionSetting.Columns.Contains(ColMCode))
            {
                return mCodes;
            }

            foreach (DataGridViewRow row in dtgInspectionSetting.Rows)
            {
                if (!row.IsNewRow)
                {
                    mCodes.Add(Convert.ToString(row.Cells[ColMCode].Value));
                }
            }

            return mCodes;
        }

        private void btnAddNew_Click(object sender, EventArgs e)
        {
            using (var frm = new frmMCodeInspectionSetting())
                frm.ShowDialog(this);

            LoadData();
        }

        private void dtgInspectionSetting_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (dtgInspectionSetting.Columns[e.ColumnIndex].Name != ColRevise)
                return;

            string mCode = GetMCodeFromRow(e.RowIndex);
            if (string.IsNullOrEmpty(mCode))
                return;

            using (var frm = new frmMCodeInspectionSetting(mCode))
                frm.ShowDialog(this);

            LoadData();
        }

        private string GetMCodeFromRow(int rowIndex)
        {
            object value = dtgInspectionSetting.Rows[rowIndex].Cells[ColMCode].Value;
            return (value == null || value == DBNull.Value)
                ? string.Empty
                : Convert.ToString(value).Trim();
        }
    }
}
