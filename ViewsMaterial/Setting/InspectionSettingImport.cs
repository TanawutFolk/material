using RawMat.Controllers;
using RawMat.Property;
using RawMat.Utilities;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace RawMat.ViewsMaterial.Setting
{
    /// <summary>
    /// อ่านไฟล์ ST-QA-ZZ5 Raw Material Receive Inspection List (sheet Detail) แล้วเทียบกับค่าตั้งใน DB
    /// ให้หน้า frmInspectionImportPreview แสดงว่าถ้า Import จะเปลี่ยนอะไรบ้าง
    ///
    /// ไฟล์นี้มีแค่ Keep Data + เช็คขั้นไหน + วิธีสุ่มของ Regular / Function / Dimension / Appearance
    /// Packing : ต้องเช็คทุกตัว ตัวที่ยังไม่เช็คมีรายการเปิดเป็น Check ให้เลือก (ตัวที่ตั้ง Print ไว้ไม่แตะ)
    /// Cavity / จุดวัด / วิธีทดสอบ Function ไม่มีในไฟล์ จึงไม่แตะ รายการไหนเปิดเช็คแล้วยังขาดพวกนี้
    ///   บอกไว้ในคอลัมน์ ต้องเติม (กฎเดียวกับคอลัมน์ Missing Setup หน้า Inspection Setting) ให้ไปเติมที่ Revise
    /// M-CODE ใหม่ (ยังไม่มีในโปรแกรม) : สร้างเป็น Active + Packing Check ตามค่าในไฟล์
    ///   เฉพาะตัวที่มีใน MES (เหมือนหน้า Add New) ชื่อไม่คล้ายตัวที่มีอยู่ และไม่มีช่องที่อ่านไม่ออก
    /// Status : M-CODE ที่มีในโปรแกรมแต่ไม่มีในไฟล์ ให้เลือกปรับเป็น InActive ได้ (ไม่เคยปรับกลับเป็น Active)
    ///
    /// บันทึกเฉพาะรายการที่ผู้ใช้ติ๊กในหน้า Preview (Save) สำรองค่าเดิมเป็นไฟล์ Excel ก่อนเขียนทุกครั้ง
    /// </summary>
    internal static class InspectionSettingImport
    {
        public static readonly string[] CheckNames = { "Regular", "Function", "Dimension", "Appearance" };

        // prefix คอลัมน์ของ SettingSQL.SearchInspectionSettingExport เรียงตาม CheckNames
        private static readonly string[] DbPrefixes = { "REG", "FUNC", "DIM", "APP" };

        // ชื่อใน info_sampling_type / info_strictness_type / info_strictness_level
        private const string SamplingAll = "All";
        private const string SamplingFix = "Fix";
        private const string SamplingTable = "Sampling Table";
        private const string SamplingPerCavity = "Pc/Cavity";
        private const string SamplingPercent = "% Lot Size Receive";
        private static readonly HashSet<string> Levels = new HashSet<string> { "S-1", "S-2", "S-3", "S-4", "I", "II", "III" };

        // ข้อความคอลัมน์ Status ของ SettingSQL.SearchInspectionSettingList
        private const string StatusActive = "Active";
        private const string StatusInactive = "InActive";

        // ข้อความในเอกสารจริงเขียนได้หลายแบบ (เว้นวรรค / ขึ้นบรรทัด / Pc Pcs. ต่างกัน) ยุบช่องว่างก่อนแล้วค่อยเทียบ
        private static readonly Regex SamplingTableText = new Regex(
            @"^(S-[1-4]|I{1,3})\s+(Normal|Reduce)(?:\s+Cavity\s*(?:≥|>=)\s*(\d+)\s*(?:pcs?\.?)?)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // ตาราง AQL ในเอกสารมี 3 ขั้น : ตาราง (Normal / Reduce) → กลุ่มระดับ (Special Level = S-1..S-4 , Normal Level = I..III) → ระดับ
        // โปรแกรมเก็บแค่ตาราง + ระดับ (กลุ่มรู้ได้จากระดับ) บางช่องเขียนครบ 3 ขั้น เช่น "Reduce II Normal" = ตาราง Reduce ระดับ II
        // คำว่า Normal ท้ายคือชื่อกลุ่ม Normal Level ไม่ใช่ตาราง Normal (ผู้ใช้ยืนยัน 2026-12-17)
        private static readonly Regex SamplingTableWithGroupText = new Regex(
            @"^(Normal|Reduce)\s+(I{1,3})\s+Normal(?:\s+Level)?(?:\s+Cavity\s*(?:≥|>=)\s*(\d+)\s*(?:pcs?\.?)?)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        // "Cavity ≥1" / "Cavity = 1 Pc" ไม่มีระดับ = ตรวจ n ชิ้นต่อ Cavity แบบ Pc/Cavity (ผู้ใช้ยืนยัน 2026-12-17)
        private static readonly Regex CavityOnlyText = new Regex(@"^Cavity\s*(?:≥|>=|=)\s*(\d+)\s*(?:pcs?\.?)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex PerCavityText = new Regex(@"^(\d+)\s*pcs?\.?\s*/\s*cavity$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex FixText = new Regex(@"^(\d+)\s*pcs?\.?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex PercentText = new Regex(@"^(\d+)\s*%\s*/\s*lot$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // หัวตารางหาจากข้อความ ไม่ยึดเลขแถว/คอลัมน์ เอกสารออก revision ใหม่แล้วแทรกแถวหรือคอลัมน์ก็ยังอ่านได้
        private const string HeaderMCode = "M-CODE";
        private const int HeaderSearchRows = 30;

        /// <summary>อ่านไฟล์แล้วเทียบกับ DB คืน null ถ้าไม่สำเร็จ (แจ้งผู้ใช้ไปแล้ว)</summary>
        public static ImportPreview LoadPreview(string filePath, IWin32Window owner)
        {
            List<SheetGrid> sheets;

            try
            {
                sheets = ReadWorkbook(filePath);
            }
            catch (COMException ex)
            {
                MessageBox.Show(owner, "เปิดไฟล์ Excel ไม่ได้ : " + ex.Message, "Import", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            if (sheets == null)
            {
                MessageBox.Show(owner, "เปิด Microsoft Excel ไม่ได้ เครื่องนี้อาจไม่ได้ติดตั้ง Excel", "Import", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            // sheet ชื่อ Detail ก่อน ถ้าไม่มีค่อยไล่หาจาก sheet อื่นที่มีหัวตารางครบ
            ParsedFile parsed = sheets
                .OrderBy(sheet => sheet.Name.Trim().Equals("Detail", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .Select(ParseSheet)
                .FirstOrDefault(result => result != null);

            if (parsed == null)
            {
                MessageBox.Show(owner,
                    "ไม่พบตารางที่มีหัว M-CODE / Function / Dimension / Appearance / Regular ในไฟล์นี้\n" +
                    "ไฟล์ต้องเป็นแบบฟอร์ม ST-QA-ZZ5 Raw Material Receive Inspection List",
                    "Import", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            return Compare(filePath, parsed);
        }

        // ─── บันทึก ───────────────────────────────────────────────────────────────

        /// <summary>ชื่อ DB ที่โปรแกรมต่ออยู่ (ConnectionStrMysqlQA) ให้หน้า Preview โชว์ก่อนกดบันทึก</summary>
        public static string CurrentDatabaseName()
        {
            string connection = ConfigurationManager.ConnectionStrings["ConnectionStrMysqlQA"]?.ConnectionString ?? string.Empty;
            Match match = Regex.Match(connection, @"(?:^|;)\s*Database\s*=\s*([^;]+)", RegexOptions.IgnoreCase);
            return match.Success ? match.Groups[1].Value.Trim() : "(ไม่ทราบ)";
        }

        /// <summary>
        /// บันทึกรายการที่เลือก : สำรองค่าเดิมของ M-CODE ที่โดนแก้เป็นไฟล์ Excel ก่อน แล้วเขียนทั้งชุดใน transaction เดียว
        /// สำรองไม่ได้ = ไม่บันทึก  คืน null ถ้าไม่สำเร็จ (แจ้งผู้ใช้ไปแล้ว)
        /// สำเร็จคืนไฟล์สำรอง (ไม่มีถ้าเลือกแค่ M-CODE ใหม่) + M-CODE ที่บันทึกแล้วแต่ยังต้องไปเติมที่ Revise
        /// </summary>
        public static ImportSaveResult Save(IList<ImportChange> changes, IWin32Window owner)
        {
            List<InspectionImportItem> items = ToImportItems(changes, owner);
            if (items == null || items.Count == 0)
            {
                return null;
            }

            var controller = new SettingControllers();

            // M-CODE ใหม่ : ระหว่างเปิดหน้า Preview อาจมีคนกด Add New ตัวเดียวกันไปแล้ว ไม่สร้างซ้ำ/ไม่ทับค่าที่เขาตั้ง
            List<string> newMCodes = changes.Where(change => change.Kind == ImportChangeKind.NewMCode).Select(change => change.MCode).ToList();
            if (newMCodes.Count > 0)
            {
                DataTable alreadyAdded = controller.SearchInspectionSetupStatus(new SettingProperty { Export_M_CODE_List = newMCodes });
                if (alreadyAdded == null)
                {
                    return null;   // แจ้ง error ไปแล้ว
                }

                if (alreadyAdded.Rows.Count > 0)
                {
                    MessageBox.Show(owner,
                        "M-CODE ต่อไปนี้ถูกเพิ่มเข้าโปรแกรมไปแล้วหลังเปิดไฟล์ :\n" +
                        string.Join(", ", alreadyAdded.Rows.Cast<DataRow>().Select(row => Text(row, "M_CODE"))) +
                        "\n\nยังไม่ได้บันทึก ปิดหน้านี้แล้วกด Import ใหม่อีกครั้ง",
                        "Import", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return null;
                }
            }

            List<string> existingMCodes = items
                .Select(item => item.M_CODE)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(mCode => !newMCodes.Contains(mCode, StringComparer.OrdinalIgnoreCase))
                .ToList();

            string backupPath = null;
            if (existingMCodes.Count > 0)
            {
                backupPath = BackupCurrentSetting(existingMCodes, owner);
                if (backupPath == null)
                {
                    return null;
                }
            }

            if (!controller.SaveInspectionSettingImport(new SettingProperty { Import_Items = items }))
            {
                return null;
            }

            var result = new ImportSaveResult { BackupPath = backupPath };

            // หลังบันทึก : ตัวที่ยังใช้งาน (ไม่ใช่ตัวที่เพิ่งปรับเป็น InActive) ยังขาดอะไรอยู่บ้าง อ่านจาก DB จริง
            List<string> activeMCodes = changes
                .Where(change => change.Kind != ImportChangeKind.Status)
                .Select(change => change.MCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (activeMCodes.Count > 0)
            {
                DataTable status = controller.SearchInspectionSetupStatus(new SettingProperty { Export_M_CODE_List = activeMCodes });
                if (status == null)
                {
                    result.MissingCheckFailed = true;
                }
                else
                {
                    foreach (DataRow row in status.Rows)
                    {
                        string missing = Text(row, "MISSING_SETUP");
                        if (missing.Length > 0 && Text(row, "INUSE") != "0")
                        {
                            result.MissingSetup.Add(new KeyValuePair<string, string>(Text(row, "M_CODE"), missing));
                        }
                    }
                }
            }

            return result;
        }

        private static readonly string[] CheckTargets =
        {
            InspectionImportItem.TargetRegular, InspectionImportItem.TargetFunction,
            InspectionImportItem.TargetDimension, InspectionImportItem.TargetAppearance
        };

        private sealed class LookupTables
        {
            public Dictionary<string, int> SamplingTypes;
            public Dictionary<string, int> StrictnessTypes;
            public Dictionary<string, int> StrictnessLevels;
        }

        /// <summary>แปลงชื่อ (All / Normal / S-1 ...) เป็นรหัสตามตาราง lookup ใน DB ไม่เจอชื่อไหนหยุดทั้งหมด</summary>
        private static List<InspectionImportItem> ToImportItems(IList<ImportChange> changes, IWin32Window owner)
        {
            var controller = new SettingControllers();
            var lookups = new LookupTables
            {
                SamplingTypes = LookupIds(controller.GetSamplingTypeList()),
                StrictnessTypes = LookupIds(controller.GetStrictnessTypeList()),
                StrictnessLevels = LookupIds(controller.GetStrictnessLevelList())
            };

            if (lookups.SamplingTypes == null || lookups.StrictnessTypes == null || lookups.StrictnessLevels == null)
            {
                MessageBox.Show(owner, "โหลดรายการ Inspection Type / Normal-Reduce / S1-III จาก DB ไม่ได้ ยังไม่ได้บันทึก",
                    "Import", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            var items = new List<InspectionImportItem>();

            foreach (ImportChange change in changes)
            {
                switch (change.Kind)
                {
                    case ImportChangeKind.Status:
                        items.Add(new InspectionImportItem { M_CODE = change.MCode, Target = InspectionImportItem.TargetStatus, Need = change.NewActive == true });
                        break;

                    case ImportChangeKind.KeepData:
                        items.Add(new InspectionImportItem { M_CODE = change.MCode, Target = InspectionImportItem.TargetKeepData, Need = change.NewKeepData == true });
                        break;

                    case ImportChangeKind.Packing:
                        items.Add(new InspectionImportItem { M_CODE = change.MCode, Target = InspectionImportItem.TargetPacking, Need = true });
                        break;

                    case ImportChangeKind.NewMCode:
                        // สร้างตัวเปล่าก่อน (Active, Packing Check) แล้วเปิดขั้นตรวจตามไฟล์ทีละขั้น ตัวใหม่ยังไม่มี Cavity
                        items.Add(new InspectionImportItem { M_CODE = change.MCode, Target = InspectionImportItem.TargetNewMCode, Need = change.NewKeepData == true });

                        for (int i = 0; i < CheckNames.Length; i++)
                        {
                            if (change.NewChecks?[i] == null) { continue; }

                            InspectionImportItem check = ToCheckItem(lookups, change.MCode, i, change.NewChecks[i], 0, null, owner);
                            if (check == null) { return null; }
                            items.Add(check);
                        }
                        break;

                    default:
                        InspectionImportItem item = ToCheckItem(lookups, change.MCode, change.CheckIndex, change.NewSampling, change.CavityQty, change.CavityName, owner);
                        if (item == null) { return null; }
                        items.Add(item);
                        break;
                }
            }

            return items;
        }

        /// <summary>1 ขั้นตรวจ (sampling = null คือปิดขั้นนี้) คืน null ถ้าหารหัสใน lookup ไม่เจอ (แจ้งผู้ใช้ไปแล้ว)</summary>
        private static InspectionImportItem ToCheckItem(LookupTables lookups, string mCode, int checkIndex, SamplingSetting sampling,
                                                        int cavityQty, string cavityName, IWin32Window owner)
        {
            var item = new InspectionImportItem
            {
                M_CODE = mCode,
                Target = CheckTargets[checkIndex],
                Need = sampling != null,
                Cavity_Qty = cavityQty,
                Cavity_Name = cavityName
            };

            if (sampling == null)
            {
                return item;
            }

            bool isTable = sampling.Type == SamplingTable;

            // เก็บแบบเดียวกับหน้า Revise : All ไม่มี Qty , Normal/Reduce กับ S1-III มีเฉพาะ Sampling Table (อื่นเป็น 0 = N/A)
            if (!TryLookup(lookups.SamplingTypes, sampling.Type, out int type) ||
                (isTable && !TryLookup(lookups.StrictnessTypes, sampling.Strictness, out _)) ||
                (isTable && !TryLookup(lookups.StrictnessLevels, sampling.Level, out _)))
            {
                MessageBox.Show(owner,
                    $"ไม่พบค่า \"{sampling.Type} {sampling.Strictness} {sampling.Level}\" ({mCode} {CheckNames[checkIndex]}) ในตาราง lookup ของ DB ยังไม่ได้บันทึก",
                    "Import", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            item.Sampling_Type = type;
            item.Sampling_Qty = sampling.Type == SamplingAll ? 0 : sampling.Qty;
            item.Strictness_Type = isTable ? lookups.StrictnessTypes[sampling.Strictness] : 0;
            item.Strictness_Level = isTable ? lookups.StrictnessLevels[sampling.Level] : 0;

            // หน้าตรวจรับทุกขั้นไม่ยอมให้ Fix มี Cavity ("ต้องไม่มีการ Setting จำนวน Cavity")
            item.Clear_Cavity = sampling.Type == SamplingFix;

            return item;
        }

        /// <summary>ตาราง lookup (VALUE, TEXT) เป็น ชื่อ -> รหัส</summary>
        private static Dictionary<string, int> LookupIds(DataTable table)
        {
            if (table == null || !table.Columns.Contains("VALUE") || !table.Columns.Contains("TEXT"))
            {
                return null;
            }

            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in table.Rows)
            {
                string name = Text(row, "TEXT");
                if (name.Length > 0 && int.TryParse(Text(row, "VALUE"), out int id) && !result.ContainsKey(name))
                {
                    result[name] = id;
                }
            }

            return result;
        }

        private static bool TryLookup(Dictionary<string, int> ids, string name, out int id)
        {
            id = 0;
            return !string.IsNullOrEmpty(name) && ids.TryGetValue(name, out id);
        }

        /// <summary>Export ค่าปัจจุบันของ M-CODE ที่จะโดนแก้ (แบบเดียวกับปุ่ม Export) ไว้ที่ Documents\RawMat Import Backup</summary>
        private static string BackupCurrentSetting(IList<string> mCodes, IWin32Window owner)
        {
            List<ExcelSheetData> sheets = InspectionSettingExport.BuildSheets(mCodes);
            if (sheets == null)
            {
                return null;   // SearchOrShowError แจ้งไปแล้ว
            }

            string folder;
            try
            {
                folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "RawMat Import Backup");
                Directory.CreateDirectory(folder);
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, "สร้างโฟลเดอร์สำรองไม่ได้ ยังไม่ได้บันทึก : " + ex.Message, "Import", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            string path = Path.Combine(folder, $"Inspection_Setting_Before_Import_{CurrentDatabaseName()}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx");

            return GridExcelExporter.WriteWorkbook(path, sheets, owner) ? path : null;
        }

        // ─── อ่านไฟล์ ─────────────────────────────────────────────────────────────

        private sealed class SheetGrid
        {
            public string Name;
            public object[,] Values;   // จาก Value2 นับจาก 1
            public int FirstRow;       // แถวจริงใน Excel ของ Values[1, x]
            public int FirstColumn;

            public int RowCount => Values?.GetLength(0) ?? 0;
            public int ColumnCount => Values?.GetLength(1) ?? 0;

            /// <summary>r, c นับจาก 0</summary>
            public string Text(int r, int c)
            {
                if (r < 0 || c < 0 || r >= RowCount || c >= ColumnCount) { return string.Empty; }

                object value = Values[r + 1, c + 1];
                return value == null ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture).Trim();
            }

            public int ExcelRow(int r) => FirstRow + r;
        }

        /// <summary>อ่านค่าทุก sheet ทีเดียว (UsedRange.Value2) คืน null ถ้าเปิด Excel ไม่ได้</summary>
        private static List<SheetGrid> ReadWorkbook(string filePath)
        {
            Excel.Application app = null;
            Excel.Workbooks books = null;
            Excel.Workbook book = null;
            Excel.Sheets worksheets = null;
            var comObjects = new List<object>();

            try
            {
                try
                {
                    app = new Excel.Application();
                }
                catch (COMException)
                {
                    return null;
                }

                app.Visible = false;
                app.DisplayAlerts = false;
                app.ScreenUpdating = false;

                // ไม่ให้ macro ในไฟล์ทำงาน (3 = msoAutomationSecurityForceDisable)
                try { ((dynamic)app).AutomationSecurity = 3; } catch { }

                books = app.Workbooks;
                book = books.Open(filePath, UpdateLinks: 0, ReadOnly: true, AddToMru: false);
                worksheets = book.Worksheets;

                var result = new List<SheetGrid>();

                for (int i = 1; i <= worksheets.Count; i++)
                {
                    var sheet = (Excel.Worksheet)worksheets[i];
                    comObjects.Add(sheet);

                    Excel.Range used = sheet.UsedRange;
                    comObjects.Add(used);

                    object value = used.Value2;
                    object[,] values = value as object[,];

                    if (values == null)
                    {
                        // ช่องเดียว Value2 ไม่ได้เป็น array
                        values = (object[,])Array.CreateInstance(typeof(object), new[] { 1, 1 }, new[] { 1, 1 });
                        values[1, 1] = value;
                    }

                    result.Add(new SheetGrid
                    {
                        Name = sheet.Name,
                        Values = values,
                        FirstRow = used.Row,
                        FirstColumn = used.Column
                    });
                }

                return result;
            }
            finally
            {
                try { book?.Close(false); } catch { }
                try { app?.Quit(); } catch { }

                for (int i = comObjects.Count - 1; i >= 0; i--)
                {
                    Release(comObjects[i]);
                }

                Release(worksheets);
                Release(book);
                Release(books);
                Release(app);

                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        private static void Release(object comObject)
        {
            if (comObject != null && Marshal.IsComObject(comObject))
            {
                Marshal.ReleaseComObject(comObject);
            }
        }

        private sealed class ParsedFile
        {
            public string SheetName;
            public List<FileRow> Rows = new List<FileRow>();
            public List<ImportProblem> Problems = new List<ImportProblem>();
        }

        private sealed class FileRow
        {
            public int ExcelRow;
            public string MCode;
            public string Vendor;
            public string PartName;
            public string KeepText;
            public bool? KeepData;                              // null = อ่านไม่ออก
            public string[] CheckTexts = new string[4];         // ข้อความดิบตาม CheckNames
            public ParsedSampling[] Checks = new ParsedSampling[4];
        }

        private sealed class ParsedSampling
        {
            public bool Readable;
            public SamplingSetting Setting;                     // null = ไม่เช็ค
        }

        /// <summary>คืน null ถ้า sheet นี้ไม่มีหัวตารางครบ</summary>
        private static ParsedFile ParseSheet(SheetGrid sheet)
        {
            int headerRow = -1;
            int mCodeColumn = -1;

            for (int r = 0; r < Math.Min(sheet.RowCount, HeaderSearchRows) && headerRow < 0; r++)
            {
                for (int c = 0; c < sheet.ColumnCount; c++)
                {
                    if (HeaderKey(sheet.Text(r, c)) == HeaderMCode)
                    {
                        headerRow = r;
                        mCodeColumn = c;
                        break;
                    }
                }
            }

            if (headerRow < 0)
            {
                return null;
            }

            // หัวย่อย (Function / Dimension / ...) อยู่ใต้ "Inspection level" อีกแถว จึงหาสองแถว
            var columns = new Dictionary<string, int>();
            int lastHeaderRow = headerRow;

            for (int r = headerRow; r <= headerRow + 1; r++)
            {
                for (int c = 0; c < sheet.ColumnCount; c++)
                {
                    string key = HeaderKey(sheet.Text(r, c));
                    if (key.Length == 0 || columns.ContainsKey(key))
                    {
                        continue;
                    }

                    columns[key] = c;
                    lastHeaderRow = Math.Max(lastHeaderRow, r);
                }
            }

            int[] checkColumns = CheckNames.Select(name => columns.TryGetValue(name.ToUpperInvariant(), out int c) ? c : -1).ToArray();
            if (checkColumns.Any(c => c < 0))
            {
                return null;
            }

            int vendorColumn = FindColumn(columns, "VENDERNAME", "VENDORNAME", "VENDOR");
            int partColumn = FindColumn(columns, "PARTNAME");
            int keepColumn = FindColumn(columns, "INSPECTIONREPORT", "KEEPDATA");

            var parsed = new ParsedFile { SheetName = sheet.Name };
            var firstRowOfMCode = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int r = lastHeaderRow + 1; r < sheet.RowCount; r++)
            {
                string mCode = sheet.Text(r, mCodeColumn);
                if (mCode.Length == 0)
                {
                    continue;
                }

                int excelRow = sheet.ExcelRow(r);

                if (firstRowOfMCode.TryGetValue(mCode, out int firstRow))
                {
                    parsed.Problems.Add(new ImportProblem
                    {
                        MCode = mCode,
                        ExcelRow = excelRow,
                        Item = "M-CODE",
                        Reason = $"M-CODE ซ้ำในไฟล์ (แถว {firstRow}) ข้ามแถวนี้"
                    });
                    continue;
                }

                firstRowOfMCode[mCode] = excelRow;

                var row = new FileRow
                {
                    ExcelRow = excelRow,
                    MCode = mCode,
                    Vendor = CollapseSpaces(sheet.Text(r, vendorColumn)),
                    PartName = CollapseSpaces(sheet.Text(r, partColumn)),
                    KeepText = keepColumn < 0 ? null : sheet.Text(r, keepColumn)
                };

                row.KeepData = ParseKeep(row.KeepText);

                for (int i = 0; i < CheckNames.Length; i++)
                {
                    row.CheckTexts[i] = sheet.Text(r, checkColumns[i]);
                    row.Checks[i] = ParseSampling(row.CheckTexts[i]);
                }

                parsed.Rows.Add(row);
            }

            return parsed;
        }

        private static int FindColumn(Dictionary<string, int> columns, params string[] keys)
        {
            foreach (string key in keys)
            {
                if (columns.TryGetValue(key, out int column)) { return column; }
            }

            return -1;
        }

        /// <summary>ตัดช่องว่าง/ขึ้นบรรทัดและจุดออก ตัวพิมพ์ใหญ่ : "Inspection \nReport" -> INSPECTIONREPORT , "Ref. Document" -> REFDOCUMENT</summary>
        private static string HeaderKey(string text)
        {
            return Regex.Replace(text ?? string.Empty, @"[\s\.]", string.Empty).ToUpperInvariant();
        }

        private static string CollapseSpaces(string text)
        {
            return Regex.Replace(text ?? string.Empty, @"\s+", " ").Trim();
        }

        /// <summary>KEEP = เก็บ , ว่าง / - = ไม่เก็บ , อย่างอื่น = อ่านไม่ออก (null)</summary>
        private static bool? ParseKeep(string text)
        {
            if (text == null)
            {
                return null;   // ไม่มีคอลัมน์นี้ในไฟล์
            }

            string value = CollapseSpaces(text);

            if (value.Length == 0 || value == "-") { return false; }
            if (value.Equals("KEEP", StringComparison.OrdinalIgnoreCase)) { return true; }

            return null;
        }

        /// <summary>แปลงข้อความช่อง Inspection level เป็นค่าตั้ง ไม่เดา ข้อความที่ไม่ตรงแบบไหนเลยถือว่าอ่านไม่ออก</summary>
        private static ParsedSampling ParseSampling(string text)
        {
            string value = CollapseSpaces(text);

            if (value.Length == 0 || value == "-")
            {
                return new ParsedSampling { Readable = true, Setting = null };
            }

            if (value.Equals(SamplingAll, StringComparison.OrdinalIgnoreCase))
            {
                return Readable(SamplingAll, 0);
            }

            Match match = SamplingTableText.Match(value);
            if (match.Success && Levels.Contains(match.Groups[1].Value.ToUpperInvariant()))
            {
                ParsedSampling result = Readable(SamplingTable, match.Groups[3].Success ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : 0);
                result.Setting.Strictness = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(match.Groups[2].Value.ToLowerInvariant());
                result.Setting.Level = match.Groups[1].Value.ToUpperInvariant();
                return result;
            }

            match = SamplingTableWithGroupText.Match(value);
            if (match.Success && Levels.Contains(match.Groups[2].Value.ToUpperInvariant()))
            {
                ParsedSampling result = Readable(SamplingTable, match.Groups[3].Success ? int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture) : 0);
                result.Setting.Strictness = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(match.Groups[1].Value.ToLowerInvariant());
                result.Setting.Level = match.Groups[2].Value.ToUpperInvariant();
                return result;
            }

            match = CavityOnlyText.Match(value);
            if (match.Success) { return Readable(SamplingPerCavity, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)); }

            match = PerCavityText.Match(value);
            if (match.Success) { return Readable(SamplingPerCavity, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)); }

            match = FixText.Match(value);
            if (match.Success) { return Readable(SamplingFix, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)); }

            match = PercentText.Match(value);
            if (match.Success) { return Readable(SamplingPercent, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)); }

            return new ParsedSampling { Readable = false };
        }

        private static ParsedSampling Readable(string type, int qty)
        {
            return new ParsedSampling { Readable = true, Setting = new SamplingSetting { Type = type, Qty = qty } };
        }

        // ─── เทียบกับ DB ──────────────────────────────────────────────────────────

        private static ImportPreview Compare(string filePath, ParsedFile parsed)
        {
            var controller = new SettingControllers();

            // ทุก M-CODE ใน DB (ทุก Status) ไว้หาตัวที่ไม่มีในไฟล์ และตัวที่ชื่อคล้าย
            DataTable allInDb = controller.SearchInspectionSettingList(new SettingProperty { Search_Status = string.Empty });
            if (allInDb == null) { return null; }

            var dbStatus = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow row in allInDb.Rows)
            {
                dbStatus[Text(row, "M Code")] = Text(row, "Status");
            }

            List<string> existing = parsed.Rows.Select(row => row.MCode).Where(dbStatus.ContainsKey).ToList();

            var current = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
            var setup = new Dictionary<string, SetupStatus>(StringComparer.OrdinalIgnoreCase);
            if (existing.Count > 0)
            {
                var filter = new SettingProperty { Export_M_CODE_List = existing };

                DataTable detail = controller.SearchInspectionSettingExport(filter);
                if (detail == null) { return null; }

                foreach (DataRow row in detail.Rows)
                {
                    current[Text(row, "M_CODE")] = row;
                }

                DataTable setupTable = controller.SearchInspectionSetupStatus(filter);
                if (setupTable == null) { return null; }

                foreach (DataRow row in setupTable.Rows)
                {
                    setup[Text(row, "M_CODE")] = new SetupStatus
                    {
                        PackingMode = int.TryParse(Text(row, "PACKING_MODE"), out int mode) ? mode : 0,
                        HasRegularPoint = Text(row, "HAS_REG_POINT") == "1",
                        HasFunctionMethod = Text(row, "HAS_FUNC_METHOD") == "1",
                        HasDimensionPoint = Text(row, "HAS_DIM_POINT") == "1"
                    };
                }
            }

            // M-CODE ใหม่ต้องมีใน MES (เหมือนหน้า Add New) เช็คทีเดียวทุกตัว
            List<string> notInDb = parsed.Rows.Select(row => row.MCode).Where(mCode => !current.ContainsKey(mCode)).ToList();
            HashSet<string> inMes = null;
            if (notInDb.Count > 0)
            {
                DataTable mes = controller.SearchMCodesInMES(new SettingProperty { Export_M_CODE_List = notInDb });
                if (mes != null)
                {
                    inMes = new HashSet<string>(mes.Rows.Cast<DataRow>().Select(row => Text(row, "M_CODE")), StringComparer.OrdinalIgnoreCase);
                }
            }

            var preview = new ImportPreview
            {
                FilePath = filePath,
                SheetName = parsed.SheetName,
                TotalInFile = parsed.Rows.Count
            };
            preview.Problems.AddRange(parsed.Problems);

            foreach (FileRow fileRow in parsed.Rows)
            {
                if (!current.TryGetValue(fileRow.MCode, out DataRow dbRow))
                {
                    preview.NewMCodes.Add(ToNewMCode(fileRow, dbStatus.Keys, inMes));
                    continue;
                }

                int changesBefore = preview.Changes.Count;
                int problemsBefore = preview.Problems.Count;
                var (cavityQty, cavityName) = CurrentCavity(dbRow);
                setup.TryGetValue(fileRow.MCode, out SetupStatus setupStatus);

                // Packing ต้องเช็คทุกตัว : 0 / ว่าง = ยังไม่เช็ค , 2 = Print (เช็คแบบพิมพ์ใบ) ถือว่าเช็คอยู่แล้ว
                if (setupStatus != null && setupStatus.PackingMode == 0)
                {
                    preview.Changes.Add(new ImportChange
                    {
                        Kind = ImportChangeKind.Packing,
                        MCode = fileRow.MCode,
                        ExcelRow = fileRow.ExcelRow,
                        Item = "Packing",
                        FileText = "(ไม่มีในไฟล์ : Packing ต้องเช็คทุกตัว)",
                        NewText = "Check",
                        CurrentText = "No"
                    });
                }

                // Keep Data
                bool currentKeep = Text(dbRow, "KEEP_DATA_TEXT") == "Keep";
                if (fileRow.KeepData == null)
                {
                    if (fileRow.KeepText != null)
                    {
                        preview.Problems.Add(new ImportProblem
                        {
                            MCode = fileRow.MCode,
                            ExcelRow = fileRow.ExcelRow,
                            Item = "Keep Data",
                            FileText = fileRow.KeepText,
                            Reason = "อ่านไม่ออก (ต้องเป็น KEEP หรือ -)",
                            CurrentText = currentKeep ? "Keep" : "No"
                        });
                    }
                }
                else if (fileRow.KeepData.Value != currentKeep)
                {
                    preview.Changes.Add(new ImportChange
                    {
                        Kind = ImportChangeKind.KeepData,
                        MCode = fileRow.MCode,
                        ExcelRow = fileRow.ExcelRow,
                        Item = "Keep Data",
                        FileText = fileRow.KeepText,
                        NewText = fileRow.KeepData.Value ? "Keep" : "No",
                        CurrentText = currentKeep ? "Keep" : "No",
                        NewKeepData = fileRow.KeepData.Value
                    });
                }

                // 4 ขั้นตรวจ
                for (int i = 0; i < CheckNames.Length; i++)
                {
                    ParsedSampling fromFile = fileRow.Checks[i];
                    SamplingSetting inDb = CurrentSampling(dbRow, DbPrefixes[i]);

                    if (!fromFile.Readable)
                    {
                        preview.Problems.Add(new ImportProblem
                        {
                            MCode = fileRow.MCode,
                            ExcelRow = fileRow.ExcelRow,
                            Item = CheckNames[i],
                            FileText = fileRow.CheckTexts[i],
                            Reason = "อ่านไม่ออก ต้องถามคนทำเอกสาร",
                            CurrentText = Describe(inDb)
                        });
                        continue;
                    }

                    if (IsSame(fromFile.Setting, inDb))
                    {
                        continue;
                    }

                    // แถววิธีสุ่มของขั้นนี้มีอยู่แล้ว Cavity เดิมไม่ถูกแตะ ยังไม่มีค่อยสร้างด้วย Cavity ของ M-CODE (Fix ล้างเป็น 0)
                    bool hasSamplingRow = Text(dbRow, DbPrefixes[i] + "_CAVITY_QTY").Length > 0;
                    int stageCavity = hasSamplingRow
                        ? (int.TryParse(Text(dbRow, DbPrefixes[i] + "_CAVITY_QTY"), out int qty) ? qty : 0)
                        : cavityQty;

                    preview.Changes.Add(new ImportChange
                    {
                        Kind = ImportChangeKind.Sampling,
                        MCode = fileRow.MCode,
                        ExcelRow = fileRow.ExcelRow,
                        Item = CheckNames[i],
                        FileText = fileRow.CheckTexts[i],
                        NewText = Describe(fromFile.Setting),
                        CurrentText = Describe(inDb),
                        CheckIndex = i,
                        NewSampling = fromFile.Setting,
                        CavityQty = cavityQty,
                        CavityName = cavityName,
                        Missing = string.Join(", ", PredictMissing(i, fromFile.Setting, setupStatus, stageCavity))
                    });
                }

                if (preview.Changes.Count == changesBefore && preview.Problems.Count == problemsBefore)
                {
                    preview.SameCount++;
                }
            }

            // เอกสารคือรายการ M-CODE ที่ต้องตรวจรับ ตัวที่มีในโปรแกรมแต่ไม่มีในเอกสาร ให้เลือกปรับเป็น InActive ได้
            // (ตัวที่ InActive อยู่แล้วไม่ต้องทำอะไร) ชื่อคล้ายในไฟล์ช่วยจับกรณีเอกสารพิมพ์ M-CODE ผิด
            // เช่นโปรแกรมมี RFLBC110-INT แต่ไฟล์เขียน RFLBC110-IN — ถ้าปรับเป็น InActive จะเป็นการปิดตัวที่ยังใช้อยู่
            var inFile = new HashSet<string>(parsed.Rows.Select(row => row.MCode), StringComparer.OrdinalIgnoreCase);
            List<string> newInFile = preview.NewMCodes.Select(item => item.MCode).ToList();

            foreach (KeyValuePair<string, string> pair in dbStatus
                .Where(pair => !inFile.Contains(pair.Key))
                .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase))
            {
                var missing = new ImportMissingMCode
                {
                    MCode = pair.Key,
                    Status = pair.Value,
                    SimilarInFile = string.Join(", ", SimilarMCodes(pair.Key, newInFile))
                };

                if (string.Equals(pair.Value, StatusActive, StringComparison.OrdinalIgnoreCase))
                {
                    missing.Inactivate = new ImportChange
                    {
                        Kind = ImportChangeKind.Status,
                        MCode = pair.Key,
                        Item = "Status",
                        FileText = "ไม่มีในไฟล์",
                        NewText = StatusInactive,
                        CurrentText = pair.Value,
                        NewActive = false
                    };
                }

                preview.NotInFile.Add(missing);
            }

            return preview;
        }

        /// <summary>
        /// M-CODE ที่มีในไฟล์แต่ยังไม่มีในโปรแกรม : สร้างได้ (Create ไม่เป็น null) เมื่อ
        /// มีใน MES , ชื่อไม่คล้ายตัวที่มีอยู่ (อาจเป็นตัวเดิมที่เอกสารพิมพ์ผิด) และไม่มีช่องที่อ่านไม่ออก
        /// </summary>
        private static ImportNewMCode ToNewMCode(FileRow fileRow, IEnumerable<string> dbCodes, HashSet<string> inMes)
        {
            var item = new ImportNewMCode
            {
                MCode = fileRow.MCode,
                ExcelRow = fileRow.ExcelRow,
                Vendor = fileRow.Vendor,
                PartName = fileRow.PartName,
                KeepText = fileRow.KeepData == null ? fileRow.KeepText : (fileRow.KeepData.Value ? "Keep" : "No"),
                CheckTexts = fileRow.Checks.Select((check, i) => check.Readable ? Describe(check.Setting) : "อ่านไม่ออก : " + CollapseSpaces(fileRow.CheckTexts[i])).ToArray(),
                SimilarInDb = string.Join(", ", SimilarMCodes(fileRow.MCode, dbCodes))
            };

            var reasons = new List<string>();

            if (item.SimilarInDb.Length > 0)
            {
                reasons.Add($"ในโปรแกรมมี {item.SimilarInDb} (อาจพิมพ์ผิด เช็คจาก zz5 และ Setting)");
            }

            List<string> unreadable = CheckNames.Where((name, i) => !fileRow.Checks[i].Readable).ToList();
            if (fileRow.KeepData == null)
            {
                unreadable.Insert(0, "Keep Data");
            }
            if (unreadable.Count > 0)
            {
                reasons.Add("อ่านไม่ออก : " + string.Join(", ", unreadable));
            }

            if (inMes == null)
            {
                reasons.Add("เช็ค MES ไม่ได้");
            }
            else if (!inMes.Contains(fileRow.MCode))
            {
                reasons.Add("ไม่พบใน MES");
            }

            SamplingSetting[] checks = fileRow.Checks.Select(check => check.Readable ? check.Setting : null).ToArray();

            var summary = new List<string>();
            if (fileRow.KeepData == true) { summary.Add("Keep Data"); }
            for (int i = 0; i < CheckNames.Length; i++)
            {
                if (checks[i] != null) { summary.Add($"{CheckNames[i]} {Describe(checks[i])}"); }
            }

            item.FileSummary = summary.Count == 0 ? "ไม่เช็คขั้นไหน" : string.Join(" · ", summary);
            item.BlockReason = string.Join(" · ", reasons);

            // ตัวใหม่ยังไม่มีจุดวัด / วิธีทดสอบ / Cavity เลย
            item.Missing = string.Join(", ", Enumerable.Range(0, CheckNames.Length)
                .SelectMany(i => PredictMissing(i, checks[i], null, 0))
                .Distinct());

            if (reasons.Count == 0)
            {
                item.Create = new ImportChange
                {
                    Kind = ImportChangeKind.NewMCode,
                    MCode = fileRow.MCode,
                    ExcelRow = fileRow.ExcelRow,
                    Item = "M-CODE ใหม่",
                    FileText = item.FileSummary,
                    NewText = item.FileSummary,
                    CurrentText = "(ไม่มี)",
                    NewKeepData = fileRow.KeepData.Value,
                    NewChecks = checks,
                    Missing = item.Missing
                };
            }

            return item;
        }

        /// <summary>
        /// ถ้าเปิดขั้นนี้ด้วยวิธีสุ่มนี้ ยังต้องไปเติมอะไรที่ Revise หน้าตรวจรับถึงจะใช้ได้
        /// คำเดียวกับคอลัมน์ Missing Setup (SettingSQL.MissingSetupSql) แก้กฎต้องแก้คู่กัน
        /// status = null คือ M-CODE ใหม่ ยังไม่มีอะไรเลย
        /// </summary>
        private static IEnumerable<string> PredictMissing(int checkIndex, SamplingSetting setting, SetupStatus status, int stageCavity)
        {
            if (setting == null)
            {
                yield break;   // ปิดขั้นนี้ ไม่ต้องเติมอะไร
            }

            if (checkIndex == 0 && status?.HasRegularPoint != true) { yield return "Regular Point"; }
            if (checkIndex == 1 && status?.HasFunctionMethod != true) { yield return "Function Method"; }
            if (checkIndex == 2 && status?.HasDimensionPoint != true) { yield return "Dimension Point"; }

            // Pc/Cavity ต้องมี Cavity , Sampling Table แบบ Cavity ≥ n ไม่มี Cavity กฎขั้นต่ำต่อ Cavity จะไม่ถูกใช้
            bool needsCavity = setting.Type == SamplingPerCavity || (setting.Type == SamplingTable && setting.Qty > 0);
            if (needsCavity && stageCavity <= 0) { yield return "Cavity"; }
        }

        /// <summary>ค่าที่ไฟล์ไม่มี แต่ต้องใช้คาดว่าบันทึกแล้วจะขาดอะไร (จาก SettingSQL.SearchInspectionSetupStatus)</summary>
        private sealed class SetupStatus
        {
            public int PackingMode;            // 0 ไม่เช็ค , 1 Check , 2 Print
            public bool HasRegularPoint;
            public bool HasFunctionMethod;     // มีวิธีทดสอบ (INUSE) หรือมี Equipment
            public bool HasDimensionPoint;
        }

        /// <summary>
        /// Cavity ของ M-CODE นี้ หน้า Revise ตั้ง Cavity ให้ทุกขั้นเท่ากัน จึงหยิบจากขั้นแรกที่มีค่า
        /// ใช้ตอนต้องสร้างแถววิธีสุ่มใหม่ให้ขั้นที่ยังไม่เคยตั้งเท่านั้น
        /// </summary>
        private static (int Qty, string Name) CurrentCavity(DataRow row)
        {
            foreach (string prefix in DbPrefixes)
            {
                if (int.TryParse(Text(row, prefix + "_CAVITY_QTY"), out int qty) && qty > 0)
                {
                    string name = Text(row, prefix + "_CAVITY_NAME");
                    return (qty, name.Length == 0 ? null : name);
                }
            }

            return (0, null);
        }

        private static SamplingSetting CurrentSampling(DataRow row, string prefix)
        {
            if (Text(row, prefix + "_CHECK") != "Check")
            {
                return null;
            }

            string type = Text(row, prefix + "_SAMPLING_TYPE");

            return new SamplingSetting
            {
                Type = type.Length == 0 ? null : type,     // เช็คอยู่แต่ไม่มีแถวใน info_*_sampling
                Qty = int.TryParse(Text(row, prefix + "_SAMPLING_QTY"), out int qty) ? qty : 0,
                Strictness = Text(row, prefix + "_STRICTNESS_TYPE"),
                Level = Text(row, prefix + "_STRICTNESS_LEVEL")
            };
        }

        /// <summary>เทียบเฉพาะส่วนที่มีความหมายกับ Inspection Type นั้น (All ไม่สน Qty , Normal/Reduce ใช้แค่ Sampling Table)</summary>
        private static bool IsSame(SamplingSetting fromFile, SamplingSetting inDb)
        {
            if (fromFile == null || inDb == null)
            {
                return fromFile == null && inDb == null;
            }

            if (!string.Equals(fromFile.Type, inDb.Type, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (fromFile.Type == SamplingAll)
            {
                return true;
            }

            if (fromFile.Qty != inDb.Qty)
            {
                return false;
            }

            return fromFile.Type != SamplingTable
                || (string.Equals(fromFile.Strictness, inDb.Strictness, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(fromFile.Level, inDb.Level, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>ข้อความที่คนอ่านเข้าใจ ใช้ทั้งค่าจากไฟล์และค่าใน DB</summary>
        public static string Describe(SamplingSetting setting)
        {
            // เขียนสั้นๆ แบบเดียวกับเอกสาร ST-QA-ZZ5 คนอ่านเทียบกับเอกสารได้ทันที
            if (setting == null) { return "ไม่เช็ค"; }
            if (setting.Type == null) { return "เช็ค (ยังไม่ได้ตั้งวิธีสุ่ม)"; }

            switch (setting.Type)
            {
                case SamplingAll:
                    return "All";
                case SamplingTable:
                    return $"{setting.Level} {setting.Strictness}" + (setting.Qty > 0 ? $" Cavity ≥{setting.Qty}" : string.Empty);
                case SamplingFix:
                    return $"{setting.Qty} Pcs";
                case SamplingPerCavity:
                    return $"{setting.Qty} Pc/Cavity";
                case SamplingPercent:
                    return $"{setting.Qty}% / Lot";
                case "N/A":
                    return "เช็ค (Inspection Type = N/A)";
                default:
                    return $"{setting.Type} {setting.Qty}";
            }
        }

        /// <summary>ตัวที่น่าจะพิมพ์ผิด : ชื่อก่อนขีดตัวสุดท้ายเหมือนกัน หรือชื่อหนึ่งขึ้นต้นด้วยอีกชื่อ (RFLBC110-IN กับ RFLBC110-INT)</summary>
        private static IEnumerable<string> SimilarMCodes(string mCode, IEnumerable<string> dbCodes)
        {
            string code = mCode.ToUpperInvariant();
            string baseCode = BaseCode(code);

            return dbCodes
                .Where(db =>
                {
                    string other = db.ToUpperInvariant();
                    return BaseCode(other) == baseCode || other.StartsWith(code, StringComparison.Ordinal) || code.StartsWith(other + "-", StringComparison.Ordinal);
                })
                .OrderBy(db => db, StringComparer.OrdinalIgnoreCase);
        }

        private static string BaseCode(string code)
        {
            int dash = code.LastIndexOf('-');
            return dash > 0 ? code.Substring(0, dash) : code;
        }

        private static string Text(DataRow row, string column)
        {
            if (!row.Table.Columns.Contains(column) || row[column] == DBNull.Value) { return string.Empty; }

            return Convert.ToString(row[column], CultureInfo.InvariantCulture).Trim();
        }
    }

    /// <summary>วิธีสุ่มของ 1 ขั้น (ทั้งก้อนเป็น null = ไม่เช็คขั้นนี้)</summary>
    internal sealed class SamplingSetting
    {
        /// <summary>ชื่อตาม info_sampling_type : All / Fix / Sampling Table / Pc/Cavity / % Lot Size Receive (null = เช็คแต่ยังไม่ได้ตั้ง)</summary>
        public string Type { get; set; }

        public int Qty { get; set; }

        /// <summary>Normal / Reduce ใช้เฉพาะ Sampling Table</summary>
        public string Strictness { get; set; }

        /// <summary>S-1 .. S-4 , I .. III ใช้เฉพาะ Sampling Table</summary>
        public string Level { get; set; }
    }

    internal enum ImportChangeKind
    {
        Sampling,   // เปิด/ปิด/แก้วิธีสุ่มของ 1 ขั้นตรวจ
        KeepData,
        Packing,    // เปิด Packing เป็น Check
        Status,     // ปรับ M-CODE ที่ไม่มีในไฟล์เป็น InActive
        NewMCode    // สร้าง M-CODE ที่ยังไม่มีในโปรแกรม
    }

    /// <summary>1 รายการที่ติ๊กเลือกได้ในหน้า Preview</summary>
    internal sealed class ImportChange
    {
        public ImportChangeKind Kind { get; set; }
        public string MCode { get; set; }
        public int ExcelRow { get; set; }
        public string Item { get; set; }
        public string FileText { get; set; }
        public string NewText { get; set; }
        public string CurrentText { get; set; }

        /// <summary>บันทึกแล้วยังต้องไปเติมอะไรที่ Revise (คำเดียวกับคอลัมน์ Missing Setup) ว่าง = ใช้ได้เลย</summary>
        public string Missing { get; set; } = string.Empty;

        // ค่าที่จะเขียนจริง เก็บไว้ให้ส่วนบันทึกใช้
        public bool? NewActive { get; set; }               // Status
        public bool? NewKeepData { get; set; }             // KeepData , NewMCode
        public int CheckIndex { get; set; } = -1;          // Sampling : ตาม InspectionSettingImport.CheckNames
        public SamplingSetting NewSampling { get; set; }   // Sampling : null = ปิดขั้นนี้
        public SamplingSetting[] NewChecks { get; set; }   // NewMCode : ตาม CheckNames , null = ไม่เช็คขั้นนั้น

        // Cavity ปัจจุบันของ M-CODE ใช้เฉพาะตอนขั้นนี้ยังไม่มีแถววิธีสุ่ม
        public int CavityQty { get; set; }
        public string CavityName { get; set; }
    }

    internal sealed class ImportSaveResult
    {
        /// <summary>ไฟล์สำรองค่าเดิม (null ถ้าเลือกแค่ M-CODE ใหม่ ไม่มีค่าเดิมให้สำรอง)</summary>
        public string BackupPath { get; set; }

        /// <summary>M-CODE ที่บันทึกแล้วยังใช้งานอยู่ แต่ยังต้องไปเติมที่ Revise : M-CODE , สิ่งที่ขาด</summary>
        public List<KeyValuePair<string, string>> MissingSetup { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>บันทึกสำเร็จ แต่อ่านผลหลังบันทึกไม่ได้</summary>
        public bool MissingCheckFailed { get; set; }
    }

    /// <summary>ช่องที่อ่านไม่ออก หรือแถวที่ข้าม ไม่แตะค่าใน DB</summary>
    internal sealed class ImportProblem
    {
        public string MCode { get; set; }
        public int ExcelRow { get; set; }
        public string Item { get; set; }
        public string FileText { get; set; }
        public string Reason { get; set; }
        public string CurrentText { get; set; }
    }

    internal sealed class ImportNewMCode
    {
        public string MCode { get; set; }
        public int ExcelRow { get; set; }
        public string Vendor { get; set; }
        public string PartName { get; set; }
        public string KeepText { get; set; }
        public string[] CheckTexts { get; set; }
        public string SimilarInDb { get; set; }

        /// <summary>ค่าที่จะตั้งตามไฟล์ แบบสั้น เช่น "Keep Data · Appearance All"</summary>
        public string FileSummary { get; set; }

        /// <summary>เหตุผลที่สร้างไม่ได้ (ว่าง = สร้างได้)</summary>
        public string BlockReason { get; set; }

        /// <summary>สร้างแล้วต้องไปเติมอะไรที่ Revise</summary>
        public string Missing { get; set; }

        /// <summary>รายการสร้าง M-CODE นี้ (null = สร้างไม่ได้ ดู BlockReason)</summary>
        public ImportChange Create { get; set; }
    }

    internal sealed class ImportMissingMCode
    {
        public string MCode { get; set; }
        public string Status { get; set; }

        /// <summary>M-CODE ในไฟล์ที่ไม่มีในโปรแกรมแต่ชื่อคล้ายตัวนี้ (อาจเป็นตัวเดียวกันที่เอกสารพิมพ์ผิด)</summary>
        public string SimilarInFile { get; set; }

        /// <summary>รายการปรับเป็น InActive (null = InActive อยู่แล้ว)</summary>
        public ImportChange Inactivate { get; set; }
    }

    internal sealed class ImportPreview
    {
        public string FilePath { get; set; }
        public string SheetName { get; set; }
        public int TotalInFile { get; set; }
        public int SameCount { get; set; }
        public List<ImportChange> Changes { get; } = new List<ImportChange>();
        public List<ImportProblem> Problems { get; } = new List<ImportProblem>();
        public List<ImportNewMCode> NewMCodes { get; } = new List<ImportNewMCode>();
        public List<ImportMissingMCode> NotInFile { get; } = new List<ImportMissingMCode>();

        public int ChangedMCodeCount => Changes.Select(change => change.MCode).Distinct(StringComparer.OrdinalIgnoreCase).Count();

        public int InactivateCount => NotInFile.Count(item => item.Inactivate != null);
    }
}
