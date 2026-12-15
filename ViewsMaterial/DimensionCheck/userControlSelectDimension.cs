using RawMat.Controllers;
using RawMat.Property;
using RawMat.Utilities;
using RawMat.ViewsMaterial.PackingCheck;
using RawMat.ViewsMaterial.RegularCheck;
using RawMat.ViewsMaterial.DimensionCheck;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using static RawMat.frmMain;
using RawMat.ViewsMaterial.CustomMsg;
using static RawMat.Property.QAdataProperty;
using MySqlX.XDevAPI.Common;
using static RawMat.ViewsMaterial.CustomMsg.CustomMsgBoxBase;

namespace RawMat.ViewsMaterial.DimensionCheck
{
    public partial class userControlSelectDimension : UserControl
    {

        public event Action<UserControl> AddUserControlRequested;
        //public event EventHandler SaveRequested;
        public QAdataProperty propQA = new QAdataProperty();
        public QAdataControllers conQA = new QAdataControllers();
        EmployeeProperty employee = EmployeeManager.CurrentEmployee;
        imgCls imgCls = new imgCls();
        private userControlDimension parentControl;
        private frmMain parentMain;
        private NetworkInfoCls netInfo = new NetworkInfoCls();
        //private Dictionary<string, Mutex> reportMutexes = new Dictionary<string, Mutex>();
        private IParent parent;

        //public userControlSelectDimension(userControlDimension parent)
        //{
        //    InitializeComponent();
        //    this.parentControl = parent; // เก็บค่า parent ไว้ใช้
        //}

        // Constructor สำหรับ MainForm
        //public userControlSelectDimension(frmMain parent)
        //{
        //    InitializeComponent();
        //    this.parentMain = parent;
        //}

        public userControlSelectDimension()
        {

            InitializeComponent();
            ConfigureReportGrid();

        }

        private void userControlSelectDimension_Load(object sender, EventArgs e)
        {
            lb_process.Text = propQA.labelProcess.Replace("\n", " ");
            dtg_reportSelect.DataSource = propQA.dtgRawMat.DataSource;

            //dtg_reportSelect.Columns["process_id"].Visible = false;
            //dtg_reportSelect.Columns["Issue_Date"].Visible = false;



        }

        private void ConfigureReportGrid()
        {
            dtg_reportSelect.AutoGenerateColumns = true;
            dtg_reportSelect.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dtg_reportSelect.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            dtg_reportSelect.RowHeadersVisible = false;
            dtg_reportSelect.AllowUserToResizeRows = false;
            dtg_reportSelect.MultiSelect = false;
            dtg_reportSelect.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dtg_reportSelect.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dtg_reportSelect.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        }

