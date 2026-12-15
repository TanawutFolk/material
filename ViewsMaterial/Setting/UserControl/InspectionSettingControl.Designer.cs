namespace RawMat.ViewsMaterial.Setting
{
    partial class InspectionSettingControl
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle4 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle5 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle6 = new System.Windows.Forms.DataGridViewCellStyle();
            this.panel1 = new System.Windows.Forms.Panel();
            this.label1 = new System.Windows.Forms.Label();
            this.panel2 = new System.Windows.Forms.Panel();
            this.label3 = new System.Windows.Forms.Label();
            this.cboStatus = new System.Windows.Forms.ComboBox();
            this.btnAddNew = new Bunifu.Framework.UI.BunifuFlatButton();
            this.btnClear = new Bunifu.Framework.UI.BunifuFlatButton();
            this.btnSearch = new Bunifu.Framework.UI.BunifuFlatButton();
            this.label2 = new System.Windows.Forms.Label();
            this.txtMCodeSearch = new Bunifu.Framework.UI.BunifuMaterialTextbox();
            this.panel3 = new System.Windows.Forms.Panel();
            this.dtgInspectionSetting = new Bunifu.Framework.UI.BunifuCustomDataGrid();
            this.btnExportInspection = new Bunifu.Framework.UI.BunifuFlatButton();
            this.btnImportInspection = new Bunifu.Framework.UI.BunifuFlatButton();
            this.chkMissingSetup = new System.Windows.Forms.CheckBox();
            this.panel1.SuspendLayout();
            this.panel2.SuspendLayout();
            this.panel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dtgInspectionSetting)).BeginInit();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.White;
            this.panel1.Controls.Add(this.label1);
            this.panel1.Location = new System.Drawing.Point(4, 4);
            this.panel1.Margin = new System.Windows.Forms.Padding(2);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1066, 32);
            this.panel1.TabIndex = 0;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.ForeColor = System.Drawing.Color.Black;
            this.label1.Location = new System.Drawing.Point(421, 1);
            this.label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(195, 26);
            this.label1.TabIndex = 0;
            this.label1.Text = "Inspection Settings";
            // 
            // panel2
            // 
            this.panel2.BackColor = System.Drawing.Color.White;
            this.panel2.Controls.Add(this.chkMissingSetup);
            this.panel2.Controls.Add(this.btnImportInspection);
            this.panel2.Controls.Add(this.btnExportInspection);
            this.panel2.Controls.Add(this.label3);
            this.panel2.Controls.Add(this.cboStatus);
            this.panel2.Controls.Add(this.btnAddNew);
            this.panel2.Controls.Add(this.btnClear);
            this.panel2.Controls.Add(this.btnSearch);
            this.panel2.Controls.Add(this.label2);
            this.panel2.Controls.Add(this.txtMCodeSearch);
            this.panel2.Location = new System.Drawing.Point(4, 40);
            this.panel2.Margin = new System.Windows.Forms.Padding(2);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1066, 84);
            this.panel2.TabIndex = 1;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.BackColor = System.Drawing.Color.White;
            this.label3.Font = new System.Drawing.Font("Microsoft YaHei", 10.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label3.ForeColor = System.Drawing.Color.Red;
            this.label3.Location = new System.Drawing.Point(386, 16);
            this.label3.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(56, 19);
            this.label3.TabIndex = 6;
            this.label3.Text = "Status";
            // 
            // cboStatus
            // 
            this.cboStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cboStatus.FormattingEnabled = true;
            this.cboStatus.Location = new System.Drawing.Point(386, 37);
            this.cboStatus.Margin = new System.Windows.Forms.Padding(2);
            this.cboStatus.Name = "cboStatus";
            this.cboStatus.Size = new System.Drawing.Size(92, 28);
            this.cboStatus.TabIndex = 5;
            // 
            // btnAddNew
            // 
            this.btnAddNew.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(139)))), ((int)(((byte)(87)))));
            this.btnAddNew.BackColor = System.Drawing.Color.Red;
            this.btnAddNew.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnAddNew.BorderRadius = 0;
            this.btnAddNew.ButtonText = "+ Add New M-Code";
            this.btnAddNew.DisabledColor = System.Drawing.Color.Gray;
            this.btnAddNew.Iconcolor = System.Drawing.Color.Transparent;
            this.btnAddNew.Iconimage = null;
            this.btnAddNew.Iconimage_right = null;
            this.btnAddNew.Iconimage_right_Selected = null;
            this.btnAddNew.Iconimage_Selected = null;
            this.btnAddNew.IconMarginLeft = 0;
            this.btnAddNew.IconMarginRight = 0;
            this.btnAddNew.IconRightVisible = true;
            this.btnAddNew.IconRightZoom = 0D;
            this.btnAddNew.IconVisible = true;
            this.btnAddNew.IconZoom = 90D;
            this.btnAddNew.IsTab = false;
            this.btnAddNew.Location = new System.Drawing.Point(857, 11);
            this.btnAddNew.Name = "btnAddNew";
            this.btnAddNew.Normalcolor = System.Drawing.Color.Red;
            this.btnAddNew.OnHovercolor = System.Drawing.Color.Pink;
            this.btnAddNew.OnHoverTextColor = System.Drawing.Color.Red;
            this.btnAddNew.selected = false;
            this.btnAddNew.Size = new System.Drawing.Size(200, 27);
            this.btnAddNew.TabIndex = 4;
            this.btnAddNew.Text = "+ Add New M-Code";
            this.btnAddNew.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnAddNew.Textcolor = System.Drawing.Color.White;
            this.btnAddNew.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddNew.Click += new System.EventHandler(this.btnAddNew_Click);
            // 
            // btnClear
            // 
            this.btnClear.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(139)))), ((int)(((byte)(87)))));
            this.btnClear.BackColor = System.Drawing.Color.DarkGray;
            this.btnClear.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnClear.BorderRadius = 0;
            this.btnClear.ButtonText = "Clear";
            this.btnClear.DisabledColor = System.Drawing.Color.Gray;
            this.btnClear.Iconcolor = System.Drawing.Color.Transparent;
            this.btnClear.Iconimage = null;
            this.btnClear.Iconimage_right = null;
            this.btnClear.Iconimage_right_Selected = null;
            this.btnClear.Iconimage_Selected = null;
            this.btnClear.IconMarginLeft = 0;
            this.btnClear.IconMarginRight = 0;
            this.btnClear.IconRightVisible = true;
            this.btnClear.IconRightZoom = 0D;
            this.btnClear.IconVisible = true;
            this.btnClear.IconZoom = 90D;
            this.btnClear.IsTab = false;
            this.btnClear.Location = new System.Drawing.Point(679, 37);
            this.btnClear.Name = "btnClear";
            this.btnClear.Normalcolor = System.Drawing.Color.DarkGray;
            this.btnClear.OnHovercolor = System.Drawing.Color.Pink;
            this.btnClear.OnHoverTextColor = System.Drawing.Color.Red;
            this.btnClear.selected = false;
            this.btnClear.Size = new System.Drawing.Size(82, 27);
            this.btnClear.TabIndex = 3;
            this.btnClear.Text = "Clear";
            this.btnClear.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnClear.Textcolor = System.Drawing.Color.White;
            this.btnClear.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnClear.Click += new System.EventHandler(this.btnClear_Click);
            // 
            // btnSearch
            // 
            this.btnSearch.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(139)))), ((int)(((byte)(87)))));
            this.btnSearch.BackColor = System.Drawing.Color.Red;
            this.btnSearch.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnSearch.BorderRadius = 0;
            this.btnSearch.ButtonText = "Search";
            this.btnSearch.DisabledColor = System.Drawing.Color.Gray;
            this.btnSearch.Iconcolor = System.Drawing.Color.Transparent;
            this.btnSearch.Iconimage = null;
            this.btnSearch.Iconimage_right = null;
            this.btnSearch.Iconimage_right_Selected = null;
            this.btnSearch.Iconimage_Selected = null;
            this.btnSearch.IconMarginLeft = 0;
            this.btnSearch.IconMarginRight = 0;
            this.btnSearch.IconRightVisible = true;
            this.btnSearch.IconRightZoom = 0D;
            this.btnSearch.IconVisible = true;
            this.btnSearch.IconZoom = 90D;
            this.btnSearch.IsTab = false;
            this.btnSearch.Location = new System.Drawing.Point(519, 37);
            this.btnSearch.Name = "btnSearch";
            this.btnSearch.Normalcolor = System.Drawing.Color.Red;
            this.btnSearch.OnHovercolor = System.Drawing.Color.Pink;
            this.btnSearch.OnHoverTextColor = System.Drawing.Color.Red;
            this.btnSearch.selected = false;
            this.btnSearch.Size = new System.Drawing.Size(133, 27);
            this.btnSearch.TabIndex = 2;
            this.btnSearch.Text = "Search";
            this.btnSearch.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnSearch.Textcolor = System.Drawing.Color.White;
            this.btnSearch.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSearch.Click += new System.EventHandler(this.btnSearch_Click);
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.ForeColor = System.Drawing.Color.Red;
            this.label2.Location = new System.Drawing.Point(13, 37);
            this.label2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(93, 26);
            this.label2.TabIndex = 1;
            this.label2.Text = "M CODE";
            // 
            // txtMCodeSearch
            // 
            this.txtMCodeSearch.Font = new System.Drawing.Font("Century Gothic", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtMCodeSearch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(64)))), ((int)(((byte)(64)))));
            this.txtMCodeSearch.HintForeColor = System.Drawing.Color.Empty;
            this.txtMCodeSearch.HintText = "M Code . . .";
            this.txtMCodeSearch.isPassword = false;
            this.txtMCodeSearch.LineFocusedColor = System.Drawing.Color.Red;
            this.txtMCodeSearch.LineIdleColor = System.Drawing.Color.Gray;
            this.txtMCodeSearch.LineMouseHoverColor = System.Drawing.Color.Pink;
            this.txtMCodeSearch.LineThickness = 3;
            this.txtMCodeSearch.Location = new System.Drawing.Point(106, 29);
            this.txtMCodeSearch.Margin = new System.Windows.Forms.Padding(4);
            this.txtMCodeSearch.Name = "txtMCodeSearch";
            this.txtMCodeSearch.Size = new System.Drawing.Size(236, 35);
            this.txtMCodeSearch.TabIndex = 0;
            this.txtMCodeSearch.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
            // 
            // panel3
            // 
            this.panel3.BackColor = System.Drawing.Color.White;
            this.panel3.Controls.Add(this.dtgInspectionSetting);
            this.panel3.Location = new System.Drawing.Point(4, 128);
            this.panel3.Margin = new System.Windows.Forms.Padding(2);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(1066, 596);
            this.panel3.TabIndex = 2;
            // 
            // dtgInspectionSetting
            // 
            dataGridViewCellStyle4.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(224)))), ((int)(((byte)(224)))));
            this.dtgInspectionSetting.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle4;
            this.dtgInspectionSetting.BackgroundColor = System.Drawing.Color.Gainsboro;
            this.dtgInspectionSetting.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dtgInspectionSetting.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle5.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle5.BackColor = System.Drawing.Color.SeaGreen;
            dataGridViewCellStyle5.Font = new System.Drawing.Font("Century Gothic", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle5.ForeColor = System.Drawing.Color.SeaGreen;
            dataGridViewCellStyle5.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle5.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle5.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dtgInspectionSetting.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle5;
            this.dtgInspectionSetting.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dtgInspectionSetting.DoubleBuffered = true;
            this.dtgInspectionSetting.EnableHeadersVisualStyles = false;
            this.dtgInspectionSetting.HeaderBgColor = System.Drawing.Color.SeaGreen;
            this.dtgInspectionSetting.HeaderForeColor = System.Drawing.Color.SeaGreen;
            this.dtgInspectionSetting.Location = new System.Drawing.Point(11, 8);
            this.dtgInspectionSetting.Margin = new System.Windows.Forms.Padding(2);
            this.dtgInspectionSetting.Name = "dtgInspectionSetting";
            this.dtgInspectionSetting.RowHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle6.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle6.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle6.Font = new System.Drawing.Font("Microsoft YaHei", 10.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle6.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle6.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle6.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle6.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dtgInspectionSetting.RowHeadersDefaultCellStyle = dataGridViewCellStyle6;
            this.dtgInspectionSetting.RowHeadersVisible = false;
            this.dtgInspectionSetting.RowTemplate.Height = 24;
            this.dtgInspectionSetting.Size = new System.Drawing.Size(1046, 581);
            this.dtgInspectionSetting.TabIndex = 0;
            this.dtgInspectionSetting.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dtgInspectionSetting_CellContentClick);
            // 
            // btnExportInspection
            // 
            this.btnExportInspection.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(139)))), ((int)(((byte)(87)))));
            this.btnExportInspection.BackColor = System.Drawing.Color.Green;
            this.btnExportInspection.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnExportInspection.BorderRadius = 0;
            this.btnExportInspection.ButtonText = "Export";
            this.btnExportInspection.DisabledColor = System.Drawing.Color.Gray;
            this.btnExportInspection.Iconcolor = System.Drawing.Color.Transparent;
            this.btnExportInspection.Iconimage = null;
            this.btnExportInspection.Iconimage_right = null;
            this.btnExportInspection.Iconimage_right_Selected = null;
            this.btnExportInspection.Iconimage_Selected = null;
            this.btnExportInspection.IconMarginLeft = 0;
            this.btnExportInspection.IconMarginRight = 0;
            this.btnExportInspection.IconRightVisible = true;
            this.btnExportInspection.IconRightZoom = 0D;
            this.btnExportInspection.IconVisible = true;
            this.btnExportInspection.IconZoom = 90D;
            this.btnExportInspection.IsTab = false;
            this.btnExportInspection.Location = new System.Drawing.Point(967, 44);
            this.btnExportInspection.Name = "btnExportInspection";
            this.btnExportInspection.Normalcolor = System.Drawing.Color.Green;
            this.btnExportInspection.OnHovercolor = System.Drawing.Color.Lime;
            this.btnExportInspection.OnHoverTextColor = System.Drawing.Color.Green;
            this.btnExportInspection.selected = false;
            this.btnExportInspection.Size = new System.Drawing.Size(90, 27);
            this.btnExportInspection.TabIndex = 7;
            this.btnExportInspection.Text = "Export";
            this.btnExportInspection.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnExportInspection.Textcolor = System.Drawing.Color.White;
            this.btnExportInspection.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExportInspection.Click += new System.EventHandler(this.btnExportInspection_Click);
            //
            // btnImportInspection
            //
            this.btnImportInspection.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(130)))), ((int)(((byte)(180)))));
            this.btnImportInspection.BackColor = System.Drawing.Color.SteelBlue;
            this.btnImportInspection.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnImportInspection.BorderRadius = 0;
            this.btnImportInspection.ButtonText = "Import";
            this.btnImportInspection.DisabledColor = System.Drawing.Color.Gray;
            this.btnImportInspection.Iconcolor = System.Drawing.Color.Transparent;
            this.btnImportInspection.Iconimage = null;
            this.btnImportInspection.Iconimage_right = null;
            this.btnImportInspection.Iconimage_right_Selected = null;
            this.btnImportInspection.Iconimage_Selected = null;
            this.btnImportInspection.IconMarginLeft = 0;
            this.btnImportInspection.IconMarginRight = 0;
            this.btnImportInspection.IconRightVisible = true;
            this.btnImportInspection.IconRightZoom = 0D;
            this.btnImportInspection.IconVisible = true;
            this.btnImportInspection.IconZoom = 90D;
            this.btnImportInspection.IsTab = false;
            this.btnImportInspection.Location = new System.Drawing.Point(871, 44);
            this.btnImportInspection.Name = "btnImportInspection";
            this.btnImportInspection.Normalcolor = System.Drawing.Color.SteelBlue;
            this.btnImportInspection.OnHovercolor = System.Drawing.Color.LightSkyBlue;
            this.btnImportInspection.OnHoverTextColor = System.Drawing.Color.SteelBlue;
            this.btnImportInspection.selected = false;
            this.btnImportInspection.Size = new System.Drawing.Size(90, 27);
            this.btnImportInspection.TabIndex = 8;
            this.btnImportInspection.Text = "Import";
            this.btnImportInspection.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnImportInspection.Textcolor = System.Drawing.Color.White;
            this.btnImportInspection.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnImportInspection.Click += new System.EventHandler(this.btnImportInspection_Click);
            //
            // chkMissingSetup
            //
            this.chkMissingSetup.AutoSize = true;
            this.chkMissingSetup.BackColor = System.Drawing.Color.White;
            this.chkMissingSetup.Font = new System.Drawing.Font("Microsoft YaHei", 10.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.chkMissingSetup.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(204)))), ((int)(((byte)(102)))), ((int)(((byte)(0)))));
            this.chkMissingSetup.Location = new System.Drawing.Point(519, 10);
            this.chkMissingSetup.Name = "chkMissingSetup";
            this.chkMissingSetup.Size = new System.Drawing.Size(132, 24);
            this.chkMissingSetup.TabIndex = 9;
            this.chkMissingSetup.Text = "Missing Setup";
            this.chkMissingSetup.UseVisualStyleBackColor = false;
            this.chkMissingSetup.CheckedChanged += new System.EventHandler(this.chkMissingSetup_CheckedChanged);
            //
            // InspectionSettingControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.panel3);
            this.Name = "InspectionSettingControl";
            this.Size = new System.Drawing.Size(1073, 726);
            this.Load += new System.EventHandler(this.InspectionSettingControl_Load);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.panel3.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dtgInspectionSetting)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.ComboBox cboStatus;
        private Bunifu.Framework.UI.BunifuFlatButton btnAddNew;
        private Bunifu.Framework.UI.BunifuFlatButton btnClear;
        private Bunifu.Framework.UI.BunifuFlatButton btnSearch;
        private System.Windows.Forms.Label label2;
        private Bunifu.Framework.UI.BunifuMaterialTextbox txtMCodeSearch;
        private System.Windows.Forms.Panel panel3;
        private Bunifu.Framework.UI.BunifuCustomDataGrid dtgInspectionSetting;
        private Bunifu.Framework.UI.BunifuFlatButton btnExportInspection;
        private Bunifu.Framework.UI.BunifuFlatButton btnImportInspection;
        private System.Windows.Forms.CheckBox chkMissingSetup;
    }
}
