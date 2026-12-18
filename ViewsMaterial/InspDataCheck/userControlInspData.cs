using RawMat.Controllers;
using RawMat.Property;
using RawMat.Utilities;
using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static RawMat.frmMain;
using static RawMat.Property.QAdataProperty;
using AxAcroPDFLib;
using PdfiumViewer;
using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using Microsoft.Office.Core;
using RawMat.ViewsMaterial.CustomMsg;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace RawMat.ViewsMaterial.InspDataCheck
{
    public partial class userControlInspData : UserControl, IInspectionScreen
    {
        [System.Runtime.InteropServices.DllImport("ole32.dll")]
        static extern void CoFreeUnusedLibraries();

        public event Action<UserControl> AddUserControlRequested;

        public event EventHandler BackToARequested;

        public event Action OnClose;

        public QAdataProperty propQA = new QAdataProperty();
        public QAdataControllers conQA = new QAdataControllers();
        EmployeeProperty employee = EmployeeManager.CurrentEmployee;
        imgCls imgCls = new imgCls();

        private BindingSource bindingSource = new BindingSource();
        private DataTable originalDataTable;
        private int currentPage = 1;
        private int totalPages = 1;
        private frmMain mainForm;

        private IParent parent;
        public delegate void UserControlDisposedEventHandler(object sender, string reportNo);
        public event UserControlDisposedEventHandler UserControlDisposed;
        
        private PdfRenderer pdfRenderer = new PdfRenderer();
        //private PdfDocument pdfDocument;// เพิ่มตัวแปรเพื่อเก็บ PdfDocument
        AxAcroPDF pdf_data_check = new AxAcroPDF();

        public userControlInspData()
        {

            InitializeComponent();


        }

        private void userControlData_Load(object sender, EventArgs e)
        {
            lb_reportNo.Text = "Report No. : " + propQA.Report_No;
            lb_invoice.Text = "Invoice : " + propQA.Invoice_No;
            lb_mcode.Text = propQA.M_CODE + " : " + propQA.Material_Name;
            lb_recDate.Text = "Receive Date : " + propQA.dtReceiveDate.ToString("dd-MMM-yyyy");
            lb_lotSize.Text = "Lot Size : " + propQA.Qty;

            string keepDataFolderPath = ConfigurationManager.AppSettings["KeepDataPath"];
            string baseFilePath = System.IO.Path.Combine(keepDataFolderPath, propQA.dtReceiveDate.ToString("yyyy"), propQA.dtReceiveDate.ToString("yyyyMMdd") + "_" + propQA.M_CODE);

            // ใบ Replacement ไฟล์ชื่อ yyyyMMdd_MCODE_Replacement ใบปกติ yyyyMMdd_MCODE (แบบเดียวกับ userControlRecWHPending)
            // หาเฉพาะชื่อตามประเภทใบ ไม่เจอให้ขึ้นว่าไม่พบ ห้ามไปเปิดไฟล์ของอีกประเภทแทน
            if (propQA.Invoice_No == "Replacement")
            {
                baseFilePath += "_Replacement";
            }

            LoadPreviewDocument(baseFilePath);


            // test find data

            //string text = ExtractTextFromPdf(file);

            //// ตรวจสอบว่ามีคำว่า "Manufacture" และ "SONY" หรือไม่
            //if (text.Contains(propQA.M_CODE))
            //{
            //    MessageBox.Show(propQA.M_CODE);
            //    MessageBox.Show(text);
            //}
            //else
            //{
            //    MessageBox.Show("ไม่พบคำที่ต้องการใน PDF");
            //}  

        }
    

        public static List<int> SearchPdf(string filePath, string searchText)
        {
            List<int> foundPages = new List<int>();

            using (PdfReader reader = new PdfReader(filePath))
            {
                for (int page = 1; page <= reader.NumberOfPages; page++)
                {
                    string pageText = PdfTextExtractor.GetTextFromPage(reader, page, new SimpleTextExtractionStrategy());

                    if (pageText.IndexOf(searchText, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        foundPages.Add(page);
                    }
                }
            }
            return foundPages;
        }

        public static string ExtractTextFromPdf(string pdfPath)
        {
            StringBuilder text = new StringBuilder();
            using (PdfReader reader = new PdfReader(pdfPath))
            {
                for (int page = 1; page <= reader.NumberOfPages; page++)
                {
                    text.Append(PdfTextExtractor.GetTextFromPage(reader, page));
                }
            }
            
            return text.ToString();
        }


        // หาเอกสารของรายการนี้แล้วโชว์ใน panel_pdf : เจอ PDF เปิดตรง ๆ เจอ Excel แปลงเป็น PDF ก่อน
        private async void LoadPreviewDocument(string baseFilePath)
        {
            string sourceFile = DocPreviewCls.FindDocument(baseFilePath);

            if (sourceFile == null)
            {
                DocPreviewCls.ShowMessage(panel_pdf, "ไม่พบไฟล์เอกสารของรายการนี้");
                return;
            }

            string pdfPath;

            try
            {
                // แปลง Excel ใช้เวลาหลายวินาที ทำใน background ไม่ให้หน้าจอค้าง
                DocPreviewCls.ShowMessage(panel_pdf, "กำลังเตรียมเอกสาร...");
                pdfPath = await Task.Run(() => DocPreviewCls.ToPdf(sourceFile));
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;

                DocPreviewCls.ShowMessage(panel_pdf, "เปิดเอกสารไม่สำเร็จ : " + ex.Message);
                return;
            }

            // ผู้ใช้อาจกดออกจากหน้านี้ไปแล้วระหว่างรอแปลงไฟล์
            if (IsDisposed || pdf_data_check == null)
            {
                return;
            }

            // debug : ดูว่า M_CODE ปรากฏในเอกสารหน้าไหนบ้าง (ทำก่อนเปิด viewer เพราะ viewer จะล็อกไฟล์ไว้)
            try
            {
                List<int> resultPages = SearchPdf(pdfPath, propQA.M_CODE);

                if (resultPages.Count > 0)
                {
                    Console.WriteLine($"พบคำว่า '{propQA.M_CODE}' ในหน้าที่: {string.Join(", ", resultPages)}");
                }
                else
                {
                    Console.WriteLine($"ไม่พบคำว่า '{propQA.M_CODE}'");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("อ่านข้อความจากเอกสารไม่สำเร็จ : " + ex.Message);
            }

            try
            {
                DocPreviewCls.LoadPdf(panel_pdf, pdf_data_check, pdfPath);
            }
            catch (Exception ex)
            {
                DocPreviewCls.ShowMessage(panel_pdf, "แสดงเอกสารไม่สำเร็จ : " + ex.Message);
            }
        }

        // กดเมนูอื่น / Logout โดยไม่ผ่านปุ่มย้อนกลับ : NavigationService เรียกก่อน Dispose หน้านี้ (IInspectionScreen)
        // หน้านี้ไม่มีร่าง ทำแค่ส่วนสถานะของ bt_back_Click คือตั้ง Not Finished yet + ปลดล็อกใบ
        // ไม่งั้นใบค้างเป็น Working เหมือนมีคนเปิดอยู่
        public void LeaveScreen()
        {
            InspectionDraft.ReleaseReport(conQA, propQA);
        }

        // หน้านี้ไม่มีปุ่ม Record Data ไม่มีอะไรให้ถามก่อนออก
        public bool ConfirmLeave()
        {
            return true;
        }

        private void bt_back_Click(object sender, EventArgs e)
        {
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

            pdf_data_check.Dispose();
            pdf_data_check = null;

            CoFreeUnusedLibraries(); // เรียกหลังจาก dispose

            bt_data_Click();
        }

        public void bt_data_Click()
        {
            userControlSelectInspData usrConSelectData = new userControlSelectInspData();

            usrConSelectData.Dock = DockStyle.Fill;
            usrConSelectData.propQA = new QAdataProperty();

            usrConSelectData.propQA.labelProcess = "Select Report for : Inspection Data Check";
            usrConSelectData.propQA.process = "Inspection_Data_Check";
            usrConSelectData.propQA.prevProcess = "Regular_Check";

            DataTable dt = new DataTable();

            dt = conQA.SearchForOpData(usrConSelectData.propQA);
            usrConSelectData.propQA.dtgRawMat = new DataGridView();

            // แก้ไขค่าในคอลัมน์ "Status" หากเป็น null ให้แทนด้วย "Ready"
            foreach (DataRow row in dt.Rows)
            {
                if (row["Status"] == DBNull.Value || string.IsNullOrWhiteSpace(row["Status"].ToString()))
                {
                    row["Status"] = "READY";
                }
            }

            usrConSelectData.propQA.dtgRawMat.DataSource = dt;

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
                    panelMain.Controls.Add(usrConSelectData);
                    usrConSelectData.BringToFront();
                }
                else
                {
                    MessageBox.Show("ไม่พบ หน้าจอหลัก panelMain", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

        }

        private void tb_detail_TextChanged(object sender, EventArgs e)
        {
            lb_length_detail.Text = $"{tb_data_detail.Text.Length} /255";
            if (tb_data_detail.Text.Length > 255)
            {
                MessageBox.Show("ข้อความห้ามเกิน 255 อักขระ", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                tb_data_detail.Text = tb_data_detail.Text.Substring(0, 255);
                tb_data_detail.SelectionStart = tb_data_detail.Text.Length;
            }
        }

        private void bt_confirm_Click(object sender, EventArgs e)
        {

            if (rb_ng.Checked)
            {
                if (string.IsNullOrWhiteSpace(tb_data_detail.Text))
                {
                    MessageBox.Show($"กรุณากรอกข้อมูลในช่องรายละเอียด เนื่องจากเลือก NG สำหรับ Judgment เอกสาร Inspection", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return ;
                }

                propQA.judge = "6";

                if (employee.EMP_LEVEL == "1") propQA.judge = "0";
            }
            else if (rb_ok.Checked)
            {
                propQA.judge = "1";
            }
            else
            {
                MessageBox.Show($"กรุณาเลือก OK หรือ NG ก่อนบันทึก", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return ;
            }

            propQA.data_detail = tb_data_detail.Text;
            propQA.EMP_ID = employee.EMP_CODE;

            if (conQA.InsertUpdateInspData(propQA) == false)
            {
                MessageBox.Show($"ไม่สามารถ record Inspection Data ได้ กรุณาลองใหม่อีกครั้ง", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            else
            {
                if (propQA.judge == ((int)ProcStatus.OK).ToString() && IsEndAtDataResultReport())
                {
                    if (!SetRegularWaitingApprove())
                    {
                        MessageBox.Show("ไม่สามารถ update Regular เป็น Waiting Approve หลัง Data Result ได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }

                // ทุกขั้นจบแล้วสร้าง FM-QA-B08 ให้เอง
                RawMat.ViewsMaterial.ReceiveWH.B08Export.TryAutoExport(this, propQA.Report_No);


                ProcStatus status;

                bool parsed = int.TryParse(propQA.judge, out int statusId) && Enum.IsDefined(typeof(ProcStatus), statusId);
                status = parsed ? (ProcStatus)statusId : ProcStatus.NG; // ค่าเริ่มต้นเป็น NG ถ้าแปลงไม่ได้

                switch (status)
                {
                    case ProcStatus.OK:
                        CustomMsgBoxBase.ShowCustomMessageBox(
                            "Record Inspection Data งาน OK เรียบร้อยแล้ว",
                            "สำเร็จ",
                            CustomMsgBoxBase.MessageBoxIconType.OK);
                        break;
                    case ProcStatus.Pending:
                        CustomMsgBoxBase.ShowCustomMessageBox(
                            "Record  Inspection Data พบงาน ถูก PENDING",
                            "สำเร็จ",
                            CustomMsgBoxBase.MessageBoxIconType.Pending);
                        break;
                    case ProcStatus.NG:
                        CustomMsgBoxBase.ShowCustomMessageBox(
                            "Record  Inspection Data พบงาน ถูก NG",
                            "สำเร็จ",
                            CustomMsgBoxBase.MessageBoxIconType.NG);
                        break;
                    default:
                        CustomMsgBoxBase.ShowCustomMessageBox(
                            "สถานะไม่รู้จัก",
                            "ข้อผิดพลาด",
                            CustomMsgBoxBase.MessageBoxIconType.Question);
                        break;
                }

                loadstatus();
                bt_data_Click();

            }


        }


        private bool IsEndAtDataResultReport()
        {
            try
            {
                // ยึดสถานะในใบ (ตัดสินตอนออกใบ) ไม่ใช่ Setting ปัจจุบัน : ดู B08Export.StepNeeded
                DataRow header = RawMat.ViewsMaterial.ReceiveWH.B08Export.LoadReportHeader(conQA, propQA.Report_No);
                if (header != null)
                {
                    return RawMat.ViewsMaterial.ReceiveWH.B08Export.StepNeeded(header, "Inspection_Data_Check", "Keep_Data_Need")
                        && !RawMat.ViewsMaterial.ReceiveWH.B08Export.StepNeeded(header, "Function_Check", "Function_Check_Need")
                        && !RawMat.ViewsMaterial.ReceiveWH.B08Export.StepNeeded(header, "Dimension_Check", "Dimension_Check_Need")
                        && !RawMat.ViewsMaterial.ReceiveWH.B08Export.StepNeeded(header, "Appearance_Check", "Appearance_Check_Need");
                }

                // หาใบไม่เจอ : ใช้ Setting แบบเดิม
                return conQA.NeedKeepData(propQA) == 1
                    && conQA.NeedFunctionCheck(propQA) != 1
                    && conQA.NeedDimensionCheck(propQA) != 1
                    && conQA.NeedAppearCheck(propQA) != 1;
            }
            catch
            {
                return false;
            }
        }

        private bool SetRegularWaitingApprove()
        {
            string currentProcess = propQA.process;
            string currentInProcStatus = propQA.inProcStatus;
            string currentReportStatus = propQA.reportStatus;

            try
            {
                propQA.process = "Regular_Check";
                propQA.inProcStatus = ((int)ProcStatus.WaitingApprove).ToString();
                propQA.reportStatus = ((int)ProcStatus.WaitingApprove).ToString();

                if (!conQA.UpdateReportStatus(propQA))
                {
                    return false;
                }

                return true;
            }
            finally
            {
                propQA.process = currentProcess;
                propQA.inProcStatus = currentInProcStatus;
                propQA.reportStatus = currentReportStatus;
            }
        }

        private void loadstatus()
        {
            if (this.ParentForm is frmMain mainForm)
            {
                mainForm.LoadStatus();
            }
        }
    }
}
