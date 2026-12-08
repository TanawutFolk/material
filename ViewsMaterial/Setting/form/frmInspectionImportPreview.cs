using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.Setting.form
{
    /// <summary>
    /// หน้าตรวจก่อน Import ค่าตั้ง Inspection จากไฟล์ ST-QA-ZZ5 (ดู InspectionSettingImport)
    /// ให้ผู้ใช้ติ๊กเลือกทีละรายการว่าจะเอาค่าจากไฟล์ไปทับค่าใน DB หรือไม่
    /// เพราะเอกสารอาจเก่ากว่าค่าที่ QA แก้ไว้ทีหลัง จึงไม่เขียนทับทั้งไฟล์
    ///
    /// เวอร์ชันทดลอง : ปุ่มบันทึกยังไม่เขียน DB แค่บอกว่าถ้าเปิดใช้จะบันทึกอะไร
    /// สร้างหน้าจอด้วยโค้ด ไม่มีไฟล์ Designer
    /// </summary>
    internal sealed class frmInspectionImportPreview : Form
    {
        private static readonly Color HeaderBackColor = Color.ForestGreen;
        private static readonly Color AlternateRowBackColor = Color.FromArgb(245, 250, 245);
        private static readonly Font BaseFont = new Font("Segoe UI", 9.75F);
        private static readonly Font BoldFont = new Font("Segoe UI", 9.75F, FontStyle.Bold);

        private const string ColSelect = "Select";

        private readonly ImportPreview _preview;
        private DataGridView _changesGrid;
        private Label _selectedLabel;

        public frmInspectionImportPreview(ImportPreview preview)
        {
            _preview = preview ?? throw new ArgumentNullException(nameof(preview));

            Text = "Import Inspection Setting - ตรวจสอบก่อนบันทึก";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1280, 760);
            MinimumSize = new Size(900, 500);
            Font = BaseFont;
            BackColor = Color.White;
            ShowInTaskbar = false;

            BuildLayout();
            UpdateSelectedCount();
        }

        // ─── Layout ───────────────────────────────────────────────────────────────

        private void BuildLayout()
        {
            // Dock วางตามลำดับย้อนกลับของ Controls : ใส่ตัว Fill ก่อน แล้วค่อยใส่ Top / Bottom
            var tabs = new TabControl { Dock = DockStyle.Fill, Font = BoldFont, Padding = new Point(14, 6) };
            tabs.TabPages.Add(BuildChangesTab());
            tabs.TabPages.Add(BuildProblemsTab());
            tabs.TabPages.Add(BuildNewMCodesTab());
            tabs.TabPages.Add(BuildNotInFileTab());

            Controls.Add(tabs);
            Controls.Add(BuildBottomPanel());
            Controls.Add(BuildTopPanel());
        }

        private Control BuildTopPanel()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 104, Padding = new Padding(12, 8, 12, 4) };

            var title = new Label
            {
                Text = "ตรวจสอบก่อน Import ค่าตั้ง Inspection",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(12, 8)
            };

            var file = new Label
            {
                Text = $"ไฟล์ : {Path.GetFileName(_preview.FilePath)}   (sheet {_preview.SheetName})",
                AutoSize = true,
                Location = new Point(14, 38)
            };

            var summary = new Label
            {
                Text = $"M-CODE ในไฟล์ {_preview.TotalInFile}   |   เหมือนเดิม {_preview.SameCount}   |   " +
                       $"จะเปลี่ยน {_preview.ChangedMCodeCount} M-CODE ({_preview.Changes.Count} รายการ)   |   " +
                       $"อ่านไม่ออก {_preview.Problems.Count}   |   M-CODE ใหม่ {_preview.NewMCodes.Count}   |   ไม่มีในไฟล์ {_preview.NotInFile.Count}",
                Font = BoldFont,
                AutoSize = true,
                Location = new Point(14, 60)
            };

            var note = new Label
            {
                Text = "ไฟล์นี้ตั้งได้เฉพาะ Keep Data และ เช็ค/ไม่เช็ค + วิธีสุ่ม ของ Regular / Function / Dimension / Appearance   " +
                       "ส่วน Packing, Cavity, จุดวัด, วิธีทดสอบ Function และ Status จะคงค่าเดิม",
                ForeColor = Color.DarkRed,
                AutoSize = true,
                Location = new Point(14, 82)
            };

            panel.Controls.AddRange(new Control[] { title, file, summary, note });
            return panel;
        }

        private Control BuildBottomPanel()
        {
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(12, 8, 12, 8) };

            var trial = new Label
            {
                Text = "เวอร์ชันทดลอง : ยังไม่บันทึกลง DB",
                ForeColor = Color.DarkOrange,
                Font = BoldFont,
                AutoSize = true,
                Location = new Point(14, 17)
            };

            var close = CreateButton("ปิด", Color.Gray, 100);
            close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            close.Location = new Point(panel.Width - close.Width - 12, 10);
            close.Click += (_, __) => Close();

            var save = CreateButton("บันทึกรายการที่เลือก", Color.SteelBlue, 190);
            save.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            save.Location = new Point(close.Left - save.Width - 8, 10);
            save.Click += SaveSelected_Click;

            panel.Controls.AddRange(new Control[] { trial, save, close });
            return panel;
        }

        private TabPage BuildChangesTab()
        {
            var page = new TabPage($"จะเปลี่ยน ({_preview.Changes.Count})") { BackColor = Color.White };

            _changesGrid = CreateGrid();
            _changesGrid.ReadOnly = false;
            _changesGrid.Columns.Add(new DataGridViewCheckBoxColumn { Name = ColSelect, HeaderText = "เลือก", Width = 56, AutoSizeMode = DataGridViewAutoSizeColumnMode.None });
            AddTextColumn(_changesGrid, "M Code", 12);
            AddTextColumn(_changesGrid, "แถวในไฟล์", 7);
            AddTextColumn(_changesGrid, "หัวข้อ", 9);
            AddTextColumn(_changesGrid, "ข้อความในไฟล์", 18);
            DataGridViewColumn newColumn = AddTextColumn(_changesGrid, "จะตั้งเป็น", 24);
            DataGridViewColumn currentColumn = AddTextColumn(_changesGrid, "ค่าปัจจุบันในโปรแกรม", 24);
            newColumn.DefaultCellStyle.ForeColor = Color.DarkGreen;
            newColumn.DefaultCellStyle.Font = BoldFont;
            currentColumn.DefaultCellStyle.ForeColor = Color.DimGray;

            foreach (ImportChange change in _preview.Changes)
            {
                int index = _changesGrid.Rows.Add(false, change.MCode, change.ExcelRow, change.Item, change.FileText, change.NewText, change.CurrentText);
                _changesGrid.Rows[index].Tag = change;
            }

            // ติ๊กแล้วนับใหม่ทันที ไม่ต้องรอออกจากช่อง
            _changesGrid.CurrentCellDirtyStateChanged += (_, __) =>
            {
                if (_changesGrid.IsCurrentCellDirty) { _changesGrid.CommitEdit(DataGridViewDataErrorContexts.Commit); }
            };
            _changesGrid.CellValueChanged += (_, e) =>
            {
                if (e.RowIndex >= 0) { UpdateSelectedCount(); }
            };

            var toolbar = new Panel { Dock = DockStyle.Top, Height = 40 };

            var selectAll = CreateButton("เลือกทั้งหมด", Color.SeaGreen, 120);
            selectAll.Location = new Point(4, 6);
            selectAll.Click += (_, __) => SetAllSelected(true);

            var selectNone = CreateButton("ไม่เลือกเลย", Color.Gray, 120);
            selectNone.Location = new Point(132, 6);
            selectNone.Click += (_, __) => SetAllSelected(false);

            _selectedLabel = new Label { AutoSize = true, Location = new Point(264, 12), Font = BoldFont };

            toolbar.Controls.AddRange(new Control[] { selectAll, selectNone, _selectedLabel });

            page.Controls.Add(_changesGrid);
            page.Controls.Add(toolbar);
            return page;
        }

        private TabPage BuildProblemsTab()
        {
            var page = new TabPage($"อ่านไม่ออก ({_preview.Problems.Count})") { BackColor = Color.White };
            DataGridView grid = CreateGrid();

            AddTextColumn(grid, "M Code", 12);
            AddTextColumn(grid, "แถวในไฟล์", 7);
            AddTextColumn(grid, "หัวข้อ", 9);
            AddTextColumn(grid, "ข้อความในไฟล์", 18);
            AddTextColumn(grid, "เหตุผล", 22);
            AddTextColumn(grid, "ค่าปัจจุบันในโปรแกรม (ไม่แตะ)", 24);

            foreach (ImportProblem problem in _preview.Problems)
            {
                grid.Rows.Add(problem.MCode, problem.ExcelRow, problem.Item, problem.FileText, problem.Reason, problem.CurrentText);
            }

            page.Controls.Add(grid);
            page.Controls.Add(Hint("ช่องพวกนี้จะไม่ถูก Import ต้องให้คนทำเอกสารแก้ข้อความในไฟล์ หรือตั้งเองในหน้า Revise"));
            return page;
        }

        private TabPage BuildNewMCodesTab()
        {
            var page = new TabPage($"M-CODE ใหม่ ({_preview.NewMCodes.Count})") { BackColor = Color.White };
            DataGridView grid = CreateGrid();

            AddTextColumn(grid, "M Code", 12);
            AddTextColumn(grid, "แถวในไฟล์", 6);
            AddTextColumn(grid, "Vendor", 14);
            AddTextColumn(grid, "Part Name", 18);
            AddTextColumn(grid, "Keep Data", 7);
            foreach (string check in InspectionSettingImport.CheckNames)
            {
                AddTextColumn(grid, check, 14);
            }
            DataGridViewColumn similar = AddTextColumn(grid, "M-CODE ในโปรแกรมที่ชื่อคล้าย", 14);
            similar.DefaultCellStyle.ForeColor = Color.DarkRed;
            similar.DefaultCellStyle.Font = BoldFont;

            foreach (ImportNewMCode item in _preview.NewMCodes)
            {
                var cells = new List<object> { item.MCode, item.ExcelRow, item.Vendor, item.PartName, item.KeepText };
                cells.AddRange(item.CheckTexts);
                cells.Add(item.SimilarInDb);
                grid.Rows.Add(cells.ToArray());
            }

            page.Controls.Add(grid);
            page.Controls.Add(Hint("ยังไม่มีในโปรแกรม ถ้าช่องขวาสุดมีชื่อ อาจเป็นตัวเดียวกันที่พิมพ์ผิดในไฟล์ ตรวจกับคนทำเอกสารก่อน"));
            return page;
        }

        private TabPage BuildNotInFileTab()
        {
            var page = new TabPage($"ไม่มีในไฟล์ ({_preview.NotInFile.Count})") { BackColor = Color.White };
            DataGridView grid = CreateGrid();
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            AddTextColumn(grid, "M Code ในโปรแกรม", 1).Width = 220;
            AddTextColumn(grid, "Status", 1).Width = 120;

            foreach (ImportMissingMCode item in _preview.NotInFile)
            {
                grid.Rows.Add(item.MCode, item.Status);
            }

            page.Controls.Add(grid);
            page.Controls.Add(Hint("มีในโปรแกรมแต่ไม่มีในไฟล์ Import จะไม่แตะ M-CODE กลุ่มนี้"));
            return page;
        }

        // ─── Actions ──────────────────────────────────────────────────────────────

        private List<ImportChange> SelectedChanges()
        {
            return _changesGrid.Rows.Cast<DataGridViewRow>()
                .Where(row => Convert.ToBoolean(row.Cells[ColSelect].Value))
                .Select(row => (ImportChange)row.Tag)
                .ToList();
        }

        private void SetAllSelected(bool selected)
        {
            _changesGrid.EndEdit();

            foreach (DataGridViewRow row in _changesGrid.Rows)
            {
                row.Cells[ColSelect].Value = selected;
            }

            UpdateSelectedCount();
        }

        private void UpdateSelectedCount()
        {
            if (_selectedLabel == null) { return; }

            List<ImportChange> selected = SelectedChanges();
            int mCodes = selected.Select(change => change.MCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            _selectedLabel.Text = $"เลือกแล้ว {selected.Count} / {_preview.Changes.Count} รายการ ({mCodes} M-CODE)";
        }

        private void SaveSelected_Click(object sender, EventArgs e)
        {
            _changesGrid.EndEdit();
            List<ImportChange> selected = SelectedChanges();

            if (selected.Count == 0)
            {
                MessageBox.Show(this, "ยังไม่ได้เลือกรายการในแท็บ \"จะเปลี่ยน\"", "Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int mCodes = selected.Select(change => change.MCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            MessageBox.Show(this,
                "เวอร์ชันทดลอง : ยังไม่บันทึกลง DB\n\n" +
                $"ถ้าเปิดใช้จริง จะบันทึก {selected.Count} รายการ ของ {mCodes} M-CODE\n" +
                "แก้เฉพาะช่องที่ไฟล์มี และ Export ค่าเดิมเก็บเป็นไฟล์สำรองก่อนบันทึก",
                "Import", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                GridColor = Color.DarkGray,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                EnableHeadersVisualStyles = false,
                Font = BaseFont
            };

            grid.ColumnHeadersDefaultCellStyle.BackColor = HeaderBackColor;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            grid.DefaultCellStyle.SelectionBackColor = Color.Pink;
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.AlternatingRowsDefaultCellStyle.BackColor = AlternateRowBackColor;

            return grid;
        }

        private static DataGridViewColumn AddTextColumn(DataGridView grid, string header, float fillWeight)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                FillWeight = fillWeight,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.Automatic
            };

            grid.Columns.Add(column);
            return column;
        }

        private static Button CreateButton(string text, Color color, int width)
        {
            var button = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = color,
                ForeColor = Color.White,
                Font = BoldFont,
                Cursor = Cursors.Hand
            };

            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private static Label Hint(string text)
        {
            return new Label
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 30,
                Padding = new Padding(4, 7, 0, 0),
                ForeColor = Color.DimGray
            };
        }
    }
}
