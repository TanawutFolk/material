namespace RawMat.ViewsMaterial.Setting
{
    partial class EqupmentSetingControl
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            this.dtgEmployeeSetting = new Bunifu.Framework.UI.BunifuCustomDataGrid();
            this.panel2 = new System.Windows.Forms.Panel();
            this.btnAddNewEquipment = new Bunifu.Framework.UI.BunifuFlatButton();
            this.btnExportEquipment = new Bunifu.Framework.UI.BunifuFlatButton();
            this.btnClear = new Bunifu.Framework.UI.BunifuFlatButton();
            this.btnSearch = new Bunifu.Framework.UI.BunifuFlatButton();
            this.label2 = new System.Windows.Forms.Label();
            this.txtMCodeSearch = new Bunifu.Framework.UI.BunifuMaterialTextbox();
            this.label1 = new System.Windows.Forms.Label();
            this.panel1 = new System.Windows.Forms.Panel();
            this.panel3 = new System.Windows.Forms.Panel();
            ((System.ComponentModel.ISupportInitialize)(this.dtgEmployeeSetting)).BeginInit();
            this.panel2.SuspendLayout();
            this.panel1.SuspendLayout();
            this.panel3.SuspendLayout();
            this.SuspendLayout();
            // 
            // dtgEmployeeSetting
            // 
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(224)))), ((int)(((byte)(224)))));
            this.dtgEmployeeSetting.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            this.dtgEmployeeSetting.BackgroundColor = System.Drawing.Color.Gainsboro;
            this.dtgEmployeeSetting.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dtgEmployeeSetting.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.SeaGreen;
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Century Gothic", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.SeaGreen;
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dtgEmployeeSetting.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            this.dtgEmployeeSetting.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dtgEmployeeSetting.DoubleBuffered = true;
            this.dtgEmployeeSetting.EnableHeadersVisualStyles = false;
            this.dtgEmployeeSetting.HeaderBgColor = System.Drawing.Color.SeaGreen;
            this.dtgEmployeeSetting.HeaderForeColor = System.Drawing.Color.SeaGreen;
            this.dtgEmployeeSetting.Location = new System.Drawing.Point(10, 8);
            this.dtgEmployeeSetting.Margin = new System.Windows.Forms.Padding(2);
            this.dtgEmployeeSetting.Name = "dtgEmployeeSetting";
            this.dtgEmployeeSetting.RowHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = System.Drawing.SystemColors.Control;
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Microsoft YaHei", 10.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle3.ForeColor = System.Drawing.SystemColors.WindowText;
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dtgEmployeeSetting.RowHeadersDefaultCellStyle = dataGridViewCellStyle3;
            this.dtgEmployeeSetting.RowHeadersVisible = false;
            this.dtgEmployeeSetting.RowTemplate.Height = 24;
            this.dtgEmployeeSetting.Size = new System.Drawing.Size(1046, 570);
            this.dtgEmployeeSetting.TabIndex = 0;
            // 
            // panel2
            // 
            this.panel2.BackColor = System.Drawing.Color.White;
            this.panel2.Controls.Add(this.btnExportEquipment);
            this.panel2.Controls.Add(this.btnAddNewEquipment);
            this.panel2.Controls.Add(this.btnClear);
            this.panel2.Controls.Add(this.btnSearch);
            this.panel2.Controls.Add(this.label2);
            this.panel2.Controls.Add(this.txtMCodeSearch);
            this.panel2.Location = new System.Drawing.Point(3, 41);
            this.panel2.Margin = new System.Windows.Forms.Padding(2);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(1066, 84);
            this.panel2.TabIndex = 7;
            // 
            // btnAddNewEquipment
            // 
            this.btnAddNewEquipment.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(139)))), ((int)(((byte)(87)))));
            this.btnAddNewEquipment.BackColor = System.Drawing.Color.Red;
            this.btnAddNewEquipment.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnAddNewEquipment.BorderRadius = 0;
            this.btnAddNewEquipment.ButtonText = "+ Add New Equipment";
            this.btnAddNewEquipment.DisabledColor = System.Drawing.Color.Gray;
            this.btnAddNewEquipment.Iconcolor = System.Drawing.Color.Transparent;
            this.btnAddNewEquipment.Iconimage = null;
            this.btnAddNewEquipment.Iconimage_right = null;
            this.btnAddNewEquipment.Iconimage_right_Selected = null;
            this.btnAddNewEquipment.Iconimage_Selected = null;
            this.btnAddNewEquipment.IconMarginLeft = 0;
            this.btnAddNewEquipment.IconMarginRight = 0;
            this.btnAddNewEquipment.IconRightVisible = true;
            this.btnAddNewEquipment.IconRightZoom = 0D;
            this.btnAddNewEquipment.IconVisible = true;
            this.btnAddNewEquipment.IconZoom = 90D;
            this.btnAddNewEquipment.IsTab = false;
            this.btnAddNewEquipment.Location = new System.Drawing.Point(856, 11);
            this.btnAddNewEquipment.Name = "btnAddNewEquipment";
            this.btnAddNewEquipment.Normalcolor = System.Drawing.Color.Red;
            this.btnAddNewEquipment.OnHovercolor = System.Drawing.Color.Pink;
            this.btnAddNewEquipment.OnHoverTextColor = System.Drawing.Color.Red;
            this.btnAddNewEquipment.selected = false;
            this.btnAddNewEquipment.Size = new System.Drawing.Size(200, 27);
            this.btnAddNewEquipment.TabIndex = 8;
            this.btnAddNewEquipment.Text = "+ Add New Equipment";
            this.btnAddNewEquipment.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnAddNewEquipment.Textcolor = System.Drawing.Color.White;
            this.btnAddNewEquipment.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            //
            // btnExportEquipment
            //
            this.btnExportEquipment.Activecolor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(139)))), ((int)(((byte)(87)))));
            this.btnExportEquipment.BackColor = System.Drawing.Color.Green;
            this.btnExportEquipment.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnExportEquipment.BorderRadius = 0;
            this.btnExportEquipment.ButtonText = "Export";
            this.btnExportEquipment.DisabledColor = System.Drawing.Color.Gray;
            this.btnExportEquipment.Iconcolor = System.Drawing.Color.Transparent;
            this.btnExportEquipment.Iconimage = null;
            this.btnExportEquipment.Iconimage_right = null;
            this.btnExportEquipment.Iconimage_right_Selected = null;
            this.btnExportEquipment.Iconimage_Selected = null;
            this.btnExportEquipment.IconMarginLeft = 0;
            this.btnExportEquipment.IconMarginRight = 0;
            this.btnExportEquipment.IconRightVisible = true;
            this.btnExportEquipment.IconRightZoom = 0D;
            this.btnExportEquipment.IconVisible = true;
            this.btnExportEquipment.IconZoom = 90D;
            this.btnExportEquipment.IsTab = false;
            this.btnExportEquipment.Location = new System.Drawing.Point(966, 44);
            this.btnExportEquipment.Name = "btnExportEquipment";
            this.btnExportEquipment.Normalcolor = System.Drawing.Color.Green;
            this.btnExportEquipment.OnHovercolor = System.Drawing.Color.Lime;
            this.btnExportEquipment.OnHoverTextColor = System.Drawing.Color.Green;
            this.btnExportEquipment.selected = false;
            this.btnExportEquipment.Size = new System.Drawing.Size(90, 27);
            this.btnExportEquipment.TabIndex = 9;
            this.btnExportEquipment.Text = "Export";
            this.btnExportEquipment.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.btnExportEquipment.Textcolor = System.Drawing.Color.White;
            this.btnExportEquipment.TextFont = new System.Drawing.Font("Microsoft YaHei", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExportEquipment.Click += new System.EventHandler(this.btnExportEquipment_Click);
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
            this.btnClear.Location = new System.Drawing.Point(679, 36);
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
            this.btnSearch.Location = new System.Drawing.Point(519, 36);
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
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.ForeColor = System.Drawing.Color.Red;
            this.label2.Location = new System.Drawing.Point(13, 36);
            this.label2.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(180, 26);
            this.label2.TabIndex = 1;
            this.label2.Text = "Equipment Name";
            // 
            // txtMCodeSearch
            // 
            this.txtMCodeSearch.Font = new System.Drawing.Font("Century Gothic", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtMCodeSearch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(64)))), ((int)(((byte)(64)))));
            this.txtMCodeSearch.HintForeColor = System.Drawing.Color.Empty;
            this.txtMCodeSearch.HintText = "equipment name . . .";
            this.txtMCodeSearch.isPassword = false;
            this.txtMCodeSearch.LineFocusedColor = System.Drawing.Color.Red;
            this.txtMCodeSearch.LineIdleColor = System.Drawing.Color.Gray;
            this.txtMCodeSearch.LineMouseHoverColor = System.Drawing.Color.Pink;
            this.txtMCodeSearch.LineThickness = 3;
            this.txtMCodeSearch.Location = new System.Drawing.Point(195, 28);
            this.txtMCodeSearch.Margin = new System.Windows.Forms.Padding(4);
            this.txtMCodeSearch.Name = "txtMCodeSearch";
            this.txtMCodeSearch.Size = new System.Drawing.Size(200, 35);
            this.txtMCodeSearch.TabIndex = 0;
            this.txtMCodeSearch.TextAlign = System.Windows.Forms.HorizontalAlignment.Left;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Microsoft YaHei", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.ForeColor = System.Drawing.Color.Black;
            this.label1.Location = new System.Drawing.Point(421, 0);
            this.label1.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(201, 26);
            this.label1.TabIndex = 0;
            this.label1.Text = "Equipment Settings";
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.White;
            this.panel1.Controls.Add(this.label1);
            this.panel1.Location = new System.Drawing.Point(3, 5);
            this.panel1.Margin = new System.Windows.Forms.Padding(2);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1066, 32);
            this.panel1.TabIndex = 6;
            // 
            // panel3
            // 
            this.panel3.BackColor = System.Drawing.Color.White;
            this.panel3.Controls.Add(this.dtgEmployeeSetting);
            this.panel3.Location = new System.Drawing.Point(3, 129);
            this.panel3.Margin = new System.Windows.Forms.Padding(2);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(1066, 590);
            this.panel3.TabIndex = 8;
            // 
            // EqupmentSetingControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.panel1);
            this.Controls.Add(this.panel3);
            this.Name = "EqupmentSetingControl";
            this.Size = new System.Drawing.Size(1073, 726);
            ((System.ComponentModel.ISupportInitialize)(this.dtgEmployeeSetting)).EndInit();
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.panel3.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private Bunifu.Framework.UI.BunifuCustomDataGrid dtgEmployeeSetting;
        private System.Windows.Forms.Panel panel2;
        private Bunifu.Framework.UI.BunifuFlatButton btnClear;
        private Bunifu.Framework.UI.BunifuFlatButton btnSearch;
        private System.Windows.Forms.Label label2;
        private Bunifu.Framework.UI.BunifuMaterialTextbox txtMCodeSearch;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Panel panel3;
        private Bunifu.Framework.UI.BunifuFlatButton btnAddNewEquipment;
        private Bunifu.Framework.UI.BunifuFlatButton btnExportEquipment;
    }
}