        private void dtg_reportSelect_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.RowIndex < dtg_reportSelect.Rows.Count && e.ColumnIndex >= 0 && e.ColumnIndex < dtg_reportSelect.Columns.Count)
            {

                propQA.Report_No = dtg_reportSelect.Rows[e.RowIndex].Cells["Report No."].Value.ToString();
                propQA.Invoice_No = dtg_reportSelect.Rows[e.RowIndex].Cells["Invoice No."].Value.ToString();
                propQA.M_CODE = dtg_reportSelect.Rows[e.RowIndex].Cells["M-CODE"].Value.ToString();
                propQA.Material_Name = dtg_reportSelect.Rows[e.RowIndex].Cells["Material Name"].Value.ToString();
                propQA.dtReceiveDate = DateTime.Parse(dtg_reportSelect.Rows[e.RowIndex].Cells["Receive Date"].Value.ToString());
                //propQA.Lot_No = dtg_reportSelect.Rows[e.RowIndex].Cells["LOT_NO"].Value.ToString();
                propQA.Qty = dtg_reportSelect.Rows[e.RowIndex].Cells["Lot Size"].Value.ToString();

                propQA.myIPv4 = netInfo.GetIPActive();
                propQA.MY_COMPUTER_NAME = netInfo.GetComputerName();
                //propQA.COMPUTER_NAME = conQA.SearchReportActive(propQA);

                propQA.dt_report_active = conQA.SearchReportActive(propQA);

                if (propQA.dt_report_active != null)
                {
                    propQA.COMPUTER_NAME = propQA.dt_report_active.Rows[0]["COMPUTER_NAME"].ToString();
                    propQA.reportIP = propQA.dt_report_active.Rows[0]["active_user"].ToString();
                }
                else
                {
                    propQA.COMPUTER_NAME = "";
                    propQA.reportIP = "";
                }
                //if (dtg_reportSelect.Rows[e.RowIndex].Cells["process_id"].Value.ToString() == "2" && (employee.EMP_LEVEL == "1" || employee.EMP_LEVEL == "2" || employee.EMP_LEVEL == "4"))
                //{

                //    bool result = CustomMsgBoxBase.ShowCustomMessageBox(
                //         "มีคนทำงานอยู่คุณต้องการเปลี่ยนสถานะงานนี้เป็น UNFINISHED/ยังไม่เสร็จ หรือไม่?",
                //             "ยืนยันการดำเนินการ",
                //        CustomMsgBoxBase.MessageBoxIconType.Question,
                //        CustomMsgBoxBase.MessageBoxDialogType.YesNo);

                //    if (result == true)
                //    {
                //        // update status UNFINISHED
                //        propQA.inProcStatus = ((int)ProcStatus.Unfinished).ToString();
                //        propQA.reportStatus = ((int)ProcStatus.Unfinished).ToString();

                //        if (conQA.UpdateStatus(propQA) == false)
                //        {
                //            MessageBox.Show("ไม่สามารถเปลี่ยนสถานะกลับเป็น Working ได้");
                //        }

                //        bt_reg_Click();
                //        return;
                //    }
                //    else
                //    {
                //        return;
                //    }


                //}
                //else if (dtg_reportSelect.Rows[e.RowIndex].Cells["process_id"].Value.ToString() == "2" && (employee.EMP_LEVEL == "3"))
                //{
                //    CustomMsgBoxBase.ShowCustomMessageBox(
                //              "มีคนทำงานอยู่ ไม่สามารถดำเนินการได้",
                //               "ยืนยันการดำเนินการ",
                //              CustomMsgBoxBase.MessageBoxIconType.OK);
                //    return;
                //}
                //else
                //{
                //    //ดำเนินการ working
                //    propQA.inProcStatus = ((int)ProcStatus.Working).ToString();
                //    propQA.reportStatus = ((int)ProcStatus.Working).ToString();

                //    if (conQA.UpdateStatus(propQA) == false)
                //    {
                //        MessageBox.Show("ไม่สามารถเปลี่ยนสถานะกลับเป็น Working ได้");
                //    }
                //}




                // สร้าง Mutex Name แบบ Unique (ใช้ Report No. และ Process Name)

                //string mutexKey = $"Global\\ReportLock_{propQA.Report_No}_{propQA.process}";


                //if (parent == null)
                //{
                //    MessageBox.Show("ไม่สามารถสร้างระบบป้องกันการถูกแก้ไขได้", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                //    return;
                //}

                // เรียก frmMain เพื่อสร้าง Mutex
                //if (!parent.TryCreateMutex(mutexKey, out Mutex _))
                //{
                //    MessageBox.Show("รายงานนี้กำลังถูกแก้ไขโดยผู้ใช้อื่น");
                //    return;
                //}




                try
                {
                    // บันทึก Mutex ใน Dictionary
                    propQA.dtLotNo = new DataTable();
                    propQA.dtLotNo = conQA.ReportLot(propQA);

                    //propQA.Dimension_No = dtg_reportSelect.Rows[e.RowIndex].Cells["Dimension No"].Value.ToString();
                    //propQA.Report_No = dtg_reportSelect.Rows[e.RowIndex].Cells["Report No."].Value.ToString();
                    //propQA.Invoice_No = dtg_reportSelect.Rows[e.RowIndex].Cells["Invoice No."].Value.ToString();
                    //propQA.M_CODE = dtg_reportSelect.Rows[e.RowIndex].Cells["M-CODE"].Value.ToString();
                    //propQA.Material_Name = dtg_reportSelect.Rows[e.RowIndex].Cells["Material Name"].Value.ToString();
                    //propQA.dtReceiveDate = DateTime.Parse(dtg_reportSelect.Rows[e.RowIndex].Cells["Receive Date"].Value.ToString());

                    //propQA.inProcStatus = "2";
                    //propQA.reportStatus = "2";


                    //Dimension sampling type

                    propQA.dtDimSamp = conQA.DimensionSampling(propQA);
                    if (propQA.dtDimSamp == null || propQA.dtDimSamp.Rows.Count == 0)
                    {
                        MessageBox.Show("ไม่พบ Dimension Sampling Setting ของ M-CODE : " + propQA.M_CODE);
                        return;
                    }
                    else
                    {
                        propQA.SAMPLING_TYPE = propQA.dtDimSamp.Rows[0]["sampling_type"].ToString();
                        propQA.SAMPLING_NAME = propQA.dtDimSamp.Rows[0]["sampling_type_name"].ToString().Trim();
                        propQA.CAVITY_QTY = propQA.dtDimSamp.Rows[0]["Cavity_Qty"].ToString();
                        propQA.SAMPLING_QTY = propQA.dtDimSamp.Rows[0]["Sampling_Qty"].ToString();

                        // เก็บค่าต่อ cavity ไว้ก่อน เพราะ type 3 จะเขียนทับ SAMPLING_QTY ด้วยยอดรวมข้างล่าง
                        propQA.SAMPLING_QTY_PER_CAVITY = propQA.SAMPLING_QTY;
                        propQA.Cavity_Name_List = new List<string>();

                        propQA.CAVITY_NAME = propQA.dtDimSamp.Rows[0]["Cavity_Name"].ToString();


                        int.TryParse(propQA.CAVITY_QTY, out int cavityQty);
                        bool hasCavity = cavityQty > 0;
                        List<string> cavityNames = (propQA.CAVITY_NAME ?? string.Empty)
                            .Split(',')
                            .Select(name => name.Trim())
                            .Where(name => !string.IsNullOrWhiteSpace(name))
                            .ToList();

                        if (propQA.SAMPLING_TYPE == "4" && !hasCavity)
                        {
                            MessageBox.Show("ต้องมีการ Setting จำนวน Cavity ของ M-CODE : " + propQA.M_CODE);
                            return;
                        }
                        else if (propQA.SAMPLING_TYPE == "4" &&
                                 (string.IsNullOrWhiteSpace(propQA.CAVITY_NAME) || propQA.CAVITY_NAME == "0"))
                        {
                            MessageBox.Show("ต้องมีการ Setting จำนวน Cavity_Name ของ M-CODE : " + propQA.M_CODE);
                            return;
                        }
                        else if (hasCavity && cavityNames.Count < cavityQty)
                        {
                            MessageBox.Show(
                                "Cavity Name ของ M-Code " + propQA.M_CODE + " มีไม่ครบตาม Cavity Qty" + Environment.NewLine +
                                "กรุณาไปที่ Setting > M-Code Inspection Setting > Dimension แล้วระบุให้ครบ เช่น A,B,C,D");
                            return;
                        }
                        else if ((propQA.SAMPLING_TYPE != "3" && propQA.SAMPLING_TYPE != "1") && (propQA.SAMPLING_QTY == "0" || propQA.SAMPLING_QTY == string.Empty))
                        {
                            MessageBox.Show("ต้องมีการ Setting จำนวน Sampling อย่างน้อย 1 ตัว ของ M-CODE : " + propQA.M_CODE);
                            return;
                        }
                        else if (propQA.SAMPLING_TYPE == "2" && hasCavity)
                        {
                            MessageBox.Show("ต้องไม่มีการ Setting จำนวน Cavity ของ M-CODE : " + propQA.M_CODE);
                            return;
                        }

                        else
                        {
                            // ok 
                            //dtg 
                            if (propQA.SAMPLING_TYPE == "4")
                            {
                                propQA.Cavity_Name_List = cavityNames;

                                propQA.dtCavity = new DataTable();
                                if (!propQA.dtCavity.Columns.Contains("CAVITY_NAME"))
                                {

                                    propQA.dtCavity.Columns.Add("CAVITY_NAME", typeof(string));


                                }

                                if (!propQA.dtCavity.Columns.Contains("SAMPLING_QTY"))
                                {

                                    propQA.dtCavity.Columns.Add("SAMPLING_QTY", typeof(int));


                                }

                                for (int i = 0; i < cavityQty; i++)
                                {
                                    // ให้ผู้ใช้กรอกจำนวน Sampling ของแต่ละ Cavity เองในหน้า Dimension Check
                                    propQA.dtCavity.Rows.Add(new object[] { propQA.Cavity_Name_List[i].ToString(), DBNull.Value });
                                }


                            }
                            else if (propQA.SAMPLING_TYPE == "3")
                            {

                                propQA.Cavity_Name_List = cavityNames;

                                propQA.dtCavity = new DataTable();
                                if (!propQA.dtCavity.Columns.Contains("CAVITY_NAME"))
                                {

                                    propQA.dtCavity.Columns.Add("CAVITY_NAME", typeof(string));


                                }

                                if (!propQA.dtCavity.Columns.Contains("SAMPLING_QTY"))
                                {

                                    propQA.dtCavity.Columns.Add("SAMPLING_QTY", typeof(int));


                                }

                                //คำนวณ Strictness Table sampling  จาก lotsize 
                                DataTable dtSampLot = new DataTable();
                                dtSampLot = conQA.DimensionSampQtyLotSize(propQA);

                                if (dtSampLot.Rows.Count == 0)
                                {
                                    MessageBox.Show("ไม่พบข้อมูลการ Sampling Qty จาก " + propQA.SAMPLING_NAME + " ของ m-code :" + propQA.M_CODE);
                                    return;
                                }
                                else
                                {
                                    // ตาราง AQL คิดจาก Lot Size อย่างเดียว ไม่รู้ว่ามีกี่ cavity
                                    // ถ้าได้จำนวนน้อยกว่าจำนวน cavity จะมี cavity ที่ไม่ถูกตรวจเลย
                                    // จึงต้องยกขึ้นเป็น cavity x จำนวนต่อ cavity ที่ setting ไว้ แล้วเอาค่าที่มากกว่า
                                    // (กฎเดียวกับฝั่ง Appearance ที่ userControlPackingCheck.cs:863)
                                    int.TryParse(dtSampLot.Rows[0]["Sampling_Qty"].ToString(), out int qtyFromTable);
                                    int.TryParse(propQA.SAMPLING_QTY, out int qtyPerCavity);

                                    propQA.SAMPLING_QTY = Math.Max(qtyFromTable, cavityQty * qtyPerCavity).ToString();
                                }

                                if (!int.TryParse(propQA.SAMPLING_QTY, out int samplingQty) || samplingQty <= 0)
                                {
                                    MessageBox.Show("Dimension Sampling Qty ต้องมากกว่า 0 ของ M-CODE : " + propQA.M_CODE);
                                    return;
                                }

                                if (hasCavity)
                                {
                                    for (int i = 0; i < cavityQty; i++)
                                    {
                                        // ให้ผู้ใช้กรอกจำนวน Sampling ของแต่ละ Cavity เองในหน้า Dimension Check
                                        propQA.dtCavity.Rows.Add(new object[] { propQA.Cavity_Name_List[i].ToString(), DBNull.Value });
                                    }

                                }

                            }
                            else if (propQA.SAMPLING_TYPE == "1")
                            {
                                // All = วัดทุกชิ้นใน Lot จำนวนมาจาก Lot Size ตรงๆ ไม่ต้องเปิดตาราง AQL เหมือน Sampling Table
                                propQA.Cavity_Name_List = cavityNames;

                                propQA.dtCavity = new DataTable();
                                if (!propQA.dtCavity.Columns.Contains("CAVITY_NAME"))
                                {
                                    propQA.dtCavity.Columns.Add("CAVITY_NAME", typeof(string));
                                }

                                if (!propQA.dtCavity.Columns.Contains("SAMPLING_QTY"))
                                {
                                    propQA.dtCavity.Columns.Add("SAMPLING_QTY", typeof(int));
                                }

                                if (!int.TryParse(propQA.Qty, out int lotSize) || lotSize <= 0)
                                {
                                    MessageBox.Show("ไม่พบ Lot Size ของ Report No. : " + propQA.Report_No);
                                    return;
                                }

                                propQA.SAMPLING_QTY = lotSize.ToString();

                                if (hasCavity)
                                {
                                    for (int i = 0; i < cavityQty; i++)
                                    {
                                        // ให้ผู้ใช้กรอกจำนวน Sampling ของแต่ละ Cavity เองในหน้า Dimension Check
                                        propQA.dtCavity.Rows.Add(new object[] { propQA.Cavity_Name_List[i].ToString(), DBNull.Value });
                                    }
                                }
                            }
                            else if (propQA.SAMPLING_TYPE == "2")
                            {
                               //ใช้อันที่หยิบมา
                            }
                            else
                            {
                                MessageBox.Show("ไม่สามารถเข้าไปทำการ Dimension ได้ กรุณา check sampling type ของ m-code :" + propQA.M_CODE);
                                return;
                            }

                        }

                    }


                    //Dimension equipment
                    propQA.dtDimEq = conQA.DimensionEquipment(propQA);
                    if (propQA.dtDimEq == null || propQA.dtDimEq.Rows.Count == 0)
                    {
                        // M-CODE ที่ Import มาหรือเพิ่งเปิดเช็ค Dimension อาจยังไม่มีจุดวัด บอกผู้ตรวจว่าต้องแจ้งใคร
                        MessageBox.Show("M-CODE : " + propQA.M_CODE + " ยังไม่ได้ตั้งจุดวัด Dimension" + Environment.NewLine +
                                        "แจ้ง QA เติมที่ Setting > Inspection Setting > Revise แล้วค่อยเข้ามาตรวจอีกครั้ง",
                                        "Dimension", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (!propQA.dtDimEq.Columns.Contains("VALUE"))
                    {
                        propQA.dtDimEq.Columns.Add("VALUE", typeof(string));
                    }

                    if (!propQA.dtDimEq.Columns.Contains("POINT_JUDGE"))
                    {
                        propQA.dtDimEq.Columns.Add("POINT_JUDGE", typeof(string));
                    }

                    if (!propQA.dtDimEq.Columns.Contains("TOTAL_JUDGE"))
                    {
                        propQA.dtDimEq.Columns.Add("TOTAL_JUDGE", typeof(string));
                    }
                    //if (conQA.UpdateStatus(propQA) == true)
                    //{
     


                    // ผูก Event โดยใช้ mutexKey แทน Report_No
                    //usrReg.OnReleaseMutex += () => ReleaseReportMutex(mutexKey);

                    //usrDim.RequestReleaseMutex += (key) => parent.ReleaseReportMutex(key);

                    //this.Controls.Clear();
                    //this.Controls.Add(usrReg);


                    // in cell_click
                    if (string.IsNullOrWhiteSpace(propQA.reportIP))
                    {
                        //

                        if (conQA.InsertReportActive(propQA) == false)
                        {
                            MessageBox.Show("ไม่สามารถเพิ่ม report no กับ IP ได้");
                            return;
                        }


                        //update ==> working
                        //ดำเนินการ working
                        propQA.inProcStatus = ((int)ProcStatus.Working).ToString();
                        propQA.reportStatus = ((int)ProcStatus.Working).ToString();

                        if (conQA.UpdateStatus(propQA) == false)
                        {
                            MessageBox.Show("ไม่สามารถเปลี่ยนสถานะกลับเป็น Working ได้");
                            return;
                        }

                    }
                    else if (propQA.myIPv4 == propQA.reportIP)
                    {
                        //update ==> working
                        //ดำเนินการ working
                        propQA.inProcStatus = ((int)ProcStatus.Working).ToString();
                        propQA.reportStatus = ((int)ProcStatus.Working).ToString();

                        if (conQA.UpdateStatus(propQA) == false)
                        {
                            MessageBox.Show("ไม่สามารถเปลี่ยนสถานะกลับเป็น Working ได้");
                            return;
                        }
                    }
                    else
                    {
                        // มีคนอื่นใช้งานอยู่
                        string message = $"{propQA.COMPUTER_NAME} กำลังใช้งานอยู่ (IP: {propQA.reportIP})\n";

                        // ตรวจสอบว่าเป็น Admin หรือไม่ (EMP_LEVEL == 1)
                        if (employee.EMP_LEVEL == "1")
                        {
                            message = "ต้องการปลดล็อคหรือไม่?";
                            bool result = CustomMsgBoxBase.ShowCustomMessageBox(
                                message,
                                "แจ้งเตือน",
                                CustomMsgBoxBase.MessageBoxIconType.Question,
                                MessageBoxDialogType.YesNo); // มี Yes/No

                            if (result == true)
                            {
                                // ลบข้อมูลในตารางที่ insert ไว้
                                if (conQA.DeleteReportActive(propQA))
                                {
                                    //// ลบสำเร็จ ทำการเข้าใช้งาน
                                    propQA.inProcStatus = ((int)ProcStatus.Unfinished).ToString();
                                    propQA.reportStatus = ((int)ProcStatus.Unfinished).ToString();

                                    if (conQA.UpdateStatus(propQA) == false)
                                    {
                                        MessageBox.Show("ไม่สามารถเปลี่ยนสถานะกลับเป็น Working ได้");
                                        return;
                                    }

                                    bt_dim_Click();
                                    return;
                                    //// Insert ข้อมูลใหม่สำหรับผู้ใช้งานปัจจุบัน
                                    //if (conQA.InsertReportActive(propQA) == false)
                                    //{
                                    //    MessageBox.Show("ไม่สามารถเพิ่ม report no กับ IP ได้");
                                    //    return;
                                    //}

                                    return;
                                    //propQA.packing_check_mode = conQA.PackingCheckMode(propQA);

                                    //if (propQA.process == "Packing_Check")
                                    //{
                                    //    var parentForm = this.FindForm() as frmMain;
                                    //    parentForm?.VisibleControl();

                                    //    UserControl nextControl = propQA.packing_check_mode == "2"
                                    //        ? (UserControl)new userControlPackingPrint(parent) { Dock = DockStyle.Fill, propQA = propQA }
                                    //        : (UserControl)new userControlPackingCheck(parent) { Dock = DockStyle.Fill, propQA = propQA };
                                    //    nextControl.Dock = DockStyle.Fill;

                                    //    SwitchUserControl(nextControl);
                                    //}
                                }
                                else
                                {
                                    MessageBox.Show("ไม่สามารถปลดล็อคได้ กรุณาติดต่อผู้ดูแลระบบ");
                                    return;
                                }
                            }
                            else
                            {
                                // ผู้ใช้เลือกไม่ปลดล็อค
                                return;
                            }
                        }
                        else
                        {
                            // ไม่ใช่ Admin แสดงเฉพาะแจ้งเตือน
                            CustomMsgBoxBase.ShowCustomMessageBox(
                                message + "ไม่สามารถเข้าใช้งานได้",
                                "แจ้งเตือน",
                                CustomMsgBoxBase.MessageBoxIconType.Warning);
                            return;
                        }
                    }


                    var parentForm = this.FindForm() as frmMain;
                    parentForm?.VisibleControl();

                    userControlDimension usrDim = new userControlDimension(parent)
                    {
                        Dock = DockStyle.Fill,
                        propQA = propQA
                    };

                    SwitchUserControl(usrDim);
                    //}
                    //else
                    //{
                    //    return;
                    //}


                }
                catch (Exception ex)
                {
                    MessageBox.Show("เกิดข้อผิดพลาด: " + ex.Message);
                    //parentMain.ReleaseReportMutex(mutexKey); // ปล่อย Mutex ถ้ามีข้อผิดพลาด
                }
                //finally
                //{
                //    if (!reportMutexes.ContainsKey(mutexKey))
                //    {
                //        reportMutexes[mutexKey] = mutex;  // เก็บ Mutex ไว้เพื่อไม่ให้ถูกปล่อย
                //    }
                //}
            }

        }

        private void SwitchUserControl(UserControl newControl)
        {
            // ตรวจสอบ UserControl ปัจจุบัน
            var currentControl = this.Controls.OfType<UserControl>().FirstOrDefault();
            if (currentControl != null)
            {
                // ถอด UserControl ปัจจุบันออก
                this.Controls.Remove(currentControl);

                // ปล่อย Mutex สำหรับ Report No. ปัจจุบัน
                if (currentControl is userControlDimension)
                {
                    //ReleaseReportMutex(currentReportNo);
                }
            }

            // แสดง UserControl ใหม่
            
            this.Controls.Clear();
            newControl.Dock = DockStyle.Fill;
            this.Controls.Add(newControl);
        }

        //private void ReleaseReportMutex(string mutexKey)
        //{
        //    if (reportMutexes.ContainsKey(mutexKey))
        //    {
        //        try
        //        {
        //            reportMutexes[mutexKey].ReleaseMutex();
        //            reportMutexes[mutexKey].Dispose();
        //        }
        //        catch (ApplicationException)
        //        {
        //            // Mutex ถูกปล่อยไปแล้ว
        //        }
        //        reportMutexes.Remove(mutexKey);
        //    }
        //}

        //private void ReleaseReportMutex(string mutexKey)
        //{
        //    parentMain?.ReleaseReportMutex(mutexKey);
        //}

        //private void UserControlDimension_RequestReleaseMutex(string mutexKey)
        //{
        //    // เมื่อได้รับคำขอจาก userControlDimension ให้ปล่อย Mutex
        //    ReleaseReportMutex(mutexKey);
        //}

        private void dtg_reportSelect_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e)
        {
            //if (!dtg_reportSelect.Columns.Contains("Ref"))
            //{
            //    DataGridViewImageColumn refColumn = new DataGridViewImageColumn
            //    {
            //        Name = "REF", // ชื่อของคอลัมน์
            //        HeaderText = "Ref", // ข้อความหัวคอลัมน์
            //        ReadOnly = false // สามารถแก้ไขได้ (หรือจะตั้งเป็น true ถ้าต้องการให้แก้ไขไม่ได้)
            //    };
            //    dtg_reportSelect.Columns.Add(refColumn);
            //}

            //foreach (DataGridViewRow row in dtg_reportSelect.Rows)
            //{
            //    if (row.Cells["Dimension_Check_Ref"].Value.ToString() == "1")
            //    {
            //        row.Cells["REF"].Value = imgCls.ResizeImage(Image.FromFile("img/ref.png"), 24, 24);
            //    }
            //    else
            //    {
            //        row.Cells["REF"].Value = imgCls.ResizeImage(Image.FromFile("img/gray.png"), row.Cells["REF"].Size.Width, row.Cells["REF"].Size.Height);
            //    }
            //}

            if (dtg_reportSelect.Columns.Contains("process_status_id"))
            {
                dtg_reportSelect.Columns["process_status_id"].Visible = false;
            }

            if (dtg_reportSelect.Columns.Contains("Issue_Date"))
            {
                dtg_reportSelect.Columns["Issue_Date"].Visible = false;
            }
            //dtg_reportSelect.Columns["LOT_NO"].Visible = false;
            //dtg_reportSelect.Columns["Dimension_Check_Ref"].Visible = false;
            ApplyReportGridColumnLayout();
        }

