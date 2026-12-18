using Microsoft.Office.Interop.Excel;
using MySqlX.XDevAPI.Relational;
using RawMat.Controllers;
using RawMat.Property;
using RawMat.Utilities;
using RawMat.ViewsMaterial.CustomMsg;
using RawMat.ViewsMaterial.PackingCheck;
using RawMat.ViewsMaterial.RegularCheck;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static RawMat.frmMain;
using static RawMat.Property.QAdataProperty;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Action = System.Action;
using DataTable = System.Data.DataTable;
using TextBox = System.Windows.Forms.TextBox;

namespace RawMat.ViewsMaterial.RegularCheck
{
    public partial class userControlRegular : UserControl, IInspectionScreen
    {

        public event Action<UserControl> AddUserControlRequested;
        public event Action OnReleaseMutex;
        public event EventHandler BackToARequested;
        public event Action<string> RequestReleaseMutex;
        public event Action OnClose;
        //public event EventHandler SaveRequested;
        public QAdataProperty propQA = new QAdataProperty();
        public QAdataControllers conQA = new QAdataControllers();
        private readonly SettingControllers settingController = new SettingControllers();
        EmployeeProperty employee = EmployeeManager.CurrentEmployee;
        imgCls imgCls = new imgCls();
        //LowLevelKeyboardHook keyHook = new LowLevelKeyboardHook();


        private BindingSource bindingSource = new BindingSource();
        private DataTable originalDataTable;
        private int currentPage = 1;
        private int totalPages = 1;
        private frmMain mainForm;
        private string currentMutexKey; // ตัวแปรเก็บ mutexKey
                                        // Add this event delegate at the top of your userControlRegular class:
        private IParent parent;
        public delegate void UserControlDisposedEventHandler(object sender, string reportNo);
        public event UserControlDisposedEventHandler UserControlDisposed;

        private List<Image> regularImages;
        private int currentRegularImageIndex = 0;
        private Image _defaultImage = null; // ถ้าไม่ต้องการ placeholder จริง
        private readonly Dictionary<string, DataTable> equipmentSerialSourceByType = new Dictionary<string, DataTable>();
        private Form recordLoadingForm;

        // ร่าง : ปุ่ม tb_record เป็น Record Data ตอนยังกรอกไม่ครบ และเป็น Save and Continue เมื่อครบ (Utilities/InspectionDraft.cs)
        private const string DraftDataTable = "REGULAR";
        private const string DraftCavityTable = "CAVITY";
        private const string DraftLotNoField = "LOT_NO";
        // SAMPLING_NO + POINT_ORDER คือ key ที่ InsertRegularData ใช้แยกแถวใน db_regular_data
        private static readonly string[] DraftKeyColumns = { "CAVITY_NAME", "SAMPLING_NO", "POINT_ORDER" };
        private static readonly string[] DraftValueColumns = { "VALUE", "EQUIPMENT_SERIAL" };
        private DataSet _loadedDraft;
        // ค่าบนจอตอนที่ถือว่าเก็บแล้ว (เปิดหน้าเสร็จ / กด Record Data) ใช้เทียบตอนออกว่ามีค่าที่ยังไม่ได้ Record ไหม
        private string _recordedDraft;

        public userControlRegular()
        {
            InitializeComponent();
            // ปิดการโฟกัสอัตโนมัติของ DataGridView
            dtg_regular.TabStop = false;
            dtg_regular.DataError += dtg_regular_DataError;

            // ตั้งค่าให้ UserControl ไม่โฟกัสอัตโนมัติ
            this.SetStyle(ControlStyles.Selectable, false);

            // ปิดการรับโฟกัส
            this.TabStop = false;
        }

        private void dtg_regular_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
            e.Cancel = false;
        }

        // เมธอดสำหรับรับ mutexKey จาก userControlSelectRegular
        //public void SetMutexKey(string mutexKey)
        //{
        //    currentMutexKey = mutexKey;
        //}

