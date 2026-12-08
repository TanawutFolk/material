using RawMat.Controllers;
using RawMat.Property;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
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
    /// ส่วน Packing / Cavity / จุดวัด / วิธีทดสอบ Function / Status ไม่มีในไฟล์ จึงไม่แตะ
    ///
    /// เวอร์ชันนี้อ่านอย่างเดียว ยังไม่มีส่วนเขียน DB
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

        // ข้อความในเอกสารจริงเขียนได้หลายแบบ (เว้นวรรค / ขึ้นบรรทัด / Pc Pcs. ต่างกัน) ยุบช่องว่างก่อนแล้วค่อยเทียบ
        private static readonly Regex SamplingTableText = new Regex(
            @"^(S-[1-4]|I{1,3})\s+(Normal|Reduce)(?:\s+Cavity\s*(?:≥|>=)\s*(\d+)\s*(?:pcs?\.?)?)?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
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
            if (existing.Count > 0)
            {
                DataTable detail = controller.SearchInspectionSettingExport(new SettingProperty { Export_M_CODE_List = existing });
                if (detail == null) { return null; }

                foreach (DataRow row in detail.Rows)
                {
                    current[Text(row, "M_CODE")] = row;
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
                    preview.NewMCodes.Add(new ImportNewMCode
                    {
                        MCode = fileRow.MCode,
                        ExcelRow = fileRow.ExcelRow,
                        Vendor = fileRow.Vendor,
                        PartName = fileRow.PartName,
                        KeepText = fileRow.KeepData == null ? fileRow.KeepText : (fileRow.KeepData.Value ? "Keep" : "No"),
                        CheckTexts = fileRow.Checks.Select((check, i) => check.Readable ? Describe(check.Setting) : "อ่านไม่ออก : " + CollapseSpaces(fileRow.CheckTexts[i])).ToArray(),
                        SimilarInDb = string.Join(", ", SimilarMCodes(fileRow.MCode, dbStatus.Keys))
                    });
                    continue;
                }

                int changesBefore = preview.Changes.Count;
                int problemsBefore = preview.Problems.Count;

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

                    preview.Changes.Add(new ImportChange
                    {
                        MCode = fileRow.MCode,
                        ExcelRow = fileRow.ExcelRow,
                        Item = CheckNames[i],
                        FileText = fileRow.CheckTexts[i],
                        NewText = Describe(fromFile.Setting),
                        CurrentText = Describe(inDb),
                        CheckIndex = i,
                        NewSampling = fromFile.Setting
                    });
                }

                if (preview.Changes.Count == changesBefore && preview.Problems.Count == problemsBefore)
                {
                    preview.SameCount++;
                }
            }

            var inFile = new HashSet<string>(parsed.Rows.Select(row => row.MCode), StringComparer.OrdinalIgnoreCase);
            preview.NotInFile.AddRange(dbStatus
                .Where(pair => !inFile.Contains(pair.Key))
                .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
                .Select(pair => new ImportMissingMCode { MCode = pair.Key, Status = pair.Value }));

            return preview;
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
            if (setting == null) { return "ไม่เช็ค"; }
            if (setting.Type == null) { return "เช็ค แต่ยังไม่ได้ตั้งวิธีสุ่ม"; }

            switch (setting.Type)
            {
                case SamplingAll:
                    return "All (ตรวจทุกชิ้น)";
                case SamplingTable:
                    return $"Sampling Table {setting.Level} {setting.Strictness}" + (setting.Qty > 0 ? $" / Cavity ≥ {setting.Qty}" : string.Empty);
                case SamplingFix:
                    return $"Fix {setting.Qty} Pcs";
                case SamplingPerCavity:
                    return $"{setting.Qty} Pc/Cavity";
                case SamplingPercent:
                    return $"{setting.Qty} % ของ Lot";
                case "N/A":
                    return "เช็ค แต่ Inspection Type = N/A";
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

    /// <summary>1 ช่องที่ค่าในไฟล์ต่างจาก DB</summary>
    internal sealed class ImportChange
    {
        public string MCode { get; set; }
        public int ExcelRow { get; set; }
        public string Item { get; set; }
        public string FileText { get; set; }
        public string NewText { get; set; }
        public string CurrentText { get; set; }

        // ค่าที่จะเขียนจริง เก็บไว้ให้ส่วนบันทึกใช้
        public bool? NewKeepData { get; set; }
        public int CheckIndex { get; set; } = -1;          // ตาม InspectionSettingImport.CheckNames , -1 = Keep Data
        public SamplingSetting NewSampling { get; set; }   // null = ปิดขั้นนี้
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
    }

    internal sealed class ImportMissingMCode
    {
        public string MCode { get; set; }
        public string Status { get; set; }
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
    }
}
