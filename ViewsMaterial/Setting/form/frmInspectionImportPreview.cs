using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RawMat.ViewsMaterial.Setting.form
{
    /// <summary>
    /// หน้าตรวจก่อน Import ค่าตั้ง Inspection จากไฟล์ ST-QA-ZZ5 (ดู InspectionSettingImport)
    /// ให้ผู้ใช้ติ๊กเลือกทีละรายการ เพราะเอกสารอาจเก่ากว่าค่าที่ QA แก้ไว้ทีหลัง จึงไม่เขียนทับทั้งไฟล์
    ///
    /// แท็บ  เปลี่ยน      : ค่าตั้งที่ไฟล์ต่างจากโปรแกรม + Packing ที่ยังไม่เช็ค (ติ๊กได้)
    ///       M-CODE ใหม่  : ตัวที่ยังไม่มีในโปรแกรม ติ๊กเพื่อสร้าง (ติ๊กได้เฉพาะตัวที่มีใน MES และชื่อไม่คล้ายตัวเดิม)
    ///       ไม่มีในไฟล์  : M-CODE ที่ยัง Active แต่ไม่มีในไฟล์ ติ๊กเพื่อปรับเป็น InActive
    ///       ข้าม         : ช่องที่อ่านไม่ออก (ดูอย่างเดียว)
    /// คอลัมน์ ต้องเติม : บันทึกแล้วยังขาดจุดวัด / วิธีทดสอบ / Cavity ต้องไปเติมที่ Revise
    ///
    /// กดบันทึกแล้วสำรองค่าเดิมเป็น Excel ก่อน แล้วเขียนเฉพาะรายการที่ติ๊กใน transaction เดียว
    /// สำเร็จปิดหน้านี้ด้วย DialogResult.OK ให้หน้า Inspection Setting โหลดตารางใหม่
    /// สร้างหน้าจอด้วยโค้ด ไม่มีไฟล์ Designer
    /// </summary>
    internal sealed class frmInspectionImportPreview : Form
    {
        private static readonly Color Accent = Color.ForestGreen;
        private static readonly Color Warning = Color.FromArgb(204, 102, 0);
        private static readonly Color Muted = Color.FromArgb(120, 120, 120);
        private static readonly Color Line = Color.FromArgb(230, 230, 230);
        private static readonly Font BaseFont = new Font("Segoe UI", 10F);
        private static readonly Font BoldFont = new Font("Segoe UI", 10F, FontStyle.Bold);

        private const string ColSelect = "Select";

        private readonly ImportPreview _preview;
        private readonly string _databaseName = InspectionSettingImport.CurrentDatabaseName();
        private readonly List<DataGridView> _selectableGrids = new List<DataGridView>();
        private readonly List<DataGridView> _allGrids = new List<DataGridView>();
        private Button _saveButton;

        public frmInspectionImportPreview(ImportPreview preview)
        {
            _preview = preview ?? throw new ArgumentNullException(nameof(preview));

            Text = "Import Inspection Setting";
            StartPosition = FormStartPosition.CenterParent;
            Size = new Size(1000, 680);
            MinimumSize = new Size(760, 460);
            Font = BaseFont;
            BackColor = Color.White;
            ShowInTaskbar = false;

            BuildLayout();
            UpdateSaveButton();

            // ไม่ให้แถวแรกถูกไฮไลต์ตั้งแต่เปิด ดูเหมือนถูกเลือกไว้
            Shown += (_, __) => _allGrids.ForEach(grid => grid.ClearSelection());
        }

        // ─── Layout ───────────────────────────────────────────────────────────────

        private void BuildLayout()
        {
            var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 6) };
            tabs.TabPages.Add(BuildChangesTab());
            tabs.TabPages.Add(BuildNewMCodeTab());
            tabs.TabPages.Add(BuildNotInFileTab());
            tabs.TabPages.Add(BuildSkippedTab());

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 0, 16, 0) };
            body.Controls.Add(tabs);

            // Dock วางตามลำดับย้อนกลับของ Controls : ใส่ตัว Fill ก่อน แล้วค่อยใส่ Top / Bottom
            Controls.Add(body);
            Controls.Add(BuildFooter());
            Controls.Add(BuildHeader());
        }

        private Control BuildHeader()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 70 };

            panel.Controls.Add(new Label
            {
                Text = "Import Inspection Setting",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(14, 10)
            });

            panel.Controls.Add(new Label
            {
                Text = $"{Path.GetFileName(_preview.FilePath)}   ·   {_preview.TotalInFile} M-CODE   ·   เหมือนเดิม {_preview.SameCount}",
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(17, 40)
            });

            return panel;
        }

        private Control BuildFooter()
        {
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 58 };
            bool isProduction = _databaseName.Equals("qa_system", StringComparison.OrdinalIgnoreCase);

            // บอกให้ชัดว่าจะเขียนลง DB ไหน กันกดบันทึกผิดตัว (DB ทดสอบ / ตัวจริง)
            panel.Controls.Add(new Label
            {
                Text = "DB : " + _databaseName,
                ForeColor = isProduction ? Color.Red : Muted,
                Font = isProduction ? BoldFont : BaseFont,
                AutoSize = true,
                Location = new Point(17, 20)
            });

            var close = new Button
            {
                Text = "ปิด",
                Size = new Size(90, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            close.FlatAppearance.BorderColor = Color.Silver;
            close.Location = new Point(panel.Width - close.Width - 16, 12);
            close.Click += (_, __) => Close();

            _saveButton = new Button
            {
                Size = new Size(150, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Accent,
                ForeColor = Color.White,
                Font = BoldFont,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            _saveButton.FlatAppearance.BorderSize = 0;
            _saveButton.Location = new Point(close.Left - _saveButton.Width - 8, 12);
            _saveButton.Click += SaveSelected_Click;

            panel.Controls.Add(_saveButton);
            panel.Controls.Add(close);
            return panel;
        }

        private TabPage BuildChangesTab()
        {
            DataGridView grid = CreateGrid(selectable: true);
            AddTextColumn(grid, "M Code", 18);
            AddTextColumn(grid, "หัวข้อ", 13);
            DataGridViewColumn oldColumn = AddTextColumn(grid, "เดิม", 22);
            DataGridViewColumn arrow = AddTextColumn(grid, string.Empty, 4);
            DataGridViewColumn newColumn = AddTextColumn(grid, "ใหม่", 22);
            DataGridViewColumn missingColumn = AddTextColumn(grid, "ต้องเติม", 21);

            oldColumn.DefaultCellStyle.ForeColor = Muted;
            arrow.DefaultCellStyle.ForeColor = Muted;
            arrow.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            newColumn.DefaultCellStyle.ForeColor = Accent;
            newColumn.DefaultCellStyle.Font = BoldFont;
            missingColumn.DefaultCellStyle.ForeColor = Warning;

            foreach (ImportChange change in _preview.Changes)
            {
                int index = grid.Rows.Add(false, change.MCode, change.Item, change.CurrentText, "→", change.NewText, change.Missing);
                DataGridViewRow row = grid.Rows[index];
                row.Tag = change;
                row.Cells[newColumn.Index].ToolTipText = "ในไฟล์ : " + OneLine(change.FileText);
            }

            return Page($"เปลี่ยน ({_preview.Changes.Count})", grid,
                SelectBar(grid, "ต้องเติม = บันทึกแล้วไปเติมต่อที่ Revise หน้าตรวจรับถึงจะใช้ได้"));
        }

        private TabPage BuildNewMCodeTab()
        {
            DataGridView grid = CreateGrid(selectable: true);
            AddTextColumn(grid, "M Code", 18);
            AddTextColumn(grid, "ค่าตามไฟล์", 38);
            DataGridViewColumn note = AddTextColumn(grid, "หมายเหตุ", 44);

            foreach (ImportNewMCode item in _preview.NewMCodes)
            {
                bool canCreate = item.Create != null;
                string remark = canCreate
                    ? (string.IsNullOrEmpty(item.Missing) ? string.Empty : "ต้องเติม : " + item.Missing)
                    : item.BlockReason;

                int index = grid.Rows.Add(false, item.MCode, item.FileSummary, remark);
                DataGridViewRow row = grid.Rows[index];
                row.Cells[note.Index].Style.ForeColor = canCreate ? Warning : Color.Firebrick;
                row.Cells[note.Index].ToolTipText = $"{item.Vendor} · {item.PartName} (แถว {item.ExcelRow})";

                if (canCreate)
                {
                    row.Tag = item.Create;
                }
                else
                {
                    // สร้างไม่ได้ : ไม่มีช่องติ๊ก ตัวหนังสือสีเทา
                    row.Cells[ColSelect] = new DataGridViewTextBoxCell { ValueType = typeof(string), Value = string.Empty };
                    row.Cells[ColSelect].ReadOnly = true;
                    row.DefaultCellStyle.ForeColor = Muted;
                }
            }

            return Page($"M-CODE ใหม่ ({_preview.NewMCodes.Count})", grid,
                SelectBar(grid, "ติ๊กเพื่อสร้าง · Active · Packing Check"));
        }

        private TabPage BuildNotInFileTab()
        {
            List<ImportMissingMCode> candidates = _preview.NotInFile.Where(item => item.Inactivate != null).ToList();

            DataGridView grid = CreateGrid(selectable: true);
            AddTextColumn(grid, "M Code", 30);
            DataGridViewColumn note = AddTextColumn(grid, "หมายเหตุ", 70);
            note.DefaultCellStyle.ForeColor = Color.Firebrick;

            foreach (ImportMissingMCode item in candidates)
            {
                // ชื่อคล้ายในไฟล์ = เอกสารอาจพิมพ์ M-CODE ตัวนี้ผิด ปิดไปจะกระทบตัวที่ยังใช้อยู่
                string remark = item.SimilarInFile.Length == 0 ? string.Empty : $"ในไฟล์มี {item.SimilarInFile} (อาจพิมพ์ผิด)";
                int index = grid.Rows.Add(false, item.MCode, remark);
                grid.Rows[index].Tag = item.Inactivate;
            }

            return Page($"ไม่มีในไฟล์ ({candidates.Count})", grid, SelectBar(grid, "ติ๊กเพื่อปรับเป็น InActive"));
        }

        private TabPage BuildSkippedTab()
        {
            DataGridView grid = CreateGrid(selectable: false);
            AddTextColumn(grid, "M Code", 30);
            AddTextColumn(grid, "เหตุผล", 70);

            foreach (ImportProblem problem in _preview.Problems)
            {
                string reason = string.IsNullOrEmpty(problem.FileText)
                    ? problem.Reason
                    : $"{problem.Item} อ่านไม่ออก : \"{OneLine(problem.FileText)}\"";
                grid.Rows.Add(problem.MCode, reason);
            }

            var hint = new Label
            {
                Text = "รายการนี้ไม่ถูก Import ค่าในโปรแกรมคงเดิม",
                ForeColor = Muted,
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(2, 9, 0, 0)
            };

            return Page($"ข้าม ({grid.Rows.Count})", grid, hint);
        }

        /// <summary>ลิงก์ เลือกทั้งหมด / ล้าง (+ คำอธิบายสั้นๆ) เหนือตารางที่ติ๊กได้</summary>
        private Control SelectBar(DataGridView grid, string hint)
        {
            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 34,
                Padding = new Padding(0, 8, 0, 0),
                WrapContents = false
            };

            bar.Controls.Add(Link("เลือกทั้งหมด", () => SetAllSelected(grid, true)));
            bar.Controls.Add(Link("ล้าง", () => SetAllSelected(grid, false)));

            if (!string.IsNullOrEmpty(hint))
            {
                bar.Controls.Add(new Label { Text = hint, ForeColor = Muted, AutoSize = true, Margin = new Padding(16, 0, 0, 0) });
            }

            return bar;
        }

        private static TabPage Page(string title, DataGridView grid, Control top)
        {
            var page = new TabPage(title) { BackColor = Color.White, Padding = new Padding(8, 0, 8, 8) };
            page.Controls.Add(grid);
            page.Controls.Add(top);
            return page;
        }

        // ─── Actions ──────────────────────────────────────────────────────────────

        /// <summary>รายการที่ติ๊กในทุกแท็บ (ค่าตั้งที่จะเปลี่ยน + ปรับเป็น InActive)</summary>
        private List<ImportChange> SelectedChanges()
        {
            return _selectableGrids
                .SelectMany(grid => grid.Rows.Cast<DataGridViewRow>())
                .Where(row => row.Tag is ImportChange && Convert.ToBoolean(row.Cells[ColSelect].Value))
                .Select(row => (ImportChange)row.Tag)
                .ToList();
        }

        private void SetAllSelected(DataGridView grid, bool selected)
        {
            grid.EndEdit();

            foreach (DataGridViewRow row in grid.Rows)
            {
                // แถวที่ติ๊กไม่ได้ (M-CODE ใหม่ที่สร้างไม่ได้) ไม่มีรายการให้บันทึก
                if (row.Tag is ImportChange)
                {
                    row.Cells[ColSelect].Value = selected;
                }
            }

            UpdateSaveButton();
        }

        private void UpdateSaveButton()
        {
            if (_saveButton == null) { return; }

            int count = SelectedChanges().Count;
            _saveButton.Text = count == 0 ? "บันทึก" : $"บันทึก ({count})";
            _saveButton.Enabled = count > 0;
            _saveButton.BackColor = count > 0 ? Accent : Color.Silver;
        }

        /// <summary>สรุปสิ่งที่เลือก ใช้ทั้งตอนถามยืนยันและตอนบันทึกเสร็จ</summary>
        private static string DescribeSelection(List<ImportChange> selected)
        {
            List<ImportChange> settings = selected
                .Where(change => change.Kind != ImportChangeKind.Status && change.Kind != ImportChangeKind.NewMCode)
                .ToList();
            int settingMCodes = settings.Select(change => change.MCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();
            int created = selected.Count(change => change.Kind == ImportChangeKind.NewMCode);
            int inactive = selected.Count(change => change.Kind == ImportChangeKind.Status);

            var lines = new List<string>();
            if (settings.Count > 0) { lines.Add($"• เปลี่ยนค่าตั้ง {settings.Count} รายการ ({settingMCodes} M-CODE)"); }
            if (created > 0) { lines.Add($"• เพิ่ม M-CODE ใหม่ {created} ตัว (Active, Packing Check)"); }
            if (inactive > 0) { lines.Add($"• ปรับเป็น InActive {inactive} M-CODE"); }

            return string.Join("\n", lines);
        }

        private void SaveSelected_Click(object sender, EventArgs e)
        {
            _selectableGrids.ForEach(grid => grid.EndEdit());
            List<ImportChange> selected = SelectedChanges();

            if (selected.Count == 0)
            {
                return;
            }

            bool hasInactive = selected.Any(change => change.Kind == ImportChangeKind.Status);
            bool hasExisting = selected.Any(change => change.Kind != ImportChangeKind.NewMCode);

            DialogResult answer = MessageBox.Show(this,
                $"บันทึกลง {_databaseName} ?\n\n{DescribeSelection(selected)}\n\n" +
                (hasInactive ? "M-CODE ที่เป็น InActive จะไม่ขึ้นในหน้า Check Sheet ตอนรับของ\n" : string.Empty) +
                (hasExisting ? "ค่าเดิมจะถูกสำรองไว้ที่ Documents\\RawMat Import Backup ก่อนบันทึก" : string.Empty),
                "Import", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
            {
                return;
            }

            ImportSaveResult result;
            Cursor previousCursor = Cursor.Current;

            try
            {
                Cursor.Current = Cursors.WaitCursor;
                result = InspectionSettingImport.Save(selected, this);
            }
            finally
            {
                Cursor.Current = previousCursor;
            }

            if (result == null)
            {
                return;   // แจ้ง error ไปแล้ว ค่าใน DB ไม่เปลี่ยน
            }

            MessageBox.Show(this, DescribeResult(selected, result), "Import", MessageBoxButtons.OK,
                result.MissingSetup.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);

            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>ข้อความหลังบันทึก : ทำอะไรไป + ตัวที่ยังต้องไปเติมที่ Revise + ไฟล์สำรอง</summary>
        private static string DescribeResult(List<ImportChange> selected, ImportSaveResult result)
        {
            const int maxListed = 10;
            var text = new List<string> { "บันทึกเรียบร้อย", string.Empty, DescribeSelection(selected) };

            if (result.MissingSetup.Count > 0)
            {
                text.Add(string.Empty);
                text.Add($"ยังต้องเติมที่ Revise {result.MissingSetup.Count} M-CODE (หน้าตรวจรับยังใช้ไม่ได้จนกว่าจะเติม) :");
                text.AddRange(result.MissingSetup.Take(maxListed).Select(pair => $"   {pair.Key} : {pair.Value}"));
                if (result.MissingSetup.Count > maxListed)
                {
                    text.Add($"   ... อีก {result.MissingSetup.Count - maxListed} ตัว");
                }
                text.Add("ดูทั้งหมดได้ที่หน้า Inspection Setting ติ๊ก Missing Setup");
            }
            else if (result.MissingCheckFailed)
            {
                text.Add(string.Empty);
                text.Add("เช็คไม่ได้ว่าตัวไหนต้องเติมที่ Revise ดูได้ที่หน้า Inspection Setting ติ๊ก Missing Setup");
            }

            if (result.BackupPath != null)
            {
                text.Add(string.Empty);
                text.Add("ไฟล์สำรองค่าเดิม :");
                text.Add(result.BackupPath);
            }

            return string.Join("\n", text);
        }

        // ─── Helpers ──────────────────────────────────────────────────────────────

        private DataGridView CreateGrid(bool selectable)
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = !selectable,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                GridColor = Line,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 34,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                EnableHeadersVisualStyles = false,
                Font = BaseFont
            };

            grid.RowTemplate.Height = 30;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(60, 60, 60);
            grid.ColumnHeadersDefaultCellStyle.Font = BoldFont;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            grid.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 245, 233);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;

            if (selectable)
            {
                grid.Columns.Add(new DataGridViewCheckBoxColumn
                {
                    Name = ColSelect,
                    HeaderText = string.Empty,
                    Width = 40,
                    AutoSizeMode = DataGridViewAutoSizeColumnMode.None
                });

                // ติ๊กแล้วอัปเดตปุ่มบันทึกทันที ไม่ต้องรอออกจากช่อง
                grid.CurrentCellDirtyStateChanged += (_, __) =>
                {
                    if (grid.IsCurrentCellDirty) { grid.CommitEdit(DataGridViewDataErrorContexts.Commit); }
                };
                grid.CellValueChanged += (_, e) =>
                {
                    if (e.RowIndex >= 0) { UpdateSaveButton(); }
                };

                _selectableGrids.Add(grid);
            }

            _allGrids.Add(grid);
            return grid;
        }

        private static DataGridViewColumn AddTextColumn(DataGridView grid, string header, float fillWeight)
        {
            var column = new DataGridViewTextBoxColumn
            {
                HeaderText = header,
                FillWeight = fillWeight,
                ReadOnly = true,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };

            grid.Columns.Add(column);
            return column;
        }

        private static LinkLabel Link(string text, Action onClick)
        {
            var link = new LinkLabel
            {
                Text = text,
                AutoSize = true,
                LinkColor = Accent,
                ActiveLinkColor = Accent,
                LinkBehavior = LinkBehavior.HoverUnderline,
                Margin = new Padding(0, 0, 12, 0)
            };

            link.LinkClicked += (_, __) => onClick();
            return link;
        }

        /// <summary>ข้อความในเซลล์เอกสารบางช่องขึ้นบรรทัดใหม่ รวมเป็นบรรทัดเดียวคั่นด้วย /</summary>
        private static string OneLine(string text)
        {
            string value = Regex.Replace(text ?? string.Empty, @"\s*[\r\n]+\s*", " / ");
            return Regex.Replace(value, @"[ \t]+", " ").Trim();
        }
    }
}
