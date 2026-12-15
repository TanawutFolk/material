using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RawMat.Property
{
    public class SettingProperty
    {
        // --- Master Setting ---
        public string M_CODE { get; set; }
        public string Keep_Data_Need { get; set; }
        public string Packing_Check_Mode { get; set; }
        public string Regular_Check_Need { get; set; }
        public string Regular_Check_Ref { get; set; }
        public string Function_Check_Need { get; set; }
        public string Dimension_Check_Need { get; set; }
        public string Appearance_Check_Need { get; set; }
        public string INUSE { get; set; }

        // --- Search & Meta ---
        public string Search_M_CODE { get; set; }
        public string Search_Status { get; set; }

        /// <summary>หน้า Inspection Setting : เอาเฉพาะ M-CODE ที่ตั้งค่ายังไม่ครบ (คอลัมน์ Missing Setup ไม่ว่าง)</summary>
        public bool Search_Missing_Setup { get; set; }

        /// <summary>M-CODE ที่โชว์อยู่ในตารางหน้า Inspection Setting ตอนกด Export (ดู InspectionSettingExport)</summary>
        public List<string> Export_M_CODE_List { get; set; }

        /// <summary>ช่องที่ผู้ใช้เลือกบันทึกจากหน้า Import (ดู InspectionSettingImport.Save)</summary>
        public List<InspectionImportItem> Import_Items { get; set; }

        // --- Tab 1: Regular Sampling ---
        public string Reg_Cavity_Qty { get; set; }
        public string Reg_Cavity_Name { get; set; }
        public string Reg_Strictness_Level { get; set; }
        public string Reg_Sampling_Qty { get; set; }
        public string Reg_Strictness_Type { get; set; }
        public string Reg_Sampling_Type { get; set; }

        // --- Tab 2: Function Sampling ---
        public string Func_Cavity_Qty { get; set; }
        public string Func_Cavity_Name { get; set; }
        public string Func_Strictness_Level { get; set; }
        public string Func_Sampling_Qty { get; set; }
        public string Func_Strictness_Type { get; set; }
        public string Func_Sampling_Type { get; set; }

        // --- Tab 3: Dimension Sampling ---
        public string Dim_Cavity_Qty { get; set; }
        public string Dim_Cavity_Name { get; set; }
        public string Dim_Strictness_Level { get; set; }
        public string Dim_Sampling_Qty { get; set; }
        public string Dim_Strictness_Type { get; set; }
        public string Dim_Sampling_Type { get; set; }

        // --- Tab 4: Appearance Sampling ---
        public string App_Cavity_Qty { get; set; }
        public string App_Cavity_Name { get; set; }
        public string App_Strictness_Level { get; set; }
        public string App_Sampling_Qty { get; set; }
        public string App_Strictness_Type { get; set; }
        public string App_Sampling_Type { get; set; }

        // --- Equipment Set ---
        public DataTable RegularEquipment { get; set; }
        public DataTable FunctionEquipment { get; set; }
        public DataTable FunctionChecks { get; set; }
        public DataTable DimensionEquipment { get; set; }

        // --- Employee Setting ---
        public string Employee_ID { get; set; }
        public string Employee_FirstName { get; set; }
        public string Employee_LastName { get; set; }
        public string Employee_Name { get; set; }
        public string Employee_Level_ID { get; set; }
        public string Employee_Level_Name { get; set; }
        public string Phone_Ext { get; set; }
        public string Search_Employee_ID { get; set; }
        public string Search_Employee_Level_ID { get; set; }

        // --- Equipment Type Setting ---
        public string Equipment_Type { get; set; }
        public string Equipment_Name { get; set; }
        public string Equipment_Serial_ID { get; set; }
        public string Equipment_Serial { get; set; }
        public string Search_Equipment_Type { get; set; }
        public string Search_Equipment_Name { get; set; }

        // --- NG Mode Setting ---
        public string NG_Mode_ID { get; set; }
        public string NG_Mode { get; set; }
        public string Search_NG_Mode { get; set; }
        public string IsActive { get; set; }
    }

    /// <summary>
    /// 1 ช่องที่จะบันทึกจากการ Import ไฟล์ ST-QA-ZZ5 ค่าทุกตัวแปลงเป็นรหัสใน DB มาแล้ว
    /// แก้ Keep Data / เช็คหรือไม่เช็ค / วิธีสุ่ม / Status (ปรับ M-CODE ที่ไม่มีในไฟล์เป็น InActive)
    /// Packing เปิดเป็น Check อย่างเดียว (ต้องเช็คทุกตัว) และสร้าง M-CODE ใหม่ที่ยังไม่มีในโปรแกรม
    /// Cavity, จุดวัด, วิธีทดสอบ Function ไม่แตะ (ไฟล์ไม่มี) ต้องไปเติมที่หน้า Revise
    /// </summary>
    public class InspectionImportItem
    {
        public const string TargetNewMCode = "NEW";
        public const string TargetStatus = "STATUS";
        public const string TargetKeepData = "KEEP";
        public const string TargetPacking = "PACKING";
        public const string TargetRegular = "REG";
        public const string TargetFunction = "FUNC";
        public const string TargetDimension = "DIM";
        public const string TargetAppearance = "APP";

        public string M_CODE { get; set; }

        /// <summary>NEW / STATUS / KEEP / PACKING / REG / FUNC / DIM / APP</summary>
        public string Target { get; set; }

        /// <summary>
        /// NEW = Keep_Data_Need ของตัวใหม่ (สร้างเป็น Active, Packing = Check, ยังไม่เปิดขั้นตรวจ แถวถัดไปค่อยเปิด)
        /// STATUS = INUSE (true = Active) , KEEP = Keep_Data_Need , PACKING ไม่ใช้ , ขั้นตรวจ = *_Check_Need
        /// </summary>
        public bool Need { get; set; }

        // วิธีสุ่ม ใช้เมื่อ Need = true ของขั้นตรวจ (รหัสตาม info_sampling_type / info_strictness_type / info_strictness_level)
        public int Sampling_Type { get; set; }
        public int Sampling_Qty { get; set; }
        public int Strictness_Type { get; set; }
        public int Strictness_Level { get; set; }

        // ใช้ตอนขั้นนั้นยังไม่มีแถวใน info_*_sampling เท่านั้น (ถ้ามีแถวแล้ว Cavity เดิมไม่ถูกแตะ)
        public int Cavity_Qty { get; set; }
        public string Cavity_Name { get; set; }

        /// <summary>วิธีสุ่มแบบ Fix : หน้าตรวจรับไม่ยอมให้มี Cavity จึงล้าง Cavity ของขั้นนี้เป็น 0 เสมอ (แถวเดิมด้วย)</summary>
        public bool Clear_Cavity { get; set; }
    }
}