        private void tb_record_Click(object sender, EventArgs e)
        {

            // บันทึกค่าที่กำลังแก้ไขใน DataGridView
            CommitGridEdits();

            // ใบที่ต้อง confirm cavity ก่อนจะยังไม่มีตาราง แต่จำนวนต่อ cavity ที่กรอกไว้ก็ Save เก็บได้
            if (originalDataTable == null || originalDataTable.Rows.Count == 0)
            {
                if (RequiresCavityInput())
                {
                    SaveDraft(true);
                    return;
                }

                MessageBox.Show("ยังไม่พบ data ที่จะทำการ Regular");
                return;
            }

            // ยังกรอกไม่ครบ ปุ่มเป็น Record Data : เก็บร่างไว้ อยู่หน้าเดิม ไม่ตัดสินผล
            if (!IsInputComplete())
            {
                SaveDraft(true);
                return;
            }

            // ครบแล้ว ปุ่มเป็น Save and Continue : ถามก่อน เพราะข้อความบนปุ่มเปลี่ยนเองทันทีที่กรอกช่องสุดท้าย
            // ผู้ตรวจที่ตั้งใจแค่เก็บไว้ก่อนแล้วค่อยกลับมาทวนจะได้ไม่ส่งผลไปโดยไม่รู้ตัว
            // Cancel = ยังไม่ส่งผล เก็บเป็นร่างไว้ก่อน เหมือนกด Record Data
            if (!InspectionDraft.ConfirmContinue(this, "Regular"))
            {
                SaveDraft(true);
                return;
            }

            // เก็บร่างล่าสุดไว้ก่อนส่งผล ถ้าบันทึกพังกลางทางค่าที่กรอกยังอยู่
            SaveDraft(false);

            ShowRecordLoading();
            try
            {
                propQA.TOTAL_STATUS = "1";
                propQA.EMP_ID = employee.EMP_CODE;
                if (!TrySetSelectedLotNo())
                {
                    MessageBox.Show("กรุณาเลือก Lot No. ก่อนบันทึก Regular", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DataTable regularDataToSave = originalDataTable.Copy();

                // ใช้ DataTable สำเนาสำหรับบันทึก เพราะคอลัมน์ EQUIPMENT_SERIAL บนหน้าจอใช้ serial text
                // แต่ db_regular_data ต้องเก็บ EQUIPMENT_SERIAL_ID
                foreach (DataRow row in regularDataToSave.Rows)
                {
                    propQA.EQUIPMENT_SERIAL = row["EQUIPMENT_SERIAL"]?.ToString();
                    propQA.EQUIPMENT_TYPE_ID = row["EQUIPMENT_TYPE"]?.ToString();

                    if (!string.IsNullOrEmpty(propQA.EQUIPMENT_SERIAL) && !string.IsNullOrEmpty(propQA.EQUIPMENT_TYPE_ID))
                    {
                        int id = conQA.InsertEquipmentSerial(propQA);
                        row["EQUIPMENT_SERIAL"] = id;
                    }

                    propQA.TOTAL_STATUS = (Convert.ToInt32(row["TOTAL_JUDGE"]?.ToString()) * Convert.ToInt32(propQA.TOTAL_STATUS)).ToString();
                }

                propQA.dtgRegData = new DataGridView();
                propQA.dtgRegData.DataSource = regularDataToSave;

                //string mutexKey = $"Global\\ReportLock_{propQA.Report_No}_{propQA.process}";
                if (conQA.InsertRegularData(propQA) == true)
                {
                    // ผลจริงลง db_regular_data แล้ว ร่างไม่ต้องใช้อีก
                    // ถ้าค้างไว้ ใบที่ถูกส่งกลับมาตรวจซ้ำจะโหลดค่ารอบเก่ากลับมาให้
                    conQA.DeleteInspectionDraft(propQA);

                    bool endAtRegularReport = IsEndAtRegularReport();

                    if (propQA.TOTAL_STATUS == "0")
                    {
                        propQA.inProcStatus = ((int)ProcStatus.Pending).ToString();
                        propQA.reportStatus = ((int)ProcStatus.Pending).ToString();
                    }
                    else if (endAtRegularReport)
                    {
                        propQA.inProcStatus = ((int)ProcStatus.WaitingApprove).ToString();
                        propQA.reportStatus = ((int)ProcStatus.WaitingApprove).ToString();
                    }
                    else
                    {
                        propQA.inProcStatus = ((int)ProcStatus.OK).ToString();
                        propQA.reportStatus = ((int)ProcStatus.OK).ToString();
                    }

                    if (conQA.UpdateReportStatusLotNo(propQA) == true)
                    {
                        if (propQA.TOTAL_STATUS != "0")
                        {
                            if (endAtRegularReport)
                            {
                                if (!conQA.UpdateReportStatus(propQA))
                                {
                                    MessageBox.Show("ไม่สามารถ update report status เป็น Waiting Approve ได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                                }
                            }
                            else if (!OpenNextProcessAfterRegular())
                            {
                                MessageBox.Show("ไม่สามารถเปิด process ถัดไปหลัง Regular ได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }

                            PrepareEndAtRegularExcel();
                        }

                        // ทุกขั้นจบแล้วสร้าง FM-QA-B08 ให้เอง (NG = Pending ยังไม่จบ จะไม่สร้าง)
                        RawMat.ViewsMaterial.ReceiveWH.B08Export.TryAutoExport(this, propQA.Report_No);

                        HideRecordLoading();

                        ProcStatus status;

                        bool parsed = int.TryParse(propQA.inProcStatus, out int statusId) && Enum.IsDefined(typeof(ProcStatus), statusId);
                        status = parsed ? (ProcStatus)statusId : ProcStatus.NG; // ค่าเริ่มต้นเป็น NG ถ้าแปลงไม่ได้

                        switch (status)
                        {
                            case ProcStatus.OK:
                                CustomMsgBoxBase.ShowCustomMessageBox(
                                    "Record Regular งาน OK เรียบร้อยแล้ว" ,
                                    "สำเร็จ",
                                    CustomMsgBoxBase.MessageBoxIconType.OK);
                                break;
                            case ProcStatus.Pending:
                                CustomMsgBoxBase.ShowCustomMessageBox(
                                    "Record Regular พบงาน ถูก PENDING",
                                    "สำเร็จ",
                                    CustomMsgBoxBase.MessageBoxIconType.Pending);
                                break;
                            case ProcStatus.WaitingApprove:
                                CustomMsgBoxBase.ShowCustomMessageBox(
                                    "Record Regular งาน OK และรอ Approve",
                                    "สำเร็จ",
                                    CustomMsgBoxBase.MessageBoxIconType.OK);
                                break;
                            default:
                                CustomMsgBoxBase.ShowCustomMessageBox(
                                    "สถานะไม่รู้จัก",
                                    "ข้อผิดพลาด",
                                    CustomMsgBoxBase.MessageBoxIconType.Pending);
                                break;
                        }

                        
                        bt_reg_Click();
                    
                    }
                    else
                    {
                        HideRecordLoading();
                        CustomMsgBoxBase.ShowCustomMessageBox("ไม่สามารถ record data ลง database ได้", "ข้อผิดพลาด", CustomMsgBoxBase.MessageBoxIconType.NG);

                    }
                }
                else
                {
                    HideRecordLoading();
                    CustomMsgBoxBase.ShowCustomMessageBox("ไม่สามารถ record data ลง database ได้", "ข้อผิดพลาด", CustomMsgBoxBase.MessageBoxIconType.NG);
                }
            }
            finally
            {
                HideRecordLoading();

                loadstatus();

                if (!conQA.DeleteReportActive(propQA))
                {
                    MessageBox.Show("ไม่สามารถคืนสถานะ report no ด้วย ip เครื่องนี้ได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }

                //RequestReleaseMutex?.Invoke(mutexKey);
            }
            return;
        }

        private void ShowRecordLoading()
        {
            if (recordLoadingForm != null)
            {
                return;
            }

            tb_record.Enabled = false;
            Enabled = false;
            Cursor = Cursors.WaitCursor;

            var messageLabel = new System.Windows.Forms.Label
            {
                Dock = DockStyle.Top,
                Height = 62,
                Text = "กำลังบันทึกข้อมูล Regular\nกรุณารอสักครู่...",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new System.Drawing.Font("Tahoma", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(35, 85, 60)
            };

            recordLoadingForm = new Form
            {
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterScreen,
                ClientSize = new Size(360, 62),
                ControlBox = false,
                ShowInTaskbar = false,
                TopMost = true,
                BackColor = Color.White,
                Text = "กำลังบันทึกข้อมูล"
            };
            recordLoadingForm.Controls.Add(messageLabel);

            Form owner = FindForm();
            if (owner != null)
            {
                recordLoadingForm.Show(owner);
            }
            else
            {
                recordLoadingForm.Show();
            }

            recordLoadingForm.Refresh();
            System.Windows.Forms.Application.DoEvents();
        }

        private void HideRecordLoading()
        {
            if (recordLoadingForm != null)
            {
                recordLoadingForm.Close();
                recordLoadingForm.Dispose();
                recordLoadingForm = null;
            }

            Enabled = true;
            tb_record.Enabled = true;
            Cursor = Cursors.Default;
        }

        private bool IsEndAtRegularReport()
        {
            if (propQA.TOTAL_STATUS == "0")
            {
                return false;
            }

            try
            {
                // ยึดสถานะในใบ (ตัดสินตอนออกใบ) ไม่ใช่ Setting ปัจจุบัน : ดู B08Export.StepNeeded
                DataRow header = RawMat.ViewsMaterial.ReceiveWH.B08Export.LoadReportHeader(conQA, propQA.Report_No);
                if (header != null)
                {
                    return !NextSteps.Any(step => RawMat.ViewsMaterial.ReceiveWH.B08Export.StepNeeded(header, step.Status, step.Need));
                }

                // หาใบไม่เจอ : ใช้ Setting แบบเดิม
                return conQA.NeedKeepData(propQA) != 1
                    && conQA.NeedFunctionCheck(propQA) != 1
                    && conQA.NeedDimensionCheck(propQA) != 1
                    && conQA.NeedAppearCheck(propQA) != 1;
            }
            catch
            {
                return false;
            }
        }

        // ขั้นหลัง Regular เรียงตามลำดับงาน : คอลัมน์สถานะในใบ , คอลัมน์ Need ใน Setting (ใช้เมื่อใบปิดแล้ว)
        private static readonly (string Status, string Need)[] NextSteps =
        {
            ("Inspection_Data_Check", "Keep_Data_Need"),
            ("Function_Check", "Function_Check_Need"),
            ("Dimension_Check", "Dimension_Check_Need"),
            ("Appearance_Check", "Appearance_Check_Need")
        };

        private bool OpenNextProcessAfterRegular()
        {
            try
            {
                // ยึดสถานะในใบ (ตัดสินตอนออกใบ) ไม่ใช่ Setting ปัจจุบัน : ดู B08Export.StepNeeded
                // เปิดขั้นแรกที่ใบต้องตรวจเป็น Unfinished (8) เหมือนเดิม แต่ไม่เขียนทับขั้นที่เริ่ม/ตรวจไปแล้ว
                // (เช่น ไม่เก็บ Data แล้วตรวจ Function ก่อน Regular : เดิมผล Function จะถูกเขียนทับเป็น 8)
                DataRow header = RawMat.ViewsMaterial.ReceiveWH.B08Export.LoadReportHeader(conQA, propQA.Report_No);
                if (header != null)
                {
                    foreach (var step in NextSteps)
                    {
                        if (!RawMat.ViewsMaterial.ReceiveWH.B08Export.StepNeeded(header, step.Status, step.Need))
                        {
                            continue;
                        }

                        string current = RawMat.ViewsMaterial.ReceiveWH.B08Export.StepStatus(header, step.Status);
                        if (current.Length == 0 || current == ((int)ProcStatus.Unfinished).ToString())
                        {
                            return UpdateNextProcessStatus(step.Status, ProcStatus.Unfinished);
                        }
                    }

                    return true;
                }

                // หาใบไม่เจอ : ใช้ Setting แบบเดิม
                if (conQA.NeedKeepData(propQA) == 1)
                {
                    return UpdateNextProcessStatus("Inspection_Data_Check", ProcStatus.Unfinished);
                }

                if (conQA.NeedFunctionCheck(propQA) == 1)
                {
                    return UpdateNextProcessStatus("Function_Check", ProcStatus.Unfinished);
                }

                if (conQA.NeedDimensionCheck(propQA) == 1)
                {
                    return UpdateNextProcessStatus("Dimension_Check", ProcStatus.Unfinished);
                }

                if (conQA.NeedAppearCheck(propQA) == 1)
                {
                    return UpdateNextProcessStatus("Appearance_Check", ProcStatus.Unfinished);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private bool UpdateNextProcessStatus(string process, ProcStatus status)
        {
            string currentProcess = propQA.process;
            string currentInProcStatus = propQA.inProcStatus;
            string currentReportStatus = propQA.reportStatus;

            try
            {
                propQA.process = process;
                propQA.inProcStatus = ((int)status).ToString();
                propQA.reportStatus = ((int)status).ToString();

                return conQA.UpdateStatus(propQA);
            }
            finally
            {
                propQA.process = currentProcess;
                propQA.inProcStatus = currentInProcStatus;
                propQA.reportStatus = currentReportStatus;
            }
        }

        private void PrepareEndAtRegularExcel()
        {
            EnsureRegularExcelHeaderData();

            DataTable formatMap = null;
            string regularFormatId = ConfigurationManager.AppSettings["RegularReportFormatId"];
            if (!string.IsNullOrWhiteSpace(regularFormatId))
            {
                propQA.FORMAT_REPORT_ID = regularFormatId.Trim();
                formatMap = conQA.SearchFormatReport(propQA);
            }

            ExportExcell.CreateWaitApprovedExcel(propQA, originalDataTable, propQA.FORMAT_REPORT_NAME, formatMap);
        }

        private bool TrySetSelectedLotNo()
        {
            if (cb_lotNo.SelectedItem == null && cb_lotNo.Items.Count == 1)
            {
                cb_lotNo.SelectedIndex = 0;
            }

            propQA.Lot_No = cb_lotNo.SelectedItem?.ToString() ?? cb_lotNo.Text?.Trim() ?? propQA.Lot_No ?? string.Empty;
            return !string.IsNullOrWhiteSpace(propQA.Lot_No);
        }

        private void EnsureRegularExcelHeaderData()
        {
            TrySetSelectedLotNo();

            if (!string.IsNullOrWhiteSpace(propQA.SAMPLING_QTY))
            {
                return;
            }

            if (originalDataTable == null || !originalDataTable.Columns.Contains("SAMPLING_NO"))
            {
                return;
            }

            int samplingQty = originalDataTable.AsEnumerable()
                .Select(row => row["SAMPLING_NO"]?.ToString())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct()
                .Count();

            if (samplingQty > 0)
            {
                propQA.SAMPLING_QTY = samplingQty.ToString();
            }
        }

        //protected override void OnHandleDestroyed(EventArgs e)
        //{
        //   // string mutexKey = $"Global\\ReportLock_{propQA.Report_No}_{propQA.process}";
        //   // RequestReleaseMutex?.Invoke(mutexKey);
        //    base.OnHandleDestroyed(e);
        //}

        private async void userControlRegular_Load(object sender, EventArgs e)
        {
            // ปิด AutoScroll ชั่วคราวขณะโหลด
            this.AutoScroll = false;

            lb_regularNo.Text = "Regular No : " + propQA.Regular_No;
            lb_reportNo.Text = "Report No. : " + propQA.Report_No;
            lb_invoice.Text = "Invoice : " + propQA.Invoice_No;
            lb_mcode.Text = propQA.M_CODE + " : " + propQA.Material_Name;
            lb_recDate.Text = "Receive Date : " + propQA.dtReceiveDate.ToString("dd-MMM-yyyy");
            //lb_lotNo.Text = "Lot No. : " + propQA.Lot_No;
            lb_lotNo.Text = "Lot No. : ";// + propQA.dtLotNo;
            //Lot No. : XXXXXXXX

            //lb_lotNo.Text = "Lot No. : " + propQA.Lot_No;
            //cb_lotNo.Items.Clear();
            //if (!string.IsNullOrWhiteSpace(propQA.dtLot_No))
            //{
            //    string[] items = propQA.dtLot_No.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            //    foreach (string item in items)
            //    {
            //        cb_lotNo.Items.Add(item.Trim()); // เพิ่มแต่ละรายการลงใน ComboBox
            //    }

            //    // ถ้ามีรายการเดียวใน ComboBox ให้เลือกอัตโนมัติ
            //    if (cb_lotNo.Items.Count == 1)
            //    {
            //        cb_lotNo.SelectedIndex = 0; // เลือกรายการแรก (และรายการเดียว) อัตโนมัติ
            //    }
            //    else
            //    {
            //        cb_lotNo.SelectedIndex = -1; // รีเซ็ตถ้ามีมากกว่า 1 รายการ
            //    }

            //}
            //else
            //{
            //    cb_lotNo.SelectedIndex = -1; // รีเซ็ตถ้าไม่มีข้อมูล
            //}

            cb_lotNo.Items.Clear();

            // ตรวจสอบว่า propQA.dtLotNo ไม่ใช่ null และมีแถวข้อมูล
            if (propQA.dtLotNo != null && propQA.dtLotNo.Rows.Count > 0)
            {
                // วนลูปผ่านแถวใน DataTable เพื่อดึงค่า LOT_NO
                foreach (DataRow row in propQA.dtLotNo.Rows)
                {
                    string lotNo = row["LOT_NO"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(lotNo))
                    {
                        cb_lotNo.Items.Add(lotNo); // เพิ่ม LOT_NO ลงใน ComboBox
                    }
                }

                // ถ้ามีรายการเดียวใน ComboBox ให้เลือกอัตโนมัติ
                if (cb_lotNo.Items.Count == 1)
                {
                    cb_lotNo.SelectedIndex = 0; // เลือกรายการแรก (และรายการเดียว) อัตโนมัติ
                }
                else
                {
                    cb_lotNo.SelectedIndex = -1; // รีเซ็ตถ้ามีมากกว่า 1 รายการ
                }
            }
            else
            {
                cb_lotNo.SelectedIndex = -1; // รีเซ็ตถ้าไม่มีข้อมูล
            }

            //tb_pageMax.Text = ""; //มาจาก info_regular_sampling 
            //tb_pageCount.Text = ""; // 1 record 2 record จนถึง pageMax
            lb_sampName.Text = propQA.SAMPLING_NAME == "Fix"
                ? $"Quantity {propQA.SAMPLING_QTY} Pcs."
                : $"{propQA.SAMPLING_QTY} {propQA.SAMPLING_NAME}";

            bool requiresCavityInput = RequiresCavityInput();
            gb_cavity.Visible = requiresCavityInput;
            lb_TotalCavity.Visible = requiresCavityInput;
            bt_confirmCavity.Enabled = requiresCavityInput;
            bt_confirmCavity.TabStop = requiresCavityInput;

            if (!requiresCavityInput)
            {
                picbox_reg.Location = new System.Drawing.Point(17, 113);
                picbox_reg.Size = new Size(1076, 556);
            }

            regularImages = await imgCls.LoadImagesAsync("RegularPath", propQA.M_CODE);
            currentRegularImageIndex = 0;

            if (regularImages != null && regularImages.Count > 0)
            {
                picbox_reg.Image = regularImages[0];
            }
            else
            {
                // Fallback: LoadImages จัดการ single แล้ว ถ้าไม่มีจะ return empty list
                picbox_reg.Image = _defaultImage; // หรือ null ถ้าไม่มี default
            }

            if (requiresCavityInput)
            {
                lb_TotalCavity.Visible = true;
                lb_TotalCavity.Text = "Total Cavity : " + GetTotalCavitySamplingQty();
                gb_cavity.Text = GetCavityRuleText();

                picbox_cavity.Image = imgCls.LoadSingleImage("CavityPath", propQA.M_CODE);
                //picbox_reg.Image = imgCls.LoadRegularImage(propQA.M_CODE);


                dtg_cavity.DataSource = propQA.dtCavity;

                // ห้าม sort : ลำดับ cavity มาจาก master (Cavity_Name เช่น "M,N,O,P") และมีความหมายในตัว
                // ตอนสร้างแถวตัวอย่างโค้ดวน dtg_cavity.Rows ตามลำดับที่แสดงบนจอ ถ้าผู้ใช้เผลอคลิกหัวคอลัมน์
                // SAMPLING_NO จะถูกจับคู่กับ cavity ผิดตัวแล้วบันทึกลงฐานข้อมูลแบบนั้นเลย
                foreach (DataGridViewColumn cavityColumn in dtg_cavity.Columns)
                {
                    cavityColumn.SortMode = DataGridViewColumnSortMode.NotSortable;
                }


                // ตรวจสอบว่ามีคอลัมน์ "DATA_NO" หรือยัง
                if (dtg_cavity.Columns["CAVITY_NAME"] != null)
                {
                    dtg_cavity.Columns["CAVITY_NAME"].HeaderText = "ชื่อคาวิตี้";
                    dtg_cavity.Columns["CAVITY_NAME"].ReadOnly = true;
                }

                

                if (dtg_cavity.Columns["SAMPLING_QTY"] != null)
                {
                    dtg_cavity.Columns["SAMPLING_QTY"].HeaderText = "จำนวน";
                }

            }
            else
            {
                gb_cavity.Visible = false;
                lb_TotalCavity.Visible = false;

                picbox_reg.Location = new System.Drawing.Point(17, 113);
                picbox_reg.Size = new Size(1076, 556);

                GenerateDataTableRegular(null, Convert.ToInt32(propQA.SAMPLING_QTY));

            }

            // ค่าที่เคย Save ไว้ตอนยังกรอกไม่ครบ ดึงกลับมาเติมให้ทำต่อได้
            // ต้องอยู่หลัง await ข้างบน เพราะตารางถูกสร้างหลังโหลดรูปเสร็จ
            LoadDraft();

            cb_lotNo.SelectedIndexChanged -= cb_lotNo_SelectedIndexChanged;
            cb_lotNo.SelectedIndexChanged += cb_lotNo_SelectedIndexChanged;
            dtg_regular.CellBeginEdit -= RequireLotNo_CellBeginEdit;
            dtg_regular.CellBeginEdit += RequireLotNo_CellBeginEdit;
            dtg_cavity.CellBeginEdit -= RequireLotNo_CellBeginEdit;
            dtg_cavity.CellBeginEdit += RequireLotNo_CellBeginEdit;
            InspectionDraft.HighlightLotNo(cb_lotNo);
            dtg_regular.EditingControlShowing -= dtg_regular_WatchEditingValue;
            dtg_regular.EditingControlShowing += dtg_regular_WatchEditingValue;

            UpdateRecordButtonMode();
            _recordedDraft = InspectionDraft.Serialize(BuildDraft());

            // หลังจากโหลดข้อมูลเสร็จ
            this.AutoScroll = true;

            // รีเซ็ตตำแหน่ง Scrollbar ไปด้านบน
            this.ScrollControlIntoView(lb_top);

            this.Focus();

            this.AutoScrollPosition = new System.Drawing.Point(0, 0);
            this.VerticalScroll.Value = 0;
        }

        private void cb_lotNo_SelectedIndexChanged(object sender, EventArgs e)
        {
            InspectionDraft.HighlightLotNo(cb_lotNo);
            UpdateRecordButtonMode();
        }

        // ต้องเลือก Lot No. ก่อนเริ่มกรอกช่องใด ๆ ทั้งตารางค่าวัดและกรอบ Cavity (user ขอ 2026-09-29)
        private void RequireLotNo_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (!InspectionDraft.EnsureLotNoSelected(cb_lotNo))
            {
                e.Cancel = true;
            }
        }

        private void dtg_regular_WatchEditingValue(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            InspectionDraft.WatchEditingControl(e, EditingValue_Changed);
        }

        // พิมพ์หรือเลือกค่าในตาราง : เปลี่ยนปุ่มทันที ไม่ต้องรอกด Enter
        private void EditingValue_Changed(object sender, EventArgs e)
        {
            UpdateRecordButtonMode();
        }

        private void LoadDraft()
        {
            _loadedDraft = InspectionDraft.Load(conQA, propQA);
            if (_loadedDraft == null)
            {
                return;
            }

            string lotNo = InspectionDraft.GetField(_loadedDraft, DraftLotNoField);
            if (!string.IsNullOrWhiteSpace(lotNo) && cb_lotNo.Items.Contains(lotNo))
            {
                cb_lotNo.SelectedItem = lotNo;
            }

            if (RequiresCavityInput() && propQA.dtCavity != null && _loadedDraft.Tables.Contains(DraftCavityTable))
            {
                InspectionDraft.Restore(propQA.dtCavity, _loadedDraft.Tables[DraftCavityTable],
                    new[] { "CAVITY_NAME" }, new[] { "SAMPLING_QTY" });

                // มีตารางค่าวัดในร่างแปลว่าเคย confirm cavity ไปแล้ว ทำให้เหมือนกด confirm อีกครั้ง
                // ถ้ายอดรวมไม่ตรงแล้ว (master เปลี่ยน) ปล่อยให้ผู้ตรวจแก้แล้วกด confirm เอง ค่าวัดจะเติมให้ตอนนั้น
                bool hadDataTable = _loadedDraft.Tables.Contains(DraftDataTable)
                    && _loadedDraft.Tables[DraftDataTable].Rows.Count > 0;

                if (hadDataTable && IsCavityInputComplete())
                {
                    dtg_cavity.ReadOnly = true;
                    GenerateDataTableRegular(dtg_cavity, 0);
                }
            }

            ApplyDraftValues();
        }

        private void ApplyDraftValues()
        {
            if (_loadedDraft == null || originalDataTable == null || !_loadedDraft.Tables.Contains(DraftDataTable))
            {
                return;
            }

            // เขียนทีละแถวแล้วให้ตารางวาดใหม่ทุกครั้งจะช้าและเคอร์เซอร์เด้ง ปิด event แล้ววาดทีเดียวตอนจบ
            bool raiseEvents = bindingSource.RaiseListChangedEvents;
            bindingSource.RaiseListChangedEvents = false;

            try
            {
                InspectionDraft.Restore(originalDataTable, _loadedDraft.Tables[DraftDataTable], DraftKeyColumns, DraftValueColumns);
                RecalculateJudges();
                EquipmentSerialColumn.AddMissingItems(dtg_regular);
            }
            finally
            {
                bindingSource.RaiseListChangedEvents = raiseEvents;
            }

            // DataBindingComplete จะทาสีแถว NG ให้ใหม่
            bindingSource.ResetBindings(false);

            // เติมครั้งเดียวพอ ถ้ากด confirm cavity ซ้ำไม่ควรได้ค่าจากร่างเก่ากลับมาทับ
            _loadedDraft = null;
        }

        // ค่าที่เติมจากร่างไม่ได้ผ่าน dtg_regular_CellValueChanged จึงต้องคิดผลตัดสินเองด้วยเกณฑ์เดียวกัน
        private void RecalculateJudges()
        {
            foreach (DataRow row in originalDataTable.Rows)
            {
                if (row["CRITERIA_MIN"] == DBNull.Value || row["CRITERIA_MAX"] == DBNull.Value
                    || !decimal.TryParse(row["VALUE"]?.ToString(), out decimal value))
                {
                    continue;
                }

                decimal min = Convert.ToDecimal(row["CRITERIA_MIN"]);
                decimal max = Convert.ToDecimal(row["CRITERIA_MAX"]);
                row["POINT_JUDGE"] = (value >= min && value <= max) ? "1" : "0";
            }

            CalculateTotalJudge();
        }

        private DataSet BuildDraft()
        {
            var draft = new DataSet("DRAFT");

            if (originalDataTable != null)
            {
                draft.Tables.Add(InspectionDraft.Snapshot(originalDataTable, DraftDataTable,
                    "CAVITY_NAME", "SAMPLING_NO", "POINT_ORDER", "VALUE", "EQUIPMENT_SERIAL"));
            }

            if (RequiresCavityInput() && propQA.dtCavity != null)
            {
                draft.Tables.Add(InspectionDraft.Snapshot(propQA.dtCavity, DraftCavityTable, "CAVITY_NAME", "SAMPLING_QTY"));
            }

            InspectionDraft.SetField(draft, DraftLotNoField, cb_lotNo.SelectedItem?.ToString());

            return draft;
        }

        private bool SaveDraft(bool showMessage)
        {
            DataSet draft = BuildDraft();

            if (!InspectionDraft.Save(conQA, propQA, draft, employee.EMP_CODE))
            {
                return false;
            }

            _recordedDraft = propQA.DRAFT_DATA;
            UpdateRecordButtonMode();

            if (showMessage)
            {
                string emptyCell = DescribeEmptyInput();

                CustomMsgBoxBase.ShowCustomMessageBox(
                    "Save ข้อมูลที่กรอกไว้แล้ว กลับมาทำต่อได้" + (emptyCell == null ? string.Empty : "\n" + emptyCell),
                    "Save",
                    CustomMsgBoxBase.MessageBoxIconType.OK);
            }

            return true;
        }

        // กดเมนูอื่น / Logout โดยไม่ผ่านปุ่มย้อนกลับ : NavigationService เรียกก่อน Dispose หน้านี้ (IInspectionScreen)
        // ทำแบบเดียวกับปุ่มย้อนกลับ คือตั้ง Not Finished yet + ปลดล็อกใบ
        // ไม่เก็บร่างให้ ค่าที่ยังไม่ได้กด Record Data จะทิ้งไป (user เลือกให้เก็บเฉพาะตอนกด Record Data)
        public void LeaveScreen()
        {
            InspectionDraft.ReleaseReport(conQA, propQA);
        }

        // ออกจากหน้า (ย้อนกลับ / Home / Logout) : ค่าบนจอไม่ตรงกับตอนเปิดหน้าหรือตอนกด Record Data ครั้งล่าสุด = ถามก่อน
        // false = ผู้ตรวจกด Cancel อยู่หน้าเดิม ค่าที่กรอกยังอยู่บนจอ
        public bool ConfirmLeave()
        {
            if (_recordedDraft == null) return true; // หน้ายังเปิดไม่เสร็จ ยังไม่มีอะไรให้เสีย

            CommitGridEdits();

            // ช่องที่ยัง commit ไม่ได้ (ค่าไม่ผ่าน CellValidating) ก็คือพิมพ์ค้างไว้
            bool unrecorded = dtg_regular.IsCurrentCellDirty || dtg_cavity.IsCurrentCellDirty
                || InspectionDraft.Serialize(BuildDraft()) != _recordedDraft;

            return !unrecorded || InspectionDraft.ConfirmLeaveUnrecorded(this, "Regular");
        }

        private void CommitGridEdits()
        {
            if (dtg_regular.IsCurrentCellDirty || dtg_regular.IsCurrentRowDirty)
            {
                dtg_regular.EndEdit(); // จบการแก้ไขเซลล์ปัจจุบัน
                dtg_regular.CommitEdit(DataGridViewDataErrorContexts.Commit); // บันทึกค่าลง DataSource
                bindingSource.EndEdit(); // บันทึกค่าลงใน BindingSource (ถ้าใช้)
            }

            if (dtg_cavity.IsCurrentCellDirty)
            {
                dtg_cavity.EndEdit();
            }
        }

        // ครบ = สร้างตารางแล้ว ทุกช่องมีค่า และรู้ Lot No. แล้ว (เงื่อนไขเดียวกับตอนบันทึกผล)
        private bool IsInputComplete()
        {
            return originalDataTable != null
                && originalDataTable.Rows.Count > 0
                && !TryFindEmptyInputCell(originalDataTable, out _, out _)
                && HasLotNo();
        }

        // เหมือน TrySetSelectedLotNo แต่ไม่ไปเปลี่ยนค่าที่เลือก : มีรายการเดียวถือว่าเลือกแล้ว
        private bool HasLotNo()
        {
            return InspectionDraft.HasLotNo(cb_lotNo);
        }

        private void UpdateRecordButtonMode()
        {
            InspectionDraft.ApplyButtonMode(tb_record, IsInputComplete());
        }

        // เงื่อนไขเดียวกับ bt_confirmCavity_Click แต่ไม่เด้งข้อความ ใช้ตอนเติมจากร่าง
        private bool IsCavityInputComplete()
        {
            int totalQty = 0;

            foreach (DataRow row in propQA.dtCavity.Rows)
            {
                if (!int.TryParse(row["SAMPLING_QTY"]?.ToString(), out int qty) || qty < 0
                    || (IsSplitPieceMCode() && qty % SplitPiecesPerSet != 0))
                {
                    return false;
                }

                totalQty += qty;
            }

            return totalQty == GetTotalCavitySamplingQty();
        }

        private void dtg_regular_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            // เช็คว่ากำลังแก้ไขคอลัมน์ "Value"
            if (dtg_regular.Columns[e.ColumnIndex].Name == "VALUE")
            {

                if (dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] is DataGridViewComboBoxCell)
                {
                    return;
                }

                string input = e.FormattedValue.ToString();

                if (string.IsNullOrWhiteSpace(input))
                {
                    return;
                }

                // ตรวจสอบว่าเป็นตัวเลข และต้องไม่มีจุดเกิน 1 จุด และไม่สามารถเป็นค่าติดลบได้
                if (!IsValidDecimal(input))
                {
                     MessageBox.Show("กรุณากรอกตัวเลขเท่านั้น และไม่สามารถมีจุดทศนิยมมากกว่า 1 จุดได้ และไม่สามารถเป็นค่าติดลบได้",
                            "Warning",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);

                    // ใช้ BeginInvoke เพื่อตั้งค่า null หลังจากเหตุการณ์ CellValidating เสร็จสิ้น
                    this.BeginInvoke((MethodInvoker)delegate
                    {
                        dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex].Value = null;
                        dtg_regular.EndEdit();
                    });
                }
                


            }
        }

        private bool IsValidDecimal(string input)
        {
            // Pattern ที่อนุญาตเฉพาะตัวเลขบวกและมีจุดทศนิยมได้ไม่เกิน 1 จุด
            string pattern = @"^\d+(\.\d+)?$";
            return Regex.IsMatch(input, pattern);
        }

        private void dtg_regular_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            
            // ตรวจสอบว่ากำลังแก้ไข COLUMN "EQUIPMENT_SERIAL" หรือไม่
            if (dtg_regular.Columns[e.ColumnIndex].Name == "EQUIPMENT_SERIAL")
            {
                // ดึง DataTable จาก DataGridView
                BindingSource bs = dtg_regular.DataSource as BindingSource;
                DataTable dtData = bs != null ? (DataTable)bs.DataSource : dtg_regular.DataSource as DataTable;
                if (dtData == null) return;

                // ดึงค่า EQUIPMENT_SERIAL และ EQUIPMENT_TYPE จากแถวที่แก้ไข
                string newSerial = dtg_regular.Rows[e.RowIndex].Cells["EQUIPMENT_SERIAL"].Value?.ToString();
                string eqType = dtg_regular.Rows[e.RowIndex].Cells["EQUIPMENT_TYPE"].Value?.ToString();

                // ตรวจสอบว่ามีค่าใหม่หรือไม่
                if (!string.IsNullOrEmpty(newSerial) && !string.IsNullOrEmpty(eqType))
                {
                    // อัปเดตทุกแถวที่มี EQUIPMENT_TYPE เดียวกัน
                    foreach (DataRow row in dtData.Rows)
                    {
                        if (row["EQUIPMENT_TYPE"].ToString() == eqType)
                        {
                            row["EQUIPMENT_SERIAL"] = newSerial;
                        }
                    }

                    // รีเฟรช DataGridView เพื่อให้ข้อมูลอัปเดต
                    bs?.ResetBindings(false);
                    dtg_regular.Refresh();
                }
            }

            UpdateRecordButtonMode();

            // รีเซ็ตสถานะ
            //LowLevelKeyboardHook.IsEditingValue = false;
            //_hasTextChanged = false;
            //_isKeyboardInputDetected = false;

        }

        private void CalculateTotalJudge()
        {
            foreach (DataRow dtRow in originalDataTable.Rows)
            {
                //if (!row.IsNewRow)
                //{
                    // ถ้ามีแถวใดมี Point_Judge = 0 ให้ Total_Judge เป็น 0 ทั้งหมด
                    if (dtRow["POINT_JUDGE"] != null && dtRow["POINT_JUDGE"].ToString() == "0")
                    {
                        SetTotalJudge(0);
                        return;
                    }
                //}
            }
            // ถ้าทุกแถวเป็น 1 ให้ Total_Judge เป็น 1
            SetTotalJudge(1);
        }

        private void SetTotalJudge(int value)
        {
            foreach (DataRow dtRow in originalDataTable.Rows)
            {
                //if (!row.IsNewRow)
                //{
                dtRow["TOTAL_JUDGE"] = value;
                //}
            }
        }

        private void bt_confirmCavity_Click(object sender, EventArgs e)
        {
            if (!RequiresCavityInput())
            {
                return;
            }

            if (!InspectionDraft.EnsureLotNoSelected(cb_lotNo))
            {
                return;
            }

            dtg_cavity.EndEdit();

            // ตรวจสอบว่าจำนวนเป็นเลขตั้งแต่ 0 ขึ้นไปทุกแถว
            int totalQty = 0;
            foreach (DataGridViewRow row in dtg_cavity.Rows)
            {
                if (row.IsNewRow) continue;

                if (int.TryParse(row.Cells["SAMPLING_QTY"].Value?.ToString(), out int qty) && qty >= 0)
                {
                    // ชิ้นผ่าแนวตั้งกับแนวนอนวัดคนละจุด ต้องเก็บเป็นคู่ ไม่งั้นจุดวัดจะไม่ครบชุด
                    // cavity ที่ไม่มีใน lot กรอก 0 ได้ แล้วไปเพิ่มคู่ที่ cavity อื่นให้ยอดรวมครบ (เช่น E=4 F=0 G=4 H=0)
                    if (IsSplitPieceMCode() && qty % SplitPiecesPerSet != 0)
                    {
                        MessageBox.Show($"{SplitPieceMCode} ต้องกรอกเป็นคู่ต่อ Cavity (0, 2, 4, ...)\n" +
                            "(แต่ละคู่ : ชิ้นแรกผ่าแนวตั้ง / ชิ้นที่สองผ่าแนวนอน)", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    totalQty += qty;
                }
                else
                {
                    MessageBox.Show("กรุณากรอกจำนวน Cavity เป็นตัวเลขตั้งแต่ 0 ขึ้นไปทุกแถว!", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            int expectedQty = GetTotalCavitySamplingQty();

            // ตรวจสอบว่าผลรวมตรงกับที่ต้องการ
            if (totalQty != expectedQty)
            {
                MessageBox.Show(
                    $"ผลรวมของ QTY ต้องได้ {expectedQty}  (ปัจจุบัน: {totalQty})",
                    "Warning",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            // ล็อก dtg_cavity ไม่ให้แก้ไขข้อมูล
            dtg_cavity.ReadOnly = true;

            GenerateDataTableRegular(dtg_cavity, 0);

            // ร่างที่ยอดรวม cavity ไม่ตรงตอนเปิดหน้า จะเติมค่าวัดให้ตอนนี้แทน
            ApplyDraftValues();

            UpdateRecordButtonMode();
        }

        // SHIN005-01 วัดแบบผ่าชิ้นงาน เก็บเป็นคู่ แต่ละชิ้นในคู่วัดคนละชุดจุด (QA อธิบาย 2026-11-02)
        //   ชิ้นที่ 1 : วัดทั้งชิ้น ⑨⑩⑪ แล้วผ่าแนวตั้งวัด ⑥⑦⑬ ด้าน PET/Y  = POINT_ORDER 1-9
        //   ชิ้นที่ 2 : ชิ้นใหม่ผ่าแนวนอน วัด ⑧⑫ ด้านบน/ล่าง             = POINT_ORDER 10-13
        // ปกติ cavity ละ 1 คู่ แต่ lot ที่มาไม่ครบทุก cavity ให้กรอก 0 แล้วเพิ่มคู่ที่ cavity อื่นแทน
        // ลำดับจุดอ้างอิง DatabaseScripts/20260826_fix_shin005_01_regular_points.sql
        // มี M-Code เดียวที่วัดแบบนี้ จึงผูกไว้ตรงนี้แทนการเพิ่มคอลัมน์ใน master
        // internal เพราะ ExportExcell ใช้ตัดสินใจจัดคอลัมน์ในใบรายงานด้วย
        internal const string SplitPieceMCode = "SHIN005-01";
        private const int SplitPiecesPerSet = 2;
        private const int SplitPieceFirstPieceLastPoint = 9;

        private bool IsSplitPieceMCode()
        {
            return string.Equals(propQA.M_CODE?.Trim(), SplitPieceMCode, StringComparison.OrdinalIgnoreCase);
        }

        // เลขชิ้น (SAMPLE) ของ SHIN005-01 นับตามลำดับที่หยิบชิ้นงาน : ชิ้นผ่าแนวตั้งของทุกคู่ได้เลขก่อน แล้วต่อด้วยชิ้นผ่าแนวนอน
        //   ครบทุก cavity  E=2 F=2 G=2 H=2  →  ตั้ง E F G H = 1-4 , นอน E F G H = 5-8
        //   มาไม่ครบ       E=4 F=0 G=4 H=0  →  ตั้ง E G E G = 1-4 , นอน E G E G = 5-8
        // key = (ลำดับ cavity ในตาราง, ชิ้นที่เท่าไรของ cavity นั้น นับจาก 0)
        private Dictionary<(int cavityIndex, int pieceIndex), int> BuildSplitPieceSampleNos(DataGridView dtgCavity)
        {
            List<int> qtys = dtgCavity.Rows.Cast<DataGridViewRow>()
                .Where(r => !r.IsNewRow)
                .Select(r => Convert.ToInt32(r.Cells["SAMPLING_QTY"].Value))
                .ToList();

            var sampleNos = new Dictionary<(int cavityIndex, int pieceIndex), int>();
            int maxPairs = qtys.Count == 0 ? 0 : (qtys.Max() + SplitPiecesPerSet - 1) / SplitPiecesPerSet;
            int nextNo = 1;

            for (int pieceInPair = 0; pieceInPair < SplitPiecesPerSet; pieceInPair++)
            {
                for (int pair = 0; pair < maxPairs; pair++)
                {
                    for (int cavity = 0; cavity < qtys.Count; cavity++)
                    {
                        int pieceIndex = (pair * SplitPiecesPerSet) + pieceInPair;
                        if (pieceIndex < qtys[cavity])
                        {
                            sampleNos[(cavity, pieceIndex)] = nextNo++;
                        }
                    }
                }
            }

            return sampleNos;
        }

        // pieceNo = ชิ้นที่ 1 (ผ่าแนวตั้ง) หรือ 2 (ผ่าแนวนอน) ของคู่
        private bool IsPointMeasuredOnPiece(DataRow measureRow, int pieceNo)
        {
            if (!IsSplitPieceMCode())
            {
                return true;
            }

            int pointOrder = Convert.ToInt32(measureRow["POINT_ORDER"]);

            return pieceNo == 1
                ? pointOrder <= SplitPieceFirstPieceLastPoint
                : pointOrder > SplitPieceFirstPieceLastPoint;
        }

        private bool RequiresCavityInput()
        {
            int.TryParse(propQA.CAVITY_QTY?.Trim(), out int cavityQty);
            return propQA.SAMPLING_TYPE == "4"
                || (propQA.SAMPLING_TYPE == "3" && cavityQty > 0);
        }

        // ยอดรวมที่ต้องเก็บทั้งใบ = ผลรวมของ SAMPLING_QTY ทุก cavity
        // Type 4 : Sampling_Qty ใน master เป็นจำนวน "ต่อ cavity" ต้องคูณจำนวน cavity เอง
        // Type 3 : ยกพื้นเป็น cavityQty x qtyPerCavity ไปแล้วตอนเลือกใบ (userControlSelectRegular.cs:327) ห้ามคูณซ้ำ
        private int GetTotalCavitySamplingQty()
        {
            int.TryParse(propQA.SAMPLING_QTY?.Trim(), out int samplingQty);

            if (propQA.SAMPLING_TYPE != "4")
            {
                return samplingQty;
            }

            int.TryParse(propQA.CAVITY_QTY?.Trim(), out int cavityQty);

            return cavityQty > 0 ? samplingQty * cavityQty : samplingQty;
        }

        // ข้อความหัวกรอบ Cavity : บอก user ว่าต้องเก็บ cavity ละกี่ตัว
        // อ้างอิง readout ชุดเดียวกับ DatabaseScripts/20260826_fix_shin005_01_sampling.sql:68-74
        // type 4 = cavity ละเท่านี้เป๊ะ , type 3 = cavity ละอย่างน้อยเท่านี้ (ยอดรวมอาจถูกยกขึ้นตามตาราง AQL)
        private string GetCavityRuleText()
        {
            // ไม่ได้ตั้งจำนวนต่อ cavity ไว้ ก็ไม่มีกฎอะไรจะบอก ปล่อยหัวกรอบว่างดีกว่าโชว์คำว่า Cavity ลอย ๆ
            if (!int.TryParse(propQA.SAMPLING_QTY_PER_CAVITY?.Trim(), out int perCavity) || perCavity <= 0)
            {
                return string.Empty;
            }

            string unit = perCavity == 1 ? "Pc." : "Pcs.";

            return propQA.SAMPLING_TYPE == "4"
                ? $"Cavity : {perCavity} {unit}/Cavity"
                : $"Cavity : >= {perCavity} {unit}/Cavity";
        }

        // ฟังก์ชันแสดงเฉพาะแถวที่เป็น POINT_ORDER ของหน้าปัจจุบัน
        private void ShowPage(int page)
        {
            bindingSource.Filter = $"POINT_ORDER = '{page}'"; // กรองเฉพาะแถวที่มี POINT_ORDER ตรงกับหน้า
            lb_page.Text = $"{page}/{totalPages}"; // แสดงหน้า (1/8)
        }

        private void UpdateGrid()
        {
            if (originalDataTable == null) return;

            // กรองข้อมูลจาก DataTable เดิมตาม POINT_ORDER ปัจจุบัน
            var filteredData = originalDataTable.AsEnumerable()
                .Where(row => Convert.ToInt32(row["POINT_ORDER"]) == currentPage);

            if (filteredData.Any())
            {
                bindingSource.DataSource = filteredData.CopyToDataTable();
            }
            else
            {
                bindingSource.DataSource = new DataTable(); // ถ้าไม่มีข้อมูลให้ตั้งเป็น DataTable เปล่า
            }

            dtg_regular.DataSource = bindingSource;

            // อัปเดต Label แสดงสถานะ
            lb_page.Text = $"Page {currentPage} / {totalPages}";

            // ปิดการใช้งานปุ่ม Prev / Next ถ้าถึงขอบ
            bt_prev.Enabled = currentPage > 1;
            bt_next.Enabled = currentPage < totalPages;
        }

        private void dtg_cavity_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {

            if (e.ColumnIndex == dtg_cavity.Columns["SAMPLING_QTY"].Index)
            {
                string value = e.FormattedValue?.ToString();
                if (string.IsNullOrWhiteSpace(value) || !int.TryParse(value, out int qty) || qty < 0)
                {
                    e.Cancel = true; // ยกเลิกการออกจากเซลล์โดยไม่แสดงข้อความ
                }
            }
        }

        private void GenerateDataTableRegular(DataGridView dtgCavity, int sampQty)
        {
            dtg_regular.CellEndEdit -= dtg_regular_CellEndEdit;
            dtg_regular.CellValidating -= dtg_regular_CellValidating;
           
            dtg_regular.CellFormatting -= dtg_regular_CellFormatting;
            dtg_regular.CellFormatting += dtg_regular_CellFormatting;

            DataTable dtAllSum = new DataTable();

            if (dtgCavity != null)
            {
                dtAllSum.Columns.Add("CAVITY_NAME", typeof(string)); // ใช้เฉพาะ Code B
            }

            dtAllSum.Columns.Add("SAMPLING_NO", typeof(int));
            dtAllSum.Columns.Add("POINT_ORDER", typeof(string));
            dtAllSum.Columns.Add("POINT_CAL", typeof(string));
            dtAllSum.Columns.Add("EQUIPMENT_SERIAL", typeof(string));
            dtAllSum.Columns.Add("EQUIPMENT_TYPE", typeof(string));
            dtAllSum.Columns.Add("EQUIPMENT_NAME", typeof(string));
            dtAllSum.Columns.Add("POINT_NAME", typeof(string));
            dtAllSum.Columns.Add("VALUE", typeof(string));
            dtAllSum.Columns.Add("CRITERIA_MIN", typeof(decimal));
            dtAllSum.Columns.Add("CRITERIA_MAX", typeof(decimal));
            dtAllSum.Columns.Add("JUDGE_TYPE", typeof(string));
            dtAllSum.Columns.Add("POINT_JUDGE", typeof(string));
            dtAllSum.Columns.Add("TOTAL_JUDGE", typeof(string));

            int qtySampCounter = 1;

            if (dtgCavity == null)
            {
                for (int i = 0; i < sampQty; i++)
                {
                    int qtySampNo = qtySampCounter++;

                    foreach (DataRow measureRow in propQA.dtRegEq.Rows)
                    {
                        dtAllSum.Rows.Add(
                            qtySampNo,
                            measureRow["POINT_ORDER"].ToString(),
                            measureRow["POINT_CAL"].ToString(),
                            null,
                            measureRow["EQUIPMENT_TYPE"].ToString(),
                            measureRow["EQUIPMENT_NAME"].ToString(),
                            measureRow["POINT_NAME"].ToString(),
                            null,
                            Convert.ToDecimal(measureRow["CRITERIA_MIN"]),
                            Convert.ToDecimal(measureRow["CRITERIA_MAX"]),
                            GetJudgeType(measureRow),
                            null, null
                        );
                    }
                }
            }
            else
            {
                int cavityIndex = 0;

                // SHIN005-01 ใช้เลขชิ้นตามลำดับที่หยิบ (ดู BuildSplitPieceSampleNos)
                // M-Code อื่นนับครบทีละ cavity : E E F F ... = 1 2 3 4 ...
                var splitSampleNos = IsSplitPieceMCode() ? BuildSplitPieceSampleNos(dtgCavity) : null;

                foreach (DataGridViewRow row in dtgCavity.Rows)
                {
                    if (row.IsNewRow) continue;

                    string name = row.Cells["CAVITY_NAME"].Value.ToString();
                    int qty = Convert.ToInt32(row.Cells["SAMPLING_QTY"].Value);

                    for (int i = 0; i < qty; i++)
                    {
                        int qtySampNo = splitSampleNos != null
                            ? splitSampleNos[(cavityIndex, i)]
                            : qtySampCounter++;

                        foreach (DataRow measureRow in propQA.dtRegEq.Rows)
                        {
                            if (!IsPointMeasuredOnPiece(measureRow, (i % SplitPiecesPerSet) + 1))
                            {
                                continue;
                            }

                            dtAllSum.Rows.Add(
                                name,
                                qtySampNo,
                                measureRow["POINT_ORDER"].ToString(),
                                measureRow["POINT_CAL"].ToString(),
                                null,
                                measureRow["EQUIPMENT_TYPE"].ToString(),
                                measureRow["EQUIPMENT_NAME"].ToString(),
                                measureRow["POINT_NAME"].ToString(),
                                null,
                                Convert.ToDecimal(measureRow["CRITERIA_MIN"]),
                                Convert.ToDecimal(measureRow["CRITERIA_MAX"]),
                                GetJudgeType(measureRow),
                                null, null
                            );
                        }
                    }

                    cavityIndex++;
                }
            }

            dtg_regular.DataSource = dtAllSum;

            // ซ่อนคอลัมน์ที่ไม่ต้องการแสดง
            string[] hiddenColumns = { "POINT_CAL", "POINT_ORDER", "EQUIPMENT_TYPE", "POINT_JUDGE", "TOTAL_JUDGE", "JUDGE_TYPE" };
            foreach (var col in hiddenColumns)
            {
                if (dtg_regular.Columns.Contains(col))
                {
                    dtg_regular.Columns[col].Visible = false;
                }
            }

            // บันทึกข้อมูลต้นฉบับ
            originalDataTable = (DataTable)dtg_regular.DataSource;
            bindingSource.DataSource = originalDataTable;
            dtg_regular.DataSource = bindingSource;

            // ทำให้คอลัมน์ที่ไม่ใช่ "VALUE" และ "EQUIPMENT_SERIAL" เป็น ReadOnly
            foreach (DataGridViewColumn column in dtg_regular.Columns)
            {
                column.ReadOnly = (column.Name != "VALUE" && column.Name != "EQUIPMENT_SERIAL");
            }

            // เปลี่ยน HeaderText
            if (dtg_regular.Columns.Contains("CAVITY_NAME")) dtg_regular.Columns["CAVITY_NAME"].HeaderText = "CAV.";
            if (dtg_regular.Columns.Contains("SAMPLING_NO")) dtg_regular.Columns["SAMPLING_NO"].HeaderText = "SAMPLE";
            if (dtg_regular.Columns.Contains("POINT_NAME")) dtg_regular.Columns["POINT_NAME"].HeaderText = "CHECKPOINT";
            if (dtg_regular.Columns.Contains("EQUIPMENT_SERIAL")) dtg_regular.Columns["EQUIPMENT_SERIAL"].HeaderText = "EQ_SN";

            // ช่อง EQ_SN ให้เลือกจาก S/N ที่มีอยู่แล้ว แทนการพิมพ์เองซึ่งทำให้ master มีค่าซ้ำ
            EquipmentSerialColumn.Apply(dtg_regular, conQA.EquipmentSerialList());
            if (dtg_regular.Columns.Contains("EQUIPMENT_NAME")) dtg_regular.Columns["EQUIPMENT_NAME"].HeaderText = "EQ_NAME ";
            if (dtg_regular.Columns.Contains("CRITERIA_MIN"))
            {
                dtg_regular.Columns["CRITERIA_MIN"].HeaderText = "MIN";
                dtg_regular.Columns["CRITERIA_MIN"].DefaultCellStyle.Format = NumberDisplay.GridFormat;
            }
            if (dtg_regular.Columns.Contains("CRITERIA_MAX"))
            {
                dtg_regular.Columns["CRITERIA_MAX"].HeaderText = "MAX";
                dtg_regular.Columns["CRITERIA_MAX"].DefaultCellStyle.Format = NumberDisplay.GridFormat;
            }

            // ตรวจสอบว่า VALUE ควรเป็น ComboBox หรือไม่
            //dtg_regular.CellFormatting += (sender, e) =>
            //{
            //    if (dtg_regular.Columns[e.ColumnIndex].Name == "VALUE")
            //    {
            //        double minValue = Convert.ToDouble(dtg_regular.Rows[e.RowIndex].Cells["CRITERIA_MIN"].Value);
            //        double maxValue = Convert.ToDouble(dtg_regular.Rows[e.RowIndex].Cells["CRITERIA_MAX"].Value);

            //        if (minValue == 1 && maxValue == 1)
            //        {
            //            // ใช้ ComboBoxColumn
            //            DataGridViewComboBoxCell comboBoxCell = new DataGridViewComboBoxCell();
            //            comboBoxCell.DataSource = new List<KeyValuePair<string, string>>()
            //            {
            //                new KeyValuePair<string, string>("", ""), // Null ค่าเป็นช่องว่าง
            //                new KeyValuePair<string, string>("0", "NG"),
            //                new KeyValuePair<string, string>("1", "OK")
            //            };
            //            comboBoxCell.ValueMember = "Key";
            //            comboBoxCell.DisplayMember = "Value";

            //            dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] = comboBoxCell;
            //        }
            //        else
            //        {
            //            // ใช้ TextBoxColumn
            //            DataGridViewTextBoxCell textBoxCell = new DataGridViewTextBoxCell();
            //            textBoxCell.Value = dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
            //            dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] = textBoxCell;
            //        }
            //    }
            //};

            // คำนวณจำนวน POINT_ORDER ที่มีทั้งหมด
            totalPages = originalDataTable.AsEnumerable()
                .Select(row => row["POINT_ORDER"].ToString())
                .Distinct()
                .Count();

            ShowPage(currentPage);

            dtg_regular.CellEndEdit += dtg_regular_CellEndEdit;
            dtg_regular.EditingControlShowing += (s2, e2) => EquipmentSerialColumn.HandleEditingControlShowing(dtg_regular, e2);
            dtg_regular.DataError += (s2, e2) => EquipmentSerialColumn.HandleDataError(dtg_regular, e2);
            dtg_regular.CellValidating += dtg_regular_CellValidating;
            // dtg_regular.EditingControlShowing += dtg_regular_EditingControlShowing;


            // เพิ่มบรรทัดนี้หลังจากตั้งค่า DataSource
            dtg_regular.ClearSelection();
            dtg_regular.CurrentCell = null;

            // ปิดการโฟกัสอัตโนมัติ
            dtg_regular.TabStop = false;

        }




        // บอกผู้ตรวจตอน Save ว่ายังขาดอะไร จะได้กลับมาทำต่อถูกจุด คืน null ถ้าครบแล้ว
        private string DescribeEmptyInput()
        {
            // ต้องเลือก Lot ก่อนถึงจะกรอกช่องอื่นได้ จึงบอกเรื่อง Lot ก่อน
            if (!HasLotNo())
            {
                return InspectionDraft.MissingLotNoText;
            }

            if (originalDataTable == null)
            {
                return "ยังไม่ได้ Confirm Cavity";
            }

            if (TryFindEmptyInputCell(originalDataTable, out DataRow row, out DataColumn column))
            {
                // ดึงหมายเลขหน้า (POINT_ORDER)
                int pageNumber = row["POINT_ORDER"] != DBNull.Value ? Convert.ToInt32(row["POINT_ORDER"]) : 0;

                // ดึงค่า Sampling No (อ้างอิงแทน Row Index)
                string samplingNo = row["SAMPLING_NO"] != DBNull.Value ? row["SAMPLING_NO"].ToString() : "N/A";

                string columnName = column.ColumnName == "EQUIPMENT_SERIAL" ? "EQ_SN" : column.ColumnName;

                return $"ช่องว่างถัดไป : หน้า {pageNumber}, Sample {samplingNo}, คอลัมน์ {columnName}";
            }

            return null;
        }

        // หาช่องแรกที่ยังว่าง ใช้ทั้งตอนบอกผู้ตรวจ และตอนตัดสินว่าปุ่มเป็น Record Data หรือ Save and Continue
        // เช็คทุกคอลัมน์เหมือนเดิม รวม POINT_JUDGE ด้วย เพราะค่าที่พิมพ์ผิดรูปแบบจะทำให้ POINT_JUDGE ว่าง
        // ช่องที่กำลังพิมพ์อยู่ใช้ค่าที่พิมพ์ (GetValueAfterEdit) ปุ่มจะได้เปลี่ยนทันทีโดยไม่ต้องกด Enter
        private bool TryFindEmptyInputCell(DataTable table, out DataRow emptyRow, out DataColumn emptyColumn)
        {
            DataRow editingRow = null;
            bool editingValidNumber = false;

            if (InspectionDraft.TryGetPendingEdit(dtg_regular, out DataGridViewCell editingCell, out string editingValue)
                && dtg_regular.Columns[editingCell.ColumnIndex].Name == "VALUE")
            {
                editingRow = (editingCell.OwningRow?.DataBoundItem as DataRowView)?.Row;
                editingValidNumber = decimal.TryParse(editingValue, out _);
            }

            foreach (DataRow row in table.Rows)
            {
                foreach (DataColumn column in table.Columns)
                {
                    object value = InspectionDraft.GetValueAfterEdit(dtg_regular, row, column.ColumnName);

                    // ผลตัดสินจะถูกคิดตอนกด Enter (dtg_regular_CellValueChanged) ถ้าค่าที่กำลังพิมพ์เป็นตัวเลข ถือว่ามีผลแล้ว
                    // TOTAL_JUDGE ถูกเขียนทุกแถวพร้อมกัน (CalculateTotalJudge) จึงนับทุกแถว
                    if (editingValidNumber
                        && ((column.ColumnName == "POINT_JUDGE" && row == editingRow) || column.ColumnName == "TOTAL_JUDGE"))
                    {
                        continue;
                    }

                    if (value == null || value == DBNull.Value || string.IsNullOrWhiteSpace(value.ToString()))
                    {
                        emptyRow = row;
                        emptyColumn = column;
                        return true;
                    }
                }
            }

            emptyRow = null;
            emptyColumn = null;
            return false;
        }

        private bool IsDataGridViewValid(DataGridView dtg)
        {
            foreach (DataGridViewRow row in dtg.Rows)
            {
                // ข้ามแถวใหม่ที่ยังไม่เพิ่มข้อมูล (AllowUserToAddRows = true)
                if (row.IsNewRow) continue;

                foreach (DataGridViewCell cell in row.Cells)
                {
                    // ตรวจสอบค่าในเซลล์
                    if (cell.Value == null || string.IsNullOrWhiteSpace(cell.Value.ToString()))
                    {
                        CustomMsgBoxBase.ShowCustomMessageBox($"พบเซลล์ว่างในแถวที่ {row.Index + 1} คอลัมน์ {dtg.Columns[cell.ColumnIndex].HeaderText}", "คำเตือน", CustomMsgBoxBase.MessageBoxIconType.Warning);
                        dtg.CurrentCell = cell; // ตั้งค่าให้เซลล์ที่ว่างเป็น Active
                        return false;
                    }
                }
            }
            return true;
        }

        private void dtg_cavity_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (dtg_cavity.CurrentCell.ColumnIndex == dtg_cavity.Columns["SAMPLING_QTY"].Index)
            {

                if (e.Control is TextBox textBox)
                {
                    // ลบ Event เดิม (ถ้ามี) เพื่อป้องกันการซ้ำซ้อน
                    textBox.KeyPress -= TextBox_KeyPress;

                    // เพิ่ม Event ใหม่
                    textBox.KeyPress += TextBox_KeyPress;
                }


            }

        }

        private void TextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (dtg_cavity.CurrentCell.ColumnIndex == dtg_cavity.Columns["SAMPLING_QTY"].Index)
            {
                // อนุญาตเฉพาะตัวเลขและปุ่มควบคุม (เช่น Backspace, Delete)
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true; // ยกเลิกอักขระที่ไม่ใช่ตัวเลข
                }
            }
        }

        private void bt_back_Click(object sender, EventArgs e)
        {
            // ไม่เก็บร่างให้เอง (เก็บเฉพาะตอนกด Record Data) แต่ถามก่อนถ้ามีค่าที่ยังไม่ได้ Record
            if (!ConfirmLeave()) return;

            propQA.inProcStatus = ((int)ProcStatus.Unfinished).ToString();
            propQA.reportStatus = ((int)ProcStatus.Unfinished).ToString();

            if (!conQA.UpdateStatus(propQA))
            {
                MessageBox.Show("ไม่สามารถเปลี่ยนสถานะกลับเป็น Unfinished ได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            if (!conQA.DeleteReportActive(propQA))
            {
                MessageBox.Show("ไม่สามารถเพิ่ม report no กับ IP ได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            bt_reg_Click();
        }

        public void bt_reg_Click()
        {

            //string mutexKey = $"Global\\ReportLock_{propQA.Report_No}_{propQA.process}";
            //parent?.ReleaseReportMutex(mutexKey);

            userControlSelectRegular usrConSelectReg = new userControlSelectRegular()
            {
                Dock = DockStyle.Fill,
                propQA = new QAdataProperty()
            };

            usrConSelectReg.Dock = DockStyle.Fill;
            usrConSelectReg.propQA = new QAdataProperty();

            usrConSelectReg.propQA.labelProcess = "Select Report for : Regular Check";
            usrConSelectReg.propQA.process = "Regular_Check";
            usrConSelectReg.propQA.prevProcess = "Packing_Check";

            DataTable dt = new DataTable();

            dt = conQA.SearchForOpRegular(usrConSelectReg.propQA);
            usrConSelectReg.propQA.dtgRawMat = new DataGridView();

            // แก้ไขค่าในคอลัมน์ "Status" หากเป็น null ให้แทนด้วย "Ready"
            foreach (DataRow row in dt.Rows)
            {
                if (row["Status"] == DBNull.Value || string.IsNullOrWhiteSpace(row["Status"].ToString()))
                {
                    row["Status"] = "READY";
                }
            }

            usrConSelectReg.propQA.dtgRawMat.DataSource = dt;

            var parentForm = this.FindForm() as frmMain;
            parentForm?.ControlBackLevel(employee);

            Form mainForm = this.FindForm();

            if (mainForm != null)
            {
                Control[] foundPanels = mainForm.Controls.Find("panelMain", true);
                //Control[] foundPanels = this.Controls.Find("panelMain", true);

                if (foundPanels.Length > 0 && foundPanels[0] is Panel panelMain)
                {
                    // เคลียร์และเพิ่ม UserControl ใหม่
                    
                    panelMain.Controls.Clear();
                    panelMain.Controls.Add(usrConSelectReg);
                    usrConSelectReg.BringToFront();
                }
                else
                {
                    MessageBox.Show("ไม่พบ หน้าจอหลัก panelMain", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            //else
            //{
            //    Control[] foundPanels = mainForm.Controls.Find("panelMain", true);
            //    //Control[] foundPanels = this.Controls.Find("panelMain", true);

            //    if (foundPanels.Length > 0 && foundPanels[0] is Panel panelMain)
            //    {
            //        // เคลียร์และเพิ่ม UserControl ใหม่

            //        panelMain.Controls.Clear();
            //        panelMain.Controls.Add(usrConSelectReg);
            //        usrConSelectReg.BringToFront();
            //    }
            //    else
            //    {
            //        MessageBox.Show("ไม่พบ หน้าจอหลัก panelMain", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            //    }
            //}


        }

        private void bt_prev_Click(object sender, EventArgs e)
        {
            if (currentPage > 1)
            {
                currentPage--;
                ShowPage(currentPage);
                //UpdateGrid();
            }
        }

        private void bt_next_Click(object sender, EventArgs e)
        {
            if (currentPage < totalPages)
            {
                currentPage++;
                ShowPage(currentPage);
            }
        }

        //private void dtg_regular_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        //{
        //    DataGridViewTextBoxEditingControl textBox = e.Control as DataGridViewTextBoxEditingControl;
        //    if (textBox != null)
        //    {
        //        // ตรวจสอบคอลัมน์ที่ต้องการเปลี่ยนเป็น ComboBox
        //        int columnIndex = dtg_regular.CurrentCell.ColumnIndex;
        //        if (dtg_regular.Columns[columnIndex].Name == "VALUE")
        //        {
        //            // เปลี่ยนเป็น ComboBox
        //            DataGridViewComboBoxCell comboBoxCell = new DataGridViewComboBoxCell();
        //            comboBoxCell.DataSource = new List<KeyValuePair<string, string>>()
        //    {
        //        new KeyValuePair<string, string>("", null),
        //        new KeyValuePair<string, string>("NG", "0"),
        //        new KeyValuePair<string, string>("OK", "1")
        //    };
        //            comboBoxCell.DisplayMember = "Key";
        //            comboBoxCell.ValueMember = "Value";

        //            // แทนที่เซลล์ แต่ต้องใช้ BeginInvoke เพื่อป้องกัน StackOverflow
        //            this.BeginInvoke((MethodInvoker)delegate
        //            {
        //                dtg_regular.Rows[dtg_regular.CurrentCell.RowIndex].Cells[columnIndex] = comboBoxCell;
        //            });
        //        }
        //    }
        //}

        /// <summary>ค่าตั้งจากหน้า Setting ไม่มีก็ถือว่าวัดเป็นตัวเลขตามค่าเริ่มต้นของคอลัมน์</summary>
        private static string GetJudgeType(DataRow measureRow)
        {
            if (!measureRow.Table.Columns.Contains(Utilities.PointJudgeType.ColumnName))
            {
                return Utilities.PointJudgeType.Numeric.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return measureRow[Utilities.PointJudgeType.ColumnName]?.ToString();
        }

        private void dtg_regular_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (dtg_regular.Columns[e.ColumnIndex].Name == "VALUE")
            {
                // ตรวจสอบว่าข้อมูลใน CRITERIA_MIN และ CRITERIA_MAX มีค่า
                if (dtg_regular.Rows[e.RowIndex].Cells["CRITERIA_MIN"].Value != null &&
                    dtg_regular.Rows[e.RowIndex].Cells["CRITERIA_MAX"].Value != null)
                {
                    decimal minValue = Convert.ToDecimal(dtg_regular.Rows[e.RowIndex].Cells["CRITERIA_MIN"].Value);

                    // อ่านจากค่าที่ตั้งไว้ ไม่เดาจากเกณฑ์ ดู Utilities/PointJudgeType.cs
                    if (Utilities.PointJudgeType.IsPassFail(dtg_regular.Rows[e.RowIndex]))
                    {
                        // ตรวจสอบว่าเซลล์ VALUE ยังไม่ใช่ ComboBoxCell
                        if (!(dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] is DataGridViewComboBoxCell))
                        {
                            DataGridViewComboBoxCell comboBoxCell = new DataGridViewComboBoxCell();
                            // OK เก็บค่าที่อยู่ในเกณฑ์พอดี NG เก็บค่าที่ต่ำกว่าเกณฑ์ 1 หน่วย
                            // ตอนตัดสิน POINT_JUDGE ใช้ value >= min && value <= max จะได้ถูกทั้งคู่
                            // ไม่ว่าเกณฑ์จะตั้งไว้ที่ 1/1 หรือเลขอื่น
                            string okValue = minValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            string ngValue = (minValue - 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

                            comboBoxCell.DataSource = new List<KeyValuePair<string, string>>()
                    {
                        new KeyValuePair<string, string>("", ""),  // ช่องว่าง
                        new KeyValuePair<string, string>(ngValue, "NG"),
                        new KeyValuePair<string, string>(okValue, "OK")
                    };
                            comboBoxCell.ValueMember = "Key";
                            comboBoxCell.DisplayMember = "Value";

                            // ใช้ BeginInvoke เพื่อหลีกเลี่ยงการเรียก CellFormatting ซ้ำ
                            this.BeginInvoke((MethodInvoker)delegate
                            {
                                // ตรวจสอบว่า RowIndex และ ColumnIndex ไม่เกินขอบเขตของ DataGridView
                                if (e.RowIndex >= 0 && e.RowIndex < dtg_regular.Rows.Count &&
                                    e.ColumnIndex >= 0 && e.ColumnIndex < dtg_regular.Columns.Count)
                                {
                                    dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] = comboBoxCell;
                                }
                            });
                        }
                    }
                    else
                    {
                        // ถ้าไม่ตรงเงื่อนไข ให้ใช้ TextBoxCell
                        if (!(dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] is DataGridViewTextBoxCell))
                        {
                            DataGridViewTextBoxCell textBoxCell = new DataGridViewTextBoxCell();
                            textBoxCell.Value = dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;
                            this.BeginInvoke((MethodInvoker)delegate
                            {
                                dtg_regular.Rows[e.RowIndex].Cells[e.ColumnIndex] = textBoxCell;
                            });
                        }
                    }
                }
            }

        }

        //private void userControlRegular_ParentChanged(object sender, EventArgs e)
        //{
        //    RequestReleaseMutex?.Invoke($"Global\\ReportLock_{propQA.Report_No}_{propQA.process}");
        //}

        //// เมธอดสำหรับปล่อย Mutex
        //private void ReleaseReportMutex(string mutexKey)
        //{
        //    if (!string.IsNullOrEmpty(currentMutexKey) && mainForm != null)
        //    {
        //        mainForm.ReleaseReportMutex(currentMutexKey);
        //        currentMutexKey = null; // รีเซ็ต mutexKey
        //    }
        //}

        //protected override void Dispose(bool disposing)
        //{
        //    if (disposing)
        //    {
        //        if (components != null)
        //        {
        //            components.Dispose();
        //        }
        //        string mutexKey = $"Global\\ReportLock_{propQA.Report_No}_{propQA.process}";
        //        RequestReleaseMutex?.Invoke(mutexKey);
        //    }
        //    base.Dispose(disposing);
      
        //}

        private void dtg_regular_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {

            foreach (DataGridViewRow row in dtg_regular.Rows)
            {
                // ตรวจสอบว่ามีค่าใน VALUE และ POINT_JUDGE หรือไม่
                if (row.Cells["VALUE"].Value != null &&
                    !string.IsNullOrWhiteSpace(row.Cells["VALUE"].Value.ToString()) &&
                    row.Cells["POINT_JUDGE"].Value != null &&
                    row.Cells["POINT_JUDGE"].Value.ToString() == "0")
                {
                    row.DefaultCellStyle.BackColor = Color.Red; // เปลี่ยนสีเป็นแดงถ้า POINT_JUDGE = "0"
                }
                else
                {
                    row.DefaultCellStyle.BackColor = Color.White; // คืนสีพื้นหลังเป็นสีขาว (หรือสีปกติ)
                }
            }
        }

        //private void dtg_regular_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        //{
        //    if (dtg_regular.CurrentCell.ColumnIndex == dtg_regular.Columns["VALUE"].Index)
        //    {
               

        //        if (e.Control is TextBox textBox)
        //        {
        //            textBox.Leave -= TextBox_Leave;
        //            textBox.TextChanged -= TextBox_TextChanged;

        //            textBox.Leave += TextBox_Leave;
        //            textBox.TextChanged += TextBox_TextChanged;
        //        }
        //    }
        //}

        //private void TextBox_Leave(object sender, EventArgs e)
        //{
           
        //        Console.WriteLine($"Typing session ended (on leave). Duration:");
         

           
        //}

        //private void dtg_regular_CellLeave(object sender, DataGridViewCellEventArgs e)
        //{
        //    //if (dtg_regular.Columns[e.ColumnIndex].Name == "VALUE")
        //    //{
        //    //    // รีเซ็ตสถานะเมื่อออกจากเซลล์
             
        //    //}
        //}
        // next function
        //private void TextBox_TextChanged(object sender, EventArgs e)
        //{
           
        //    TextBox textBox = sender as TextBox;

            

          
        //            //_isKeyboardInputDetected = true;
        //            //MessageBox.Show("ไม่ควรพิมพ์ข้อมูลดังกล่าวด้วย keyboard", "คำเตือน", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        //            //if (textBox != null)
        //            //{
        //            //    textBox.Text = string.Empty;
        //            //}
        //            //dtg_regular.CurrentCell.Value = null;
        //            //dtg_regular.EndEdit();
                
        //}

        private void dtg_regular_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (dtg_regular.Columns[e.ColumnIndex].Name == "VALUE")
            {
                DataGridViewRow row = dtg_regular.Rows[e.RowIndex];

                // คำนวณ POINT_JUDGE เมื่อค่าเปลี่ยนแปลง
                if (row.Cells["CRITERIA_MIN"].Value != null &&
                    row.Cells["CRITERIA_MAX"].Value != null &&
                    row.Cells["VALUE"].Value != null &&
                    !DBNull.Value.Equals(row.Cells["CRITERIA_MIN"].Value) &&
                    !DBNull.Value.Equals(row.Cells["CRITERIA_MAX"].Value) &&
                    !DBNull.Value.Equals(row.Cells["VALUE"].Value))
                {
                    decimal min = Convert.ToDecimal(row.Cells["CRITERIA_MIN"].Value);
                    decimal max = Convert.ToDecimal(row.Cells["CRITERIA_MAX"].Value);
                    decimal value;

                    if (decimal.TryParse(row.Cells["VALUE"].Value.ToString(), out value))
                    {
                        row.Cells["POINT_JUDGE"].Value = (value >= min && value <= max) ? 1 : 0;
                    }
                    else
                    {
                        row.Cells["POINT_JUDGE"].Value = DBNull.Value;
                    }

                    CalculateTotalJudge();
                }
            }
        }

        private void loadstatus()
        {
            if (this.ParentForm is frmMain mainForm)
            {
                mainForm.LoadStatus();
            }
        }



        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Enter &&
                dtg_regular.ContainsFocus &&
                dtg_regular.CurrentCell != null &&
                dtg_regular.CurrentCell.OwningColumn.Name == "VALUE" &&
                dtg_regular.CurrentCell is DataGridViewTextBoxCell &&
                !dtg_regular.CurrentCell.ReadOnly)
            {
                int currentRowIndex = dtg_regular.CurrentCell.RowIndex;

                if (!dtg_regular.EndEdit())
                {
                    return true;
                }

                bindingSource.EndEdit();
                BeginInvoke(new Action(() => MoveToNextRegularValueRow(currentRowIndex)));
                return true;
            }

            if (regularImages != null && regularImages.Count > 1)
            {
                if (keyData == Keys.PageUp || keyData == Keys.PageDown)
                {
                    if (keyData == Keys.PageUp)
                    {
                        currentRegularImageIndex = (currentRegularImageIndex - 1 + regularImages.Count) % regularImages.Count;
                    }
                    else
                    {
                        currentRegularImageIndex = (currentRegularImageIndex + 1) % regularImages.Count;
                    }

                    // ลบส่วน dispose ออก เพื่อป้องกันการ dispose Image ใน list
                    // if (picbox_func.Image != null)
                    // {
                    //     picbox_func.Image.Dispose();
                    //     picbox_func.Image = null;
                    // }
                    picbox_reg.Image = regularImages[currentRegularImageIndex];

                    return true; // บอกว่าจัดการ key แล้ว ไม่ให้ไปต่อ
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void MoveToNextRegularValueRow(int currentRowIndex)
        {
            if (IsDisposed ||
                dtg_regular.IsDisposed ||
                !dtg_regular.IsHandleCreated ||
                !dtg_regular.Columns.Contains("VALUE"))
            {
                return;
            }

            for (int rowIndex = currentRowIndex + 1; rowIndex < dtg_regular.Rows.Count; rowIndex++)
            {
                DataGridViewCell valueCell = dtg_regular.Rows[rowIndex].Cells["VALUE"];
                if (!valueCell.Visible || valueCell.ReadOnly || valueCell is DataGridViewComboBoxCell)
                {
                    continue;
                }

                dtg_regular.CurrentCell = valueCell;
                dtg_regular.Focus();
                dtg_regular.BeginEdit(true);
                return;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (regularImages != null)
                {
                    foreach (var img in regularImages)
                    {
                        img?.Dispose();
                    }
                    regularImages.Clear();
                    regularImages = null;
                }
                // dispose อื่นๆ ถ้ามี
            }
            base.Dispose(disposing);
        }


    }
}