        private void ApplyReportGridColumnLayout()
        {
            dtg_reportSelect.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            foreach (DataGridViewColumn column in dtg_reportSelect.Columns)
            {
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                column.MinimumWidth = 70;
                column.FillWeight = 100;
                column.SortMode = DataGridViewColumnSortMode.Automatic;
            }

            SetColumnLayout("Receive Date", 95, 90, DataGridViewContentAlignment.MiddleCenter);
            SetColumnLayout("Report No.", 115, 100, DataGridViewContentAlignment.MiddleCenter);
            SetColumnLayout("M-CODE", 110, 95, DataGridViewContentAlignment.MiddleCenter);
            SetColumnLayout("Invoice No.", 120, 105, DataGridViewContentAlignment.MiddleCenter);
            SetColumnLayout("Lot Size", 80, 75, DataGridViewContentAlignment.MiddleRight);
            SetColumnLayout("Vendor", 150, 135, DataGridViewContentAlignment.MiddleLeft);
            SetColumnLayout("Material Name", 230, 210, DataGridViewContentAlignment.MiddleLeft);
            SetColumnLayout("Status", 90, 80, DataGridViewContentAlignment.MiddleCenter);
        }

        private void SetColumnLayout(string columnName, float fillWeight, int minimumWidth, DataGridViewContentAlignment alignment)
        {
            if (!dtg_reportSelect.Columns.Contains(columnName))
            {
                return;
            }

            DataGridViewColumn column = dtg_reportSelect.Columns[columnName];
            column.FillWeight = fillWeight;
            column.MinimumWidth = minimumWidth;
            column.DefaultCellStyle.Alignment = alignment;
        }

        public void bt_dim_Click()
        {
            userControlSelectDimension usrConSelectDim = new userControlSelectDimension();

            usrConSelectDim.Dock = DockStyle.Fill;
            usrConSelectDim.propQA = new QAdataProperty();

            usrConSelectDim.propQA.labelProcess = "Select Report for : Dimension Check";
            usrConSelectDim.propQA.process = "Dimension_Check";
            usrConSelectDim.propQA.prevProcess = "Inspection_Data_Check";

            DataTable dt = new DataTable();

            dt = conQA.SearchForOpDimension(usrConSelectDim.propQA);
            usrConSelectDim.propQA.dtgRawMat = new DataGridView();

            // แก้ไขค่าในคอลัมน์ "Status" หากเป็น null ให้แทนด้วย "Ready"
            foreach (DataRow row in dt.Rows)
            {
                if (row["Status"] == DBNull.Value || string.IsNullOrWhiteSpace(row["Status"].ToString()))
                {
                    row["Status"] = "READY";
                }
            }

            usrConSelectDim.propQA.dtgRawMat.DataSource = dt;

            Form mainForm = this.FindForm();

            if (mainForm != null)
            {
                Control[] foundPanels = mainForm.Controls.Find("panelMain", true);
                //Control[] foundPanels = this.Controls.Find("panelMain", true);

                if (foundPanels.Length > 0 && foundPanels[0] is Panel panelMain)
                {
                    // เคลียร์และเพิ่ม UserControl ใหม่
                    panelMain.Controls.Clear();
                    panelMain.Controls.Add(usrConSelectDim);
                    usrConSelectDim.BringToFront();
                }
                else
                {
                    MessageBox.Show("ไม่พบ หน้าจอหลัก panelMain", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }

        }

    }
}
