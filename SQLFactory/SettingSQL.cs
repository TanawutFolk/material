using RawMat.Property;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace RawMat.SQLFactory
{
    public class SettingSQL
    {
        private string sql;

        private string CleanSqlText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "" : value.Trim().Replace("'", "''");
        }

        private string ToBitValue(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "0";
            }

            value = value.Trim();

            if (value == "1" ||
                value.Equals("YES", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("Y", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("NEED", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("ACTIVE", StringComparison.OrdinalIgnoreCase) ||
                value.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
            {
                return "1";
            }

            return "0";
        }

        private string ToSqlTextOrNull(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "NULL";
            }

            return $"'{CleanSqlText(value)}'";
        }

        private string GetSqlValue(DataRow row, string columnName)
        {
            if (row == null || row.RowState == DataRowState.Deleted || !row.Table.Columns.Contains(columnName))
            {
                return "";
            }

            return row[columnName]?.ToString() ?? "";
        }

        private List<string> BuildSaveEquipmentSettingSql(string tableName, string mCode, DataTable equipmentRows)
        {
            var sqlList = new List<string>
            {
                $"DELETE FROM {tableName} WHERE M_CODE = '{CleanSqlText(mCode)}';"
            };

            if (equipmentRows == null)
            {
                return sqlList;
            }

            foreach (DataRow row in equipmentRows.Rows)
            {
                if (row.RowState == DataRowState.Deleted)
                {
                    continue;
                }

                string pointOrder = GetSqlValue(row, "POINT_ORDER");
                string equipmentType = GetSqlValue(row, "EQUIPMENT_TYPE");
                string pointName = GetSqlValue(row, "POINT_NAME");
                string pointCal = GetSqlValue(row, "POINT_CAL");
                string criteriaMin = GetSqlValue(row, "CRITERIA_MIN");
                string criteriaMax = GetSqlValue(row, "CRITERIA_MAX");
                string unit = GetSqlValue(row, "UNIT");

                // หน้า Function ไม่มีแนวคิดจุดตัดสิน OK/NG ตาราง info_function_equipment
                // จึงไม่มีคอลัมน์ JUDGE_TYPE ต้องไม่ใส่เข้าไปใน INSERT
                bool hasJudgeType = tableName != "info_function_equipment";
                string judgeType = GetSqlValue(row, "JUDGE_TYPE");

                if (string.IsNullOrWhiteSpace(pointOrder) &&
                    string.IsNullOrWhiteSpace(equipmentType) &&
                    string.IsNullOrWhiteSpace(pointName) &&
                    string.IsNullOrWhiteSpace(criteriaMin) &&
                    string.IsNullOrWhiteSpace(criteriaMax))
                {
                    continue;
                }

                sqlList.Add($@"
                    INSERT INTO {tableName}
                    (
                        M_CODE,
                        POINT_ORDER,
                        EQUIPMENT_TYPE,
                        POINT_NAME,
                        POINT_CAL,
                        CRITERIA_MIN,
                        CRITERIA_MAX,
                        UNIT{(hasJudgeType ? "," + Environment.NewLine + "                        JUDGE_TYPE" : "")}
                    )
                    VALUES
                    (
                        '{CleanSqlText(mCode)}',
                        {ToSqlTextOrNull(pointOrder)},
                        {ToSqlTextOrNull(equipmentType)},
                        {ToSqlTextOrNull(pointName)},
                        {ToSqlTextOrNull(string.IsNullOrWhiteSpace(pointCal) ? "0" : pointCal)},
                        {ToSqlTextOrNull(criteriaMin)},
                        {ToSqlTextOrNull(criteriaMax)},
                        {ToSqlTextOrNull(unit)}{(hasJudgeType ? "," + Environment.NewLine + "                        " + (string.IsNullOrWhiteSpace(judgeType) ? "1" : judgeType) : "")}
                    );");
            }

            return sqlList;
        }

        public string SearchInspectionSettingList(SettingProperty dataItem)
        {
            string mCodeSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_M_CODE);
            string statusSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_Status);
            sql = $@"
                SELECT
                    a.M_CODE AS `M Code`,
                    CASE WHEN a.Keep_Data_Need = 1 THEN 'Keep' ELSE 'No' END AS `Keep Data`,
                    CASE WHEN a.Packing_Check_Mode = 1 THEN 'Check' ELSE 'No' END AS `Packing Check`,
                    CASE WHEN a.Regular_Check_Need = 1 THEN 'Check' ELSE 'No' END AS `Regular Check`,

                    CASE WHEN a.Function_Check_Need = 1 THEN 'Check' ELSE 'No' END AS `Function Check`,
                    CASE WHEN a.Dimension_Check_Need = 1 THEN 'Check' ELSE 'No' END AS `Dimension Check`,
                    CASE WHEN a.Appearance_Check_Need = 1 THEN 'Check' ELSE 'No' END AS `Appearance Check`,
                    CASE WHEN IFNULL(a.INUSE, 1) = 1 THEN 'Active' ELSE 'InActive' END AS `Status`,
                    {MissingSetupSql("a")} AS `Missing Setup`
                FROM info_mat_inspection_list a
                WHERE 1=1 ";

            // ถ้ามีการพิมพ์คำค้นหา ให้เพิ่มเงื่อนไข LIKE เข้าไป
            if (!string.IsNullOrWhiteSpace(mCodeSearch))
            {
                sql += $" AND a.M_CODE LIKE '%{mCodeSearch}%' ";
            }
            if (!string.IsNullOrWhiteSpace(statusSearch))
            {
                sql += $" AND IFNULL(a.INUSE, 1) = '{statusSearch}' ";
            }
            if (dataItem != null && dataItem.Search_Missing_Setup)
            {
                sql += $" AND {MissingSetupSql("a")} <> '' ";
            }
            return sql;
        }

        // ─── ค่าตั้งครบพอให้หน้าตรวจรับใช้ได้ไหม (คอลัมน์ Missing Setup) ───────────────────
        // กฎตามหน้าตรวจรับ (userControlSelectDimension.cs / userControlSelectRegular.cs ...)
        //   Regular Point / Dimension Point : เปิดเช็คแต่ไม่มีจุดวัด หน้าตรวจไม่ให้เข้า
        //   Function Method : เปิดเช็คแต่ไม่มีวิธีทดสอบและไม่มี Equipment ผู้ตรวจไม่รู้ว่าต้องทดสอบอะไร
        //   Cavity : Pc/Cavity หรือ Sampling Table แบบ Cavity ≥ n แต่ไม่มี Cavity , ชื่อ Cavity น้อยกว่าจำนวน , Fix ที่มี Cavity
        //   Sampling : เปิดเช็คแต่ยังไม่ได้ตั้งวิธีสุ่ม หรือตั้งไม่ครบ
        // หน้า Preview ของ Import คาดค่าล่วงหน้าด้วยกฎเดียวกัน (InspectionSettingImport.PredictMissing) แก้ต้องแก้คู่กัน
        // รหัส Sampling_Type ตาม info_sampling_type : 1 All , 2 Fix , 3 Sampling Table , 4 Pc/Cavity , 5 % Lot Size
        private static string MissingSetupSql(string a)
        {
            var samplingBad = new List<string>();
            var cavityBad = new List<string>();

            foreach (var (_, table, needColumn) in ExportSamplingTables)
            {
                samplingBad.Add($@"({a}.{needColumn} = 1 AND NOT EXISTS (
                        SELECT 1 FROM {table} s WHERE s.M_Code = {a}.M_CODE
                          AND (s.Sampling_Type = 1
                               OR (s.Sampling_Type = 3 AND s.Strictness_Type > 0 AND s.Strictness_Level > 0)
                               OR (s.Sampling_Type IN (2, 4, 5) AND s.Sampling_Qty > 0))))");

                cavityBad.Add($@"({a}.{needColumn} = 1 AND EXISTS (
                        SELECT 1 FROM {table} s WHERE s.M_Code = {a}.M_CODE
                          AND ((IFNULL(s.Cavity_Qty, 0) = 0 AND (s.Sampling_Type = 4 OR (s.Sampling_Type = 3 AND s.Sampling_Qty > 0)))
                               OR (s.Sampling_Type = 2 AND s.Cavity_Qty > 0)
                               OR (s.Cavity_Qty > 0 AND IF(TRIM(IFNULL(s.Cavity_Name, '')) = '', 0,
                                       CHAR_LENGTH(s.Cavity_Name) - CHAR_LENGTH(REPLACE(s.Cavity_Name, ',', '')) + 1) < s.Cavity_Qty))))");
            }

            return $@"CONCAT_WS(', ',
                    CASE WHEN {a}.Regular_Check_Need = 1
                          AND NOT EXISTS (SELECT 1 FROM info_regular_equipment e WHERE e.M_CODE = {a}.M_CODE) THEN 'Regular Point' END,
                    CASE WHEN {a}.Function_Check_Need = 1
                          AND NOT EXISTS (SELECT 1 FROM info_function_check_method m WHERE m.M_CODE = {a}.M_CODE AND m.INUSE = 1)
                          AND NOT EXISTS (SELECT 1 FROM info_function_equipment e WHERE e.M_CODE = {a}.M_CODE) THEN 'Function Method' END,
                    CASE WHEN {a}.Dimension_Check_Need = 1
                          AND NOT EXISTS (SELECT 1 FROM info_dimension_equipment e WHERE e.M_CODE = {a}.M_CODE) THEN 'Dimension Point' END,
                    CASE WHEN {string.Join(" OR ", cavityBad)} THEN 'Cavity' END,
                    CASE WHEN {string.Join(" OR ", samplingBad)} THEN 'Sampling' END)";
        }

        /// <summary>
        /// ให้หน้า Import ใช้ : 1 แถว = 1 M-CODE ที่มีในโปรแกรม
        /// Packing_Check_Mode ดิบ (1 Check , 2 Print , 0/NULL ไม่เช็ค) + มีจุดวัด/วิธีทดสอบไหม (ไม่สนว่าเปิดเช็คอยู่ไหม) + Missing Setup ตอนนี้
        /// </summary>
        public string SearchInspectionSetupStatus(SettingProperty dataItem)
        {
            sql = $@"
                SELECT
                    a.M_CODE,
                    IFNULL(a.INUSE, 1) AS INUSE,
                    IFNULL(a.Packing_Check_Mode, 0) AS PACKING_MODE,
                    EXISTS (SELECT 1 FROM info_regular_equipment e WHERE e.M_CODE = a.M_CODE) AS HAS_REG_POINT,
                    EXISTS (SELECT 1 FROM info_dimension_equipment e WHERE e.M_CODE = a.M_CODE) AS HAS_DIM_POINT,
                    (EXISTS (SELECT 1 FROM info_function_check_method m WHERE m.M_CODE = a.M_CODE AND m.INUSE = 1)
                     OR EXISTS (SELECT 1 FROM info_function_equipment e WHERE e.M_CODE = a.M_CODE)) AS HAS_FUNC_METHOD,
                    {MissingSetupSql("a")} AS MISSING_SETUP
                FROM info_mat_inspection_list a
                WHERE a.M_CODE IN ({ToSqlInList(dataItem?.Export_M_CODE_List)})
                ORDER BY a.M_CODE;";

            return sql;
        }

        public string SearchInspectionSettingByMCode(SettingProperty dataItem)
        {
            sql = @"
                SELECT 
                    a.M_CODE AS `M Code`,
                    CASE WHEN a.Keep_Data_Need = 1 THEN 'Yes' ELSE 'No' END AS `Data Result`,
                    CASE WHEN a.Packing_Check_Mode = 1 THEN 'Yes' ELSE 'No' END AS `Packing Check`,
                    CASE WHEN a.Regular_Check_Need = 1 THEN 'Yes' ELSE 'No' END AS `Regular Check`,
                    a.Regular_Check_Ref AS `Regular Ref`,
                    CASE WHEN a.Function_Check_Need = 1 THEN 'Yes' ELSE 'No' END AS `Function Check`,
                    CASE WHEN a.Dimension_Check_Need = 1 THEN 'Yes' ELSE 'No' END AS `Dimension Check`,
                    CASE WHEN a.Appearance_Check_Need = 1 THEN 'Yes' ELSE 'No' END AS `Appearance Check`,
                    IFNULL(a.INUSE, 1) AS INUSE,

                    -- เรียงลำดับคอลัมน์ให้ตรงเป๊ะตาม Database
                    -- 1. Regular
                    r.Cavity_Qty AS Reg_Cavity_Qty, r.Sampling_Type AS Reg_Sampling_Type, r.Sampling_Qty AS Reg_Sampling_Qty, 
                    r.Strictness_Type AS Reg_Strictness_Type, r.Strictness_Level AS Reg_Strictness_Level, r.Cavity_Name AS Reg_Cavity_Name,

                    -- 2. Function
                    f.Cavity_Qty AS Func_Cavity_Qty, f.Sampling_Type AS Func_Sampling_Type, f.Sampling_Qty AS Func_Sampling_Qty, 
                    f.Strictness_Type AS Func_Strictness_Type, f.Strictness_Level AS Func_Strictness_Level, f.Cavity_Name AS Func_Cavity_Name,

                    -- 3. Dimension
                    d.Cavity_Qty AS Dim_Cavity_Qty, d.Sampling_Type AS Dim_Sampling_Type, d.Sampling_Qty AS Dim_Sampling_Qty, 
                    d.Strictness_Type AS Dim_Strictness_Type, d.Strictness_Level AS Dim_Strictness_Level, d.Cavity_Name AS Dim_Cavity_Name,

                    -- 4. Appearance
                    ap.Cavity_Qty AS App_Cavity_Qty, ap.Sampling_Type AS App_Sampling_Type, ap.Sampling_Qty AS App_Sampling_Qty, 
                    ap.Strictness_Type AS App_Strictness_Type, ap.Strictness_Level AS App_Strictness_Level, ap.Cavity_Name AS App_Cavity_Name

                FROM info_mat_inspection_list a
                LEFT JOIN info_regular_sampling r ON a.M_CODE = r.M_Code
                LEFT JOIN info_function_sampling f ON a.M_CODE = f.M_Code
                LEFT JOIN info_dimension_sampling d ON a.M_CODE = d.M_Code
                LEFT JOIN info_appearance_sampling ap ON a.M_CODE = ap.M_Code
                WHERE a.M_CODE = 'dataItem.M_CODE' ";

            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));

            return sql;
        }

        // ─── Export ค่าตั้ง Inspection แบบครบรายละเอียด ดู ViewsMaterial/Setting/InspectionSettingExport.cs ───

        // ตาราง sampling ของแต่ละขั้น : prefix ชื่อคอลัมน์ผลลัพธ์ , ตาราง , คอลัมน์ธงว่าเช็คขั้นนี้ไหม
        private static readonly (string Prefix, string Table, string NeedColumn)[] ExportSamplingTables =
        {
            ("REG",  "info_regular_sampling",    "Regular_Check_Need"),
            ("FUNC", "info_function_sampling",   "Function_Check_Need"),
            ("DIM",  "info_dimension_sampling",  "Dimension_Check_Need"),
            ("APP",  "info_appearance_sampling", "Appearance_Check_Need")
        };

        private string ToSqlInList(IEnumerable<string> values)
        {
            List<string> items = (values ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => $"'{CleanSqlText(value)}'")
                .ToList();

            // IN () ว่างเป็น syntax error ใส่ NULL แทน ได้ผลเป็น 0 แถว
            return items.Count == 0 ? "NULL" : string.Join(", ", items);
        }

        /// <summary>1 แถว = 1 M-CODE : ธงว่าเช็คขั้นไหน + วิธีสุ่มตัวอย่างของทั้ง 4 ขั้น (แปลงรหัสเป็นชื่อแล้ว)</summary>
        public string SearchInspectionSettingExport(SettingProperty dataItem)
        {
            var select = new StringBuilder(@"
                SELECT
                    a.M_CODE,
                    CASE WHEN IFNULL(a.INUSE, 1) = 1 THEN 'Active' ELSE 'InActive' END AS STATUS_TEXT,
                    CASE WHEN a.Keep_Data_Need = 1 THEN 'Keep' ELSE 'No' END AS KEEP_DATA_TEXT,
                    CASE WHEN a.Packing_Check_Mode = 1 THEN 'Check' ELSE 'No' END AS PACKING_TEXT");
            var joins = new StringBuilder();

            foreach (var (prefix, table, needColumn) in ExportSamplingTables)
            {
                string s = prefix.ToLowerInvariant();

                select.Append($@",
                    CASE WHEN a.{needColumn} = 1 THEN 'Check' ELSE 'No' END AS {prefix}_CHECK,
                    {s}.Cavity_Qty AS {prefix}_CAVITY_QTY,
                    {s}.Cavity_Name AS {prefix}_CAVITY_NAME,
                    {s}_type.Sampling_Type_Name AS {prefix}_SAMPLING_TYPE,
                    {s}.Sampling_Qty AS {prefix}_SAMPLING_QTY,
                    {s}_strict.Strictness_Name AS {prefix}_STRICTNESS_TYPE,
                    {s}_level.Strictness_Level_Name AS {prefix}_STRICTNESS_LEVEL");

                joins.Append($@"
                LEFT JOIN {table} {s} ON {s}.M_Code = a.M_CODE
                LEFT JOIN info_sampling_type {s}_type ON {s}_type.Sampling_Type = {s}.Sampling_Type
                LEFT JOIN info_strictness_type {s}_strict ON {s}_strict.Strictness_Type = {s}.Strictness_Type
                LEFT JOIN info_strictness_level {s}_level ON {s}_level.Strictness_Level = {s}.Strictness_Level");
            }

            sql = select + @"
                FROM info_mat_inspection_list a" + joins + $@"
                WHERE a.M_CODE IN ({ToSqlInList(dataItem?.Export_M_CODE_List)})
                ORDER BY a.M_CODE;";

            return sql;
        }

        /// <summary>
        /// 1 แถว = 1 จุดวัด ของ Regular / Function / Dimension (คอลัมน์ CHECK_KIND บอกว่าเป็นของขั้นไหน)
        /// เอาเฉพาะขั้นที่เปิดเช็คอยู่ : ขั้นที่ปิดไปแล้วอาจยังมีจุดวัดเก่าค้างใน DB และหน้า Revise ก็ไม่โชว์
        /// </summary>
        public string SearchInspectionPointExport(SettingProperty dataItem)
        {
            string inList = ToSqlInList(dataItem?.Export_M_CODE_List);

            // info_function_equipment ไม่มีคอลัมน์ JUDGE_TYPE (หน้า Function ไม่มีจุดแบบตัดสิน OK/NG)
            sql = $@"
                SELECT 'Regular' AS CHECK_KIND, e.M_CODE, e.POINT_ORDER, t.Equipment_Name AS EQUIPMENT_NAME, e.POINT_NAME,
                       e.CRITERIA_MIN, e.CRITERIA_MAX, e.UNIT, e.JUDGE_TYPE, j.JUDGE_TYPE_NAME
                FROM info_regular_equipment e
                JOIN info_mat_inspection_list a ON a.M_CODE = e.M_CODE AND a.Regular_Check_Need = 1
                LEFT JOIN info_equipment_type t ON t.Equipment_Type = e.EQUIPMENT_TYPE
                LEFT JOIN info_judge_type j ON j.JUDGE_TYPE = e.JUDGE_TYPE
                WHERE e.M_CODE IN ({inList})

                UNION ALL

                SELECT 'Function', e.M_CODE, e.POINT_ORDER, t.Equipment_Name, e.POINT_NAME,
                       e.CRITERIA_MIN, e.CRITERIA_MAX, e.UNIT, NULL, NULL
                FROM info_function_equipment e
                JOIN info_mat_inspection_list a ON a.M_CODE = e.M_CODE AND a.Function_Check_Need = 1
                LEFT JOIN info_equipment_type t ON t.Equipment_Type = e.EQUIPMENT_TYPE
                WHERE e.M_CODE IN ({inList})

                UNION ALL

                SELECT 'Dimension', e.M_CODE, e.POINT_ORDER, t.Equipment_Name, e.POINT_NAME,
                       e.CRITERIA_MIN, e.CRITERIA_MAX, e.UNIT, e.JUDGE_TYPE, j.JUDGE_TYPE_NAME
                FROM info_dimension_equipment e
                JOIN info_mat_inspection_list a ON a.M_CODE = e.M_CODE AND a.Dimension_Check_Need = 1
                LEFT JOIN info_equipment_type t ON t.Equipment_Type = e.EQUIPMENT_TYPE
                LEFT JOIN info_judge_type j ON j.JUDGE_TYPE = e.JUDGE_TYPE
                WHERE e.M_CODE IN ({inList})

                ORDER BY CHECK_KIND, M_CODE, POINT_ORDER;";

            return sql;
        }

        /// <summary>1 แถว = 1 ข้อวิธีทดสอบ Function (เฉพาะ M-CODE ที่เปิดเช็ค Function อยู่)</summary>
        public string SearchFunctionCheckMethodExport(SettingProperty dataItem)
        {
            sql = $@"
                SELECT m.M_CODE, m.CHECK_ORDER, m.CHECK_DETAIL
                FROM info_function_check_method m
                JOIN info_mat_inspection_list a ON a.M_CODE = m.M_CODE AND a.Function_Check_Need = 1
                WHERE m.INUSE = 1
                  AND m.M_CODE IN ({ToSqlInList(dataItem?.Export_M_CODE_List)})
                ORDER BY m.M_CODE, m.CHECK_ORDER;";

            return sql;
        }

        /// <summary>
        /// คำสั่งบันทึกค่าที่เลือกจากหน้า Import (รันใน transaction เดียวด้วย UpdateBySqlList)
        /// - M-CODE ใหม่ : สร้างแบบ Active , Packing = Check , ขั้นตรวจปิดหมด (รายการถัดไปของตัวนั้นค่อยเปิดตามไฟล์)
        ///   แถววิธีสุ่ม Regular / Dimension / Appearance สร้างเปล่าไว้เหมือนหน้า Add New
        /// - Status : แก้ INUSE (ใช้ปรับ M-CODE ที่ไม่มีในไฟล์เป็น InActive)
        /// - Keep Data : แก้ Keep_Data_Need
        /// - Packing : เปิดเป็น Check เฉพาะตัวที่ยังไม่เช็ค (ตัวที่ตั้งเป็น Print = 2 ไม่แตะ)
        /// - ปิดขั้นตรวจ : ตั้ง *_Check_Need = 0 อย่างเดียว ไม่ลบแถววิธีสุ่ม/จุดวัด เปิดกลับมาค่าเดิมยังอยู่
        /// - เปิด/แก้ขั้นตรวจ : ตั้ง *_Check_Need = 1 แล้วแก้เฉพาะ Sampling_Type / Qty / Strictness
        ///   ถ้ายังไม่มีแถวค่อยสร้าง โดยใช้ Cavity ที่ส่งมา (ถ้ามีแถวแล้ว Cavity เดิมไม่ถูกแตะ)
        ///   ยกเว้น Fix : ล้าง Cavity ของขั้นนั้นเป็น 0 เพราะหน้าตรวจรับไม่ยอมให้ Fix มี Cavity
        /// </summary>
        public List<string> BuildImportInspectionSettingSql(SettingProperty dataItem)
        {
            var sqlList = new List<string>();

            foreach (InspectionImportItem item in dataItem?.Import_Items ?? new List<InspectionImportItem>())
            {
                string mCode = CleanSqlText(item.M_CODE);

                if (string.IsNullOrEmpty(mCode))
                {
                    throw new ArgumentException("Import item ไม่มี M_CODE");
                }

                if (item.Target == InspectionImportItem.TargetNewMCode)
                {
                    // ถ้ามีคนเพิ่ม M-CODE นี้ไปก่อนแล้ว จะไม่สร้างซ้ำ (หน้า Import เช็คก่อนบันทึกอีกชั้น)
                    sqlList.Add($@"
                        INSERT INTO info_mat_inspection_list
                            (M_CODE, Keep_Data_Need, Regular_Check_Need, Packing_Check_Mode, Function_Check_Need, Dimension_Check_Need, Appearance_Check_Need, INUSE)
                        SELECT '{mCode}', {(item.Need ? 1 : 0)}, 0, 1, 0, 0, 0, 1 FROM DUAL
                        WHERE NOT EXISTS (SELECT 1 FROM info_mat_inspection_list WHERE M_CODE = '{mCode}');");

                    foreach (string samplingTable in new[] { "info_regular_sampling", "info_dimension_sampling", "info_appearance_sampling" })
                    {
                        sqlList.Add($@"
                            INSERT INTO {samplingTable} (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                            VALUES ('{mCode}', 0, 0, 0, 0, 0, NULL)
                            ON DUPLICATE KEY UPDATE M_Code = M_Code;");
                    }
                    continue;
                }

                if (item.Target == InspectionImportItem.TargetPacking)
                {
                    sqlList.Add($"UPDATE info_mat_inspection_list SET Packing_Check_Mode = 1 WHERE M_CODE = '{mCode}' AND IFNULL(Packing_Check_Mode, 0) = 0;");
                    continue;
                }

                if (item.Target == InspectionImportItem.TargetStatus)
                {
                    sqlList.Add($"UPDATE info_mat_inspection_list SET INUSE = {(item.Need ? 1 : 0)} WHERE M_CODE = '{mCode}';");
                    continue;
                }

                if (item.Target == InspectionImportItem.TargetKeepData)
                {
                    sqlList.Add($"UPDATE info_mat_inspection_list SET Keep_Data_Need = {(item.Need ? 1 : 0)} WHERE M_CODE = '{mCode}';");
                    continue;
                }

                var (table, needColumn) = ImportCheckTable(item.Target);

                sqlList.Add($"UPDATE info_mat_inspection_list SET {needColumn} = {(item.Need ? 1 : 0)} WHERE M_CODE = '{mCode}';");

                if (!item.Need)
                {
                    continue;
                }

                int cavityQty = item.Clear_Cavity ? 0 : item.Cavity_Qty;
                string cavityName = item.Clear_Cavity ? "NULL" : ToSqlTextOrNull(item.Cavity_Name);
                string clearCavity = item.Clear_Cavity ? ", Cavity_Qty = 0, Cavity_Name = NULL" : string.Empty;

                sqlList.Add($@"
                    INSERT INTO {table} (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                    VALUES ('{mCode}', {cavityQty}, {item.Sampling_Type}, {item.Sampling_Qty}, {item.Strictness_Type}, {item.Strictness_Level}, {cavityName})
                    ON DUPLICATE KEY UPDATE Sampling_Type = VALUES(Sampling_Type), Sampling_Qty = VALUES(Sampling_Qty),
                                            Strictness_Type = VALUES(Strictness_Type), Strictness_Level = VALUES(Strictness_Level){clearCavity};");
            }

            return sqlList;
        }

        private static (string Table, string NeedColumn) ImportCheckTable(string target)
        {
            switch (target)
            {
                case InspectionImportItem.TargetRegular: return ("info_regular_sampling", "Regular_Check_Need");
                case InspectionImportItem.TargetFunction: return ("info_function_sampling", "Function_Check_Need");
                case InspectionImportItem.TargetDimension: return ("info_dimension_sampling", "Dimension_Check_Need");
                case InspectionImportItem.TargetAppearance: return ("info_appearance_sampling", "Appearance_Check_Need");
                default: throw new ArgumentException("Import item Target ไม่รู้จัก : " + target);
            }
        }

        public string SearchMCodeInMES(SettingProperty dataItem)
        {
            sql = @"
                SELECT 
                    b.ITEM_CODE_FOR_SUPPORT_MES AS M_CODE,
                    b.ITEM_EXTERNAL_SHORT_NAME AS Material_Name,
                    c.VENDOR_ID,
                    c.VENDOR_NAME
                FROM item_manufacturing b
                JOIN vendor c 
                    ON b.VENDOR_ID = c.VENDOR_ID
                WHERE b.ITEM_CODE_FOR_SUPPORT_MES = 'dataItem.M_CODE';
            ";

            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));

            return sql;
        }

        /// <summary>เหมือน SearchMCodeInMES (เช็คตอน Add New) แต่ทีเดียวหลายตัว ใช้กับ M-CODE ใหม่จากไฟล์ Import</summary>
        public string SearchMCodesInMES(SettingProperty dataItem)
        {
            sql = $@"
                SELECT b.ITEM_CODE_FOR_SUPPORT_MES AS M_CODE
                FROM item_manufacturing b
                JOIN vendor c ON b.VENDOR_ID = c.VENDOR_ID
                WHERE b.ITEM_CODE_FOR_SUPPORT_MES IN ({ToSqlInList(dataItem?.Export_M_CODE_List)});";

            return sql;
        }

        public string CountInspectionSettingByMCode(SettingProperty dataItem)
        {
            sql = @"
                SELECT COUNT(*) AS CNT
                FROM info_mat_inspection_list
                WHERE M_CODE = 'dataItem.M_CODE';
            ";

            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));

            return sql;
        }

        public string InsertInspectionSetting(SettingProperty dataItem)
        {
            sql = @"
                INSERT INTO info_mat_inspection_list
                (
                    M_CODE,
                    Keep_Data_Need,
                    Regular_Check_Need,
                    Packing_Check_Mode,
                    Function_Check_Need,
                    Dimension_Check_Need,
                    Appearance_Check_Need,
                    INUSE
                )
                VALUES
                (
                    'dataItem.M_CODE',
                    dataItem.Keep_Data_Need,
                    dataItem.Regular_Check_Need,
                    dataItem.Packing_Check_Mode,
                    dataItem.Function_Check_Need,
                    dataItem.Dimension_Check_Need,
                    dataItem.Appearance_Check_Need,
                    dataItem.INUSE
                );

                -- เรียงลำดับคอลัมน์ตอนบันทึกให้ตรงเป๊ะ
                INSERT INTO info_regular_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                VALUES ('dataItem.M_CODE', dataItem.Reg_Cavity_Qty, dataItem.Reg_Sampling_Type, dataItem.Reg_Sampling_Qty, dataItem.Reg_Strictness_Type, dataItem.Reg_Strictness_Level, dataItem.Reg_Cavity_Name)
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);

                DELETE FROM info_function_sampling
                WHERE M_Code = 'dataItem.M_CODE'
                  AND dataItem.Function_Check_Need = 0;

                INSERT INTO info_function_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                SELECT 'dataItem.M_CODE', dataItem.Func_Cavity_Qty, dataItem.Func_Sampling_Type, dataItem.Func_Sampling_Qty, dataItem.Func_Strictness_Type, dataItem.Func_Strictness_Level, dataItem.Func_Cavity_Name
                FROM DUAL
                WHERE dataItem.Function_Check_Need = 1
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);

                INSERT INTO info_dimension_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                VALUES ('dataItem.M_CODE', dataItem.Dim_Cavity_Qty, dataItem.Dim_Sampling_Type, dataItem.Dim_Sampling_Qty, dataItem.Dim_Strictness_Type, dataItem.Dim_Strictness_Level, dataItem.Dim_Cavity_Name)
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);

                INSERT INTO info_appearance_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                VALUES ('dataItem.M_CODE', dataItem.App_Cavity_Qty, dataItem.App_Sampling_Type, dataItem.App_Sampling_Qty, dataItem.App_Strictness_Type, dataItem.App_Strictness_Level, dataItem.App_Cavity_Name)
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);
            ";

            // Helper: ใส่ 0 แทนถ้าค่าว่าง (สำหรับ DB smallint)
            Func<string, string> toZero = v => string.IsNullOrWhiteSpace(v) ? "0" : v;

            // --- Master Logic ---
            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));
            sql = sql.Replace("dataItem.Keep_Data_Need", ToBitValue(dataItem.Keep_Data_Need));
            sql = sql.Replace("dataItem.Regular_Check_Need", ToBitValue(dataItem.Regular_Check_Need));
            sql = sql.Replace("dataItem.Packing_Check_Mode", ToBitValue(dataItem.Packing_Check_Mode));
            sql = sql.Replace("dataItem.Function_Check_Need", ToBitValue(dataItem.Function_Check_Need));
            sql = sql.Replace("dataItem.Dimension_Check_Need", ToBitValue(dataItem.Dimension_Check_Need));
            sql = sql.Replace("dataItem.Appearance_Check_Need", ToBitValue(dataItem.Appearance_Check_Need));
            sql = sql.Replace("dataItem.INUSE", ToBitValue(dataItem.INUSE));

            // --- Tab 1: Regular ---
            sql = sql.Replace("dataItem.Reg_Cavity_Qty", toZero(dataItem.Reg_Cavity_Qty));
            sql = sql.Replace("dataItem.Reg_Sampling_Type", toZero(dataItem.Reg_Sampling_Type));
            sql = sql.Replace("dataItem.Reg_Sampling_Qty", toZero(dataItem.Reg_Sampling_Qty));
            sql = sql.Replace("dataItem.Reg_Strictness_Type", toZero(dataItem.Reg_Strictness_Type));
            sql = sql.Replace("dataItem.Reg_Strictness_Level", toZero(dataItem.Reg_Strictness_Level));
            sql = sql.Replace("dataItem.Reg_Cavity_Name", ToSqlTextOrNull(dataItem.Reg_Cavity_Name));

            // --- Tab 2: Function ---
            sql = sql.Replace("dataItem.Func_Cavity_Qty", toZero(dataItem.Func_Cavity_Qty));
            sql = sql.Replace("dataItem.Func_Sampling_Type", toZero(dataItem.Func_Sampling_Type));
            sql = sql.Replace("dataItem.Func_Sampling_Qty", toZero(dataItem.Func_Sampling_Qty));
            sql = sql.Replace("dataItem.Func_Strictness_Type", toZero(dataItem.Func_Strictness_Type));
            sql = sql.Replace("dataItem.Func_Strictness_Level", toZero(dataItem.Func_Strictness_Level));
            sql = sql.Replace("dataItem.Func_Cavity_Name", ToSqlTextOrNull(dataItem.Func_Cavity_Name));

            // --- Tab 3: Dimension ---
            sql = sql.Replace("dataItem.Dim_Cavity_Qty", toZero(dataItem.Dim_Cavity_Qty));
            sql = sql.Replace("dataItem.Dim_Sampling_Type", toZero(dataItem.Dim_Sampling_Type));
            sql = sql.Replace("dataItem.Dim_Sampling_Qty", toZero(dataItem.Dim_Sampling_Qty));
            sql = sql.Replace("dataItem.Dim_Strictness_Type", toZero(dataItem.Dim_Strictness_Type));
            sql = sql.Replace("dataItem.Dim_Strictness_Level", toZero(dataItem.Dim_Strictness_Level));
            sql = sql.Replace("dataItem.Dim_Cavity_Name", ToSqlTextOrNull(dataItem.Dim_Cavity_Name));

            // --- Tab 4: Appearance ---
            sql = sql.Replace("dataItem.App_Cavity_Qty", toZero(dataItem.App_Cavity_Qty));
            sql = sql.Replace("dataItem.App_Sampling_Type", toZero(dataItem.App_Sampling_Type));
            sql = sql.Replace("dataItem.App_Sampling_Qty", toZero(dataItem.App_Sampling_Qty));
            sql = sql.Replace("dataItem.App_Strictness_Type", toZero(dataItem.App_Strictness_Type));
            sql = sql.Replace("dataItem.App_Strictness_Level", toZero(dataItem.App_Strictness_Level));
            sql = sql.Replace("dataItem.App_Cavity_Name", ToSqlTextOrNull(dataItem.App_Cavity_Name));

            return sql;
        }

        public string UpdateInspectionSetting(SettingProperty dataItem)
        {
            sql = @"
                UPDATE info_mat_inspection_list
                SET Keep_Data_Need = dataItem.Keep_Data_Need, 
                    Regular_Check_Need = dataItem.Regular_Check_Need, 
                    Packing_Check_Mode = dataItem.Packing_Check_Mode, 
                    Regular_Check_Ref = dataItem.Regular_Check_Ref,
                    Function_Check_Need = dataItem.Function_Check_Need, 
                    Dimension_Check_Need = dataItem.Dimension_Check_Need, 
                    Appearance_Check_Need = dataItem.Appearance_Check_Need, 
                    INUSE = dataItem.INUSE
                WHERE M_CODE = 'dataItem.M_CODE';

                -- เรียงลำดับคอลัมน์ตอนบันทึกให้ตรงเป๊ะ
                INSERT INTO info_regular_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                VALUES ('dataItem.M_CODE', dataItem.Reg_Cavity_Qty, dataItem.Reg_Sampling_Type, dataItem.Reg_Sampling_Qty, dataItem.Reg_Strictness_Type, dataItem.Reg_Strictness_Level, dataItem.Reg_Cavity_Name)
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);

                DELETE FROM info_function_sampling
                WHERE M_Code = 'dataItem.M_CODE'
                  AND dataItem.Function_Check_Need = 0;

                INSERT INTO info_function_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                SELECT 'dataItem.M_CODE', dataItem.Func_Cavity_Qty, dataItem.Func_Sampling_Type, dataItem.Func_Sampling_Qty, dataItem.Func_Strictness_Type, dataItem.Func_Strictness_Level, dataItem.Func_Cavity_Name
                FROM DUAL
                WHERE dataItem.Function_Check_Need = 1
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);

                INSERT INTO info_dimension_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                VALUES ('dataItem.M_CODE', dataItem.Dim_Cavity_Qty, dataItem.Dim_Sampling_Type, dataItem.Dim_Sampling_Qty, dataItem.Dim_Strictness_Type, dataItem.Dim_Strictness_Level, dataItem.Dim_Cavity_Name)
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);

                INSERT INTO info_appearance_sampling (M_Code, Cavity_Qty, Sampling_Type, Sampling_Qty, Strictness_Type, Strictness_Level, Cavity_Name)
                VALUES ('dataItem.M_CODE', dataItem.App_Cavity_Qty, dataItem.App_Sampling_Type, dataItem.App_Sampling_Qty, dataItem.App_Strictness_Type, dataItem.App_Strictness_Level, dataItem.App_Cavity_Name)
                ON DUPLICATE KEY UPDATE Cavity_Qty=VALUES(Cavity_Qty), Sampling_Type=VALUES(Sampling_Type), Sampling_Qty=VALUES(Sampling_Qty), Strictness_Type=VALUES(Strictness_Type), Strictness_Level=VALUES(Strictness_Level), Cavity_Name=VALUES(Cavity_Name);
            ";

            // Helper: ใส่ 0 แทนถ้าค่าว่าง (สำหรับ DB smallint)
            Func<string, string> toZero = v => string.IsNullOrWhiteSpace(v) ? "0" : v;

            // --- Master Logic ---
            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));
            sql = sql.Replace("dataItem.Keep_Data_Need", ToBitValue(dataItem.Keep_Data_Need));
            sql = sql.Replace("dataItem.Regular_Check_Need", ToBitValue(dataItem.Regular_Check_Need));
            sql = sql.Replace("dataItem.Packing_Check_Mode", ToBitValue(dataItem.Packing_Check_Mode));
            // หน้า M-Code Inspection / Monitor ไม่มีช่อง Regular Ref ค่านี้จึงว่างเสมอ
            // เดิมเขียน NULL ทับทุกครั้งที่กด Save ทำให้ Ref ที่ตั้งไว้หาย : ว่าง = คงค่าเดิมในฐาน
            sql = sql.Replace("dataItem.Regular_Check_Ref",
                string.IsNullOrWhiteSpace(dataItem.Regular_Check_Ref) ? "Regular_Check_Ref" : ToSqlTextOrNull(dataItem.Regular_Check_Ref));
            sql = sql.Replace("dataItem.Function_Check_Need", ToBitValue(dataItem.Function_Check_Need));
            sql = sql.Replace("dataItem.Dimension_Check_Need", ToBitValue(dataItem.Dimension_Check_Need));
            sql = sql.Replace("dataItem.Appearance_Check_Need", ToBitValue(dataItem.Appearance_Check_Need));
            sql = sql.Replace("dataItem.INUSE", ToBitValue(dataItem.INUSE));

            // --- Tab 1: Regular ---
            sql = sql.Replace("dataItem.Reg_Cavity_Qty", toZero(dataItem.Reg_Cavity_Qty));
            sql = sql.Replace("dataItem.Reg_Sampling_Type", toZero(dataItem.Reg_Sampling_Type));
            sql = sql.Replace("dataItem.Reg_Sampling_Qty", toZero(dataItem.Reg_Sampling_Qty));
            sql = sql.Replace("dataItem.Reg_Strictness_Type", toZero(dataItem.Reg_Strictness_Type));
            sql = sql.Replace("dataItem.Reg_Strictness_Level", toZero(dataItem.Reg_Strictness_Level));
            sql = sql.Replace("dataItem.Reg_Cavity_Name", ToSqlTextOrNull(dataItem.Reg_Cavity_Name));

            // --- Tab 2: Function ---
            sql = sql.Replace("dataItem.Func_Cavity_Qty", toZero(dataItem.Func_Cavity_Qty));
            sql = sql.Replace("dataItem.Func_Sampling_Type", toZero(dataItem.Func_Sampling_Type));
            sql = sql.Replace("dataItem.Func_Sampling_Qty", toZero(dataItem.Func_Sampling_Qty));
            sql = sql.Replace("dataItem.Func_Strictness_Type", toZero(dataItem.Func_Strictness_Type));
            sql = sql.Replace("dataItem.Func_Strictness_Level", toZero(dataItem.Func_Strictness_Level));
            sql = sql.Replace("dataItem.Func_Cavity_Name", ToSqlTextOrNull(dataItem.Func_Cavity_Name));

            // --- Tab 3: Dimension ---
            sql = sql.Replace("dataItem.Dim_Cavity_Qty", toZero(dataItem.Dim_Cavity_Qty));
            sql = sql.Replace("dataItem.Dim_Sampling_Type", toZero(dataItem.Dim_Sampling_Type));
            sql = sql.Replace("dataItem.Dim_Sampling_Qty", toZero(dataItem.Dim_Sampling_Qty));
            sql = sql.Replace("dataItem.Dim_Strictness_Type", toZero(dataItem.Dim_Strictness_Type));
            sql = sql.Replace("dataItem.Dim_Strictness_Level", toZero(dataItem.Dim_Strictness_Level));
            sql = sql.Replace("dataItem.Dim_Cavity_Name", ToSqlTextOrNull(dataItem.Dim_Cavity_Name));

            // --- Tab 4: Appearance ---
            sql = sql.Replace("dataItem.App_Cavity_Qty", toZero(dataItem.App_Cavity_Qty));
            sql = sql.Replace("dataItem.App_Sampling_Type", toZero(dataItem.App_Sampling_Type));
            sql = sql.Replace("dataItem.App_Sampling_Qty", toZero(dataItem.App_Sampling_Qty));
            sql = sql.Replace("dataItem.App_Strictness_Type", toZero(dataItem.App_Strictness_Type));
            sql = sql.Replace("dataItem.App_Strictness_Level", toZero(dataItem.App_Strictness_Level));
            sql = sql.Replace("dataItem.App_Cavity_Name", ToSqlTextOrNull(dataItem.App_Cavity_Name));

            return sql;
        }

        public string GetSamplingTypeList()
        {
            sql = @"
                SELECT 
                    sampling_type AS VALUE,
                    sampling_type_name AS TEXT 
                FROM info_sampling_type 
                ORDER BY sampling_type ASC;
            ";

            return sql;
        }

        public string GetStrictnessTypeList()
        {
            sql = @"
                SELECT 
                    Strictness_Name AS TEXT,
                    Strictness_Type AS VALUE
                FROM info_strictness_type
                ORDER BY Strictness_Type ASC;
            ";

            return sql;
        }

        public string GetStrictnessLevelList()
        {
            sql = @"
                SELECT 
                    Strictness_Level AS VALUE, 
                    Strictness_Level_Name AS TEXT 
                FROM info_strictness_level 
                ORDER BY Strictness_Level ASC;
            ";

            return sql;
        }

        public string GetNgModeList()
        {
            sql = @"
                SELECT
                    ID AS VALUE,
                    NG_Mode AS TEXT
                FROM info_ngmode
                WHERE IFNULL(IsActive, 1) = 1
                ORDER BY NG_Mode ASC;
            ";

            return sql;
        }

        public string SearchNgModeSettingList(SettingProperty dataItem)
        {
            string ngModeSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_NG_Mode);

            sql = @"
                SELECT
                    ID AS `ID`,
                    NG_Mode AS `NG Mode`,
                    CASE WHEN IFNULL(IsActive, 1) = 1 THEN 'Active' ELSE 'InActive' END AS `Status`,
                    Create_Date AS `Create Date`
                FROM info_ngmode
                WHERE 1=1 
                AND IsActive = 1";

            if (!string.IsNullOrWhiteSpace(ngModeSearch))
            {
                sql += $" AND NG_Mode LIKE '%{ngModeSearch}%' ";
            }

            sql += " ORDER BY IFNULL(IsActive, 1) DESC, NG_Mode ASC;";
            return sql;
        }

        public string CountNgModeSettingByName(SettingProperty dataItem)
        {
            sql = @"
                SELECT COUNT(*) AS CNT
                FROM info_ngmode
                WHERE NG_Mode = dataItem.NG_Mode;";

            sql = sql.Replace("dataItem.NG_Mode", ToSqlTextOrNull(dataItem.NG_Mode));
            return sql;
        }

        public string InsertNgModeSetting(SettingProperty dataItem)
        {
            sql = @"
                INSERT INTO info_ngmode
                (
                    NG_Mode,
                    IsActive,
                    Create_Date
                )
                VALUES
                (
                    dataItem.NG_Mode,
                    1,
                    NOW()
                );";

            sql = sql.Replace("dataItem.NG_Mode", ToSqlTextOrNull(dataItem.NG_Mode));
            return sql;
        }

        public string UpdateNgModeSetting(SettingProperty dataItem)
        {
            if (!string.IsNullOrWhiteSpace(dataItem.NG_Mode_ID))
            {
                sql = @"
                    UPDATE info_ngmode
                    SET NG_Mode = dataItem.NG_Mode,
                        IsActive = 1
                    WHERE ID = dataItem.NG_Mode_ID;";

                sql = sql.Replace("dataItem.NG_Mode_ID", ToSqlSmallIntOrNull(dataItem.NG_Mode_ID));
            }
            else
            {
                sql = @"
                    UPDATE info_ngmode
                    SET IsActive = 1
                    WHERE NG_Mode = dataItem.NG_Mode;";
            }

            sql = sql.Replace("dataItem.NG_Mode", ToSqlTextOrNull(dataItem.NG_Mode));
            return sql;
        }

        public string DeleteNgModeSetting(SettingProperty dataItem)
        {
            sql = @"
                UPDATE info_ngmode
                SET IsActive = 0
                WHERE ID = dataItem.NG_Mode_ID;";

            sql = sql.Replace("dataItem.NG_Mode_ID", ToSqlSmallIntOrNull(dataItem.NG_Mode_ID));
            return sql;
        }

        //-------------------------------------- Equipment
        public string SearchRegularEquipmentSetting(SettingProperty dataItem)
        {
            sql = @"
            SELECT 
                a.M_CODE,
                a.POINT_ORDER,
                a.EQUIPMENT_TYPE,
                b.Equipment_Name,
                a.POINT_NAME,
                a.POINT_CAL,
                a.CRITERIA_MIN,
                a.CRITERIA_MAX,
                a.UNIT,
                a.JUDGE_TYPE
            FROM info_regular_equipment a
            LEFT JOIN info_equipment_type b 
                ON a.EQUIPMENT_TYPE = b.Equipment_Type
            WHERE a.M_CODE = 'dataItem.M_CODE'
            ORDER BY a.POINT_ORDER ASC;
          ";

            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));

            return sql;
        }

        public string SearchDimensionEquipmentSetting(SettingProperty dataItem)
        {
            sql = @"
            SELECT 
                a.M_CODE,
                a.POINT_ORDER,
                a.EQUIPMENT_TYPE,
                b.Equipment_Name,
                a.POINT_NAME,
                a.POINT_CAL,
                a.CRITERIA_MIN,
                a.CRITERIA_MAX,
                a.UNIT,
                a.JUDGE_TYPE
            FROM info_dimension_equipment a
            LEFT JOIN info_equipment_type b 
                ON a.EQUIPMENT_TYPE = b.Equipment_Type
            WHERE a.M_CODE = 'dataItem.M_CODE'
            ORDER BY a.POINT_ORDER ASC;
          ";

            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));

            return sql;
        }

        public string SearchFunctionEquipmentSetting(SettingProperty dataItem)
        {
            sql = @"
            SELECT
                a.M_CODE,
                a.POINT_ORDER,
                a.EQUIPMENT_TYPE,
                b.Equipment_Name,
                a.POINT_NAME,
                a.POINT_CAL,
                a.CRITERIA_MIN,
                a.CRITERIA_MAX,
                a.UNIT
            FROM info_function_equipment a
            LEFT JOIN info_equipment_type b
                ON a.EQUIPMENT_TYPE = b.Equipment_Type
            WHERE a.M_CODE = 'dataItem.M_CODE'
            ORDER BY a.POINT_ORDER ASC;
          ";

            sql = sql.Replace("dataItem.M_CODE", CleanSqlText(dataItem.M_CODE));
            return sql;
        }

        public string SearchFunctionCheckSetting(SettingProperty dataItem)
        {
            return $@"SELECT ID, M_CODE, CHECK_ORDER, CHECK_DETAIL
                      FROM info_function_check_method
                      WHERE M_CODE = '{CleanSqlText(dataItem.M_CODE)}'
                        AND INUSE = 1
                      ORDER BY CHECK_ORDER";
        }

        // ตัวเลือกให้หน้า Setting : จุดนี้วัดเป็นตัวเลข หรือตัดสิน OK/NG
        public string GetJudgeTypeList()
        {
            return @"SELECT `JUDGE_TYPE`, `JUDGE_TYPE_NAME`
                     FROM `info_judge_type`
                     ORDER BY `JUDGE_TYPE` ASC;";
        }

        public string GetEquipmentTypeList()
        {
            sql = @"
            SELECT 
                Equipment_Type,
                Equipment_Name
            FROM info_equipment_type
            ORDER BY Equipment_Type ASC;
          ";

            return sql;
        }

        public List<string> SaveRegularEquipmentSetting(SettingProperty dataItem)
        {
            return BuildSaveEquipmentSettingSql("info_regular_equipment", dataItem.M_CODE, dataItem.RegularEquipment);
        }

        public List<string> SaveDimensionEquipmentSetting(SettingProperty dataItem)
        {
            return BuildSaveEquipmentSettingSql("info_dimension_equipment", dataItem.M_CODE, dataItem.DimensionEquipment);
        }

        public List<string> SaveFunctionEquipmentSetting(SettingProperty dataItem)
        {
            return BuildSaveEquipmentSettingSql("info_function_equipment", dataItem.M_CODE, dataItem.FunctionEquipment);
        }

        public List<string> SaveFunctionCheckSetting(SettingProperty dataItem)
        {
            var sqlList = new List<string>
            {
                $"DELETE FROM info_function_check_method WHERE M_CODE = '{CleanSqlText(dataItem.M_CODE)}';"
            };

            if (dataItem.FunctionChecks == null)
            {
                return sqlList;
            }

            foreach (DataRow row in dataItem.FunctionChecks.Rows)
            {
                if (row.RowState == DataRowState.Deleted) continue;

                string order = GetSqlValue(row, "CHECK_ORDER");
                string detail = GetSqlValue(row, "CHECK_DETAIL");
                if (string.IsNullOrWhiteSpace(order) && string.IsNullOrWhiteSpace(detail)) continue;

                sqlList.Add($@"INSERT INTO info_function_check_method
                              (M_CODE, CHECK_ORDER, CHECK_DETAIL, INUSE)
                              VALUES ('{CleanSqlText(dataItem.M_CODE)}',
                                      {ToSqlTextOrNull(order)},
                                      {ToSqlTextOrNull(detail)}, 1);");
            }

            return sqlList;
        }
        //--------------- Employee Setting ---------------------------
        public string SearchEmployeeSettingList(SettingProperty dataItem)
        {
            string employeeSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_Employee_ID);
            string levelSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_Employee_Level_ID);

            sql = @"
                SELECT
                    a.Employee_ID AS `Employee ID`,
                    a.Employee_FirstName AS `Employee FirstName`,
                    a.Employee_LastName AS `Employee LastName`,
                    a.Employee_Level_ID AS `Employee Level ID`,
                    b.Employee_Level_Name AS `Employee Level Name`
                FROM info_employee a
                LEFT JOIN info_employee_level b
                    ON a.Employee_Level_ID = b.Employee_Level_ID
                WHERE 1=1 ";

            if (!string.IsNullOrWhiteSpace(employeeSearch))
            {
                sql += $" AND a.Employee_ID LIKE '%{employeeSearch}%' ";
            }

            if (short.TryParse(levelSearch, out short employeeLevelId))
            {
                sql += $" AND a.Employee_Level_ID = {employeeLevelId} ";
            }

            sql += " ORDER BY a.Employee_ID ASC;";
            return sql;
        }

        public string SearchEmployeeSettingByEmployeeID(SettingProperty dataItem)
        {
            sql = @"
                SELECT
                    a.Employee_ID,
                    a.Employee_FirstName,
                    a.Employee_LastName,
                    a.Employee_Level_ID,
                    b.Employee_Level_Name
                FROM info_employee a
                LEFT JOIN info_employee_level b
                    ON a.Employee_Level_ID = b.Employee_Level_ID
                WHERE a.Employee_ID = 'dataItem.Employee_ID';";

            sql = sql.Replace("dataItem.Employee_ID", CleanSqlText(dataItem.Employee_ID));
            return sql;
        }

        public string SearchEmployeeNameFromPerson(SettingProperty dataItem)
        {
            sql = @"
                SELECT
                    empCode,
                    empName,
                    empSurname
                FROM person.member_fed
                WHERE empCode = 'dataItem.Employee_ID';";

            sql = sql.Replace("dataItem.Employee_ID", CleanSqlText(dataItem.Employee_ID));
            return sql;
        }

        public string CountEmployeeSettingByEmployeeID(SettingProperty dataItem)
        {
            sql = @"
                SELECT COUNT(*) AS CNT
                FROM info_employee
                WHERE Employee_ID = 'dataItem.Employee_ID';";

            sql = sql.Replace("dataItem.Employee_ID", CleanSqlText(dataItem.Employee_ID));
            return sql;
        }

        public string InsertEmployeeSetting(SettingProperty dataItem)
        {
            sql = @"
                INSERT INTO info_employee
                (
                    Employee_ID,
                    Employee_FirstName,
                    Employee_LastName,
                    Employee_Level_ID
                )
                VALUES
                (
                    'dataItem.Employee_ID',
                    dataItem.Employee_FirstName,
                    dataItem.Employee_LastName,
                    dataItem.Employee_Level_ID
                );";

            sql = sql.Replace("dataItem.Employee_ID", CleanSqlText(dataItem.Employee_ID));
            sql = sql.Replace("dataItem.Employee_FirstName", ToSqlTextOrNull(dataItem.Employee_FirstName));
            sql = sql.Replace("dataItem.Employee_LastName", ToSqlTextOrNull(dataItem.Employee_LastName));
            sql = sql.Replace("dataItem.Employee_Level_ID", ToSqlSmallIntOrNull(dataItem.Employee_Level_ID));
            return sql;
        }

        public string UpdateEmployeeSetting(SettingProperty dataItem)
        {
            sql = @"
                UPDATE info_employee
                SET Employee_FirstName = dataItem.Employee_FirstName,
                    Employee_LastName = dataItem.Employee_LastName,
                    Employee_Level_ID = dataItem.Employee_Level_ID
                WHERE Employee_ID = 'dataItem.Employee_ID';";

            sql = sql.Replace("dataItem.Employee_ID", CleanSqlText(dataItem.Employee_ID));
            sql = sql.Replace("dataItem.Employee_FirstName", ToSqlTextOrNull(dataItem.Employee_FirstName));
            sql = sql.Replace("dataItem.Employee_LastName", ToSqlTextOrNull(dataItem.Employee_LastName));
            sql = sql.Replace("dataItem.Employee_Level_ID", ToSqlSmallIntOrNull(dataItem.Employee_Level_ID));
            return sql;
        }

        public string DeleteEmployeeSetting(SettingProperty dataItem)
        {
            sql = @"
                DELETE FROM info_employee
                WHERE Employee_ID = 'dataItem.Employee_ID';";

            sql = sql.Replace("dataItem.Employee_ID", CleanSqlText(dataItem.Employee_ID));
            return sql;
        }

        public string GetEmployeeLevelList()
        {
            sql = @"
                SELECT
                    Employee_Level_ID AS VALUE,
                    Employee_Level_Name AS TEXT
                FROM info_employee_level
                ORDER BY Employee_Level_ID ASC;";

            return sql;
        }

        private string ToSqlSmallIntOrNull(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "NULL";
            }

            return short.TryParse(value.Trim(), out short number) ? number.ToString() : "NULL";
        }

        //--------------- Equipment Add ---------------------------
        public string SearchEquipmentTypeSettingList(SettingProperty dataItem)
        {
            string equipmentTypeSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_Equipment_Type);
            string equipmentNameSearch = dataItem == null ? "" : CleanSqlText(dataItem.Search_Equipment_Name);

            sql = @"
                SELECT
                    s.ID AS `Serial ID`,
                    t.Equipment_Type AS `Equipment Type`,
                    t.Equipment_Name AS `Equipment Name`,
                    s.EQUIPMENT_SERIAL AS `Equipment Serial`
                FROM info_equipment_type t
                LEFT JOIN info_equipment_serial s
                    ON t.Equipment_Type = s.EQUIPMENT_TYPE_ID
                WHERE 1=1 ";

            if (short.TryParse(equipmentTypeSearch, out short equipmentType))
            {
                sql += $" AND t.Equipment_Type = {equipmentType} ";
            }

            if (!string.IsNullOrWhiteSpace(equipmentNameSearch))
            {
                sql += $" AND (t.Equipment_Name LIKE '%{equipmentNameSearch}%' OR s.EQUIPMENT_SERIAL LIKE '%{equipmentNameSearch}%') ";
            }

            sql += " ORDER BY t.Equipment_Type ASC, s.ID ASC;";
            return sql;
        }

        public string SearchEquipmentTypeSettingByEquipmentType(SettingProperty dataItem)
        {
            sql = @"
                SELECT
                    t.Equipment_Type,
                    t.Equipment_Name,
                    s.ID AS Equipment_Serial_ID,
                    s.EQUIPMENT_SERIAL AS Equipment_Serial
                FROM info_equipment_type t
                LEFT JOIN info_equipment_serial s
                    ON t.Equipment_Type = s.EQUIPMENT_TYPE_ID
                WHERE t.Equipment_Type = dataItem.Equipment_Type;";

            sql = sql.Replace("dataItem.Equipment_Type", ToSqlSmallIntOrNull(dataItem.Equipment_Type));
            return sql;
        }

        public string CountEquipmentTypeSettingByEquipmentType(SettingProperty dataItem)
        {
            sql = @"
                SELECT COUNT(*) AS CNT
                FROM info_equipment_type
                WHERE Equipment_Type = dataItem.Equipment_Type;";

            sql = sql.Replace("dataItem.Equipment_Type", ToSqlSmallIntOrNull(dataItem.Equipment_Type));
            return sql;
        }

        public string InsertEquipmentTypeSetting(SettingProperty dataItem)
        {
            sql = @"
                INSERT INTO info_equipment_type
                (
                    Equipment_Type,
                    Equipment_Name
                )
                SELECT
                    dataItem.Equipment_Type,
                    dataItem.Equipment_Name
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM info_equipment_type x
                    WHERE x.Equipment_Name = dataItem.Equipment_Name
                );

                INSERT INTO info_equipment_serial
                (
                    EQUIPMENT_TYPE_ID,
                    EQUIPMENT_SERIAL
                )
                SELECT
                    (
                        SELECT x.Equipment_Type
                        FROM info_equipment_type x
                        WHERE x.Equipment_Name = dataItem.Equipment_Name
                        ORDER BY x.Equipment_Type DESC
                        LIMIT 1
                    ),
                    dataItem.Equipment_Serial
                WHERE dataItem.Equipment_Serial IS NOT NULL;";

            sql = sql.Replace("dataItem.Equipment_Type", ToSqlSmallIntOrNextEquipmentType(dataItem.Equipment_Type));
            sql = sql.Replace("dataItem.Equipment_Name", ToSqlTextOrNull(dataItem.Equipment_Name));
            sql = sql.Replace("dataItem.Equipment_Serial", ToSqlTextOrNull(dataItem.Equipment_Serial));
            return sql;
        }

        public string UpdateEquipmentTypeSetting(SettingProperty dataItem)
        {
            sql = @"
                UPDATE info_equipment_type
                SET Equipment_Name = dataItem.Equipment_Name
                WHERE Equipment_Type = dataItem.Equipment_Type;

                UPDATE info_equipment_serial
                SET EQUIPMENT_SERIAL = dataItem.Equipment_Serial
                WHERE ID = dataItem.Equipment_Serial_ID;

                INSERT INTO info_equipment_serial (EQUIPMENT_TYPE_ID, EQUIPMENT_SERIAL)
                SELECT dataItem.Equipment_Type, dataItem.Equipment_Serial
                WHERE dataItem.Equipment_Serial_ID IS NULL
                  AND dataItem.Equipment_Serial IS NOT NULL;";

            sql = sql.Replace("dataItem.Equipment_Type", ToSqlSmallIntOrNull(dataItem.Equipment_Type));
            sql = sql.Replace("dataItem.Equipment_Name", ToSqlTextOrNull(dataItem.Equipment_Name));
            sql = sql.Replace("dataItem.Equipment_Serial_ID", ToSqlSmallIntOrNull(dataItem.Equipment_Serial_ID));
            sql = sql.Replace("dataItem.Equipment_Serial", ToSqlTextOrNull(dataItem.Equipment_Serial));
            return sql;
        }

        public string DeleteEquipmentTypeSetting(SettingProperty dataItem)
        {
            sql = @"
                DELETE FROM info_equipment_serial
                WHERE ID = dataItem.Equipment_Serial_ID;

                DELETE FROM info_equipment_type
                WHERE Equipment_Type = dataItem.Equipment_Type
                  AND dataItem.Equipment_Serial_ID IS NULL;";

            sql = sql.Replace("dataItem.Equipment_Type", ToSqlSmallIntOrNull(dataItem.Equipment_Type));
            sql = sql.Replace("dataItem.Equipment_Serial_ID", ToSqlSmallIntOrNull(dataItem.Equipment_Serial_ID));
            return sql;
        }

        private string ToSqlSmallIntOrNextEquipmentType(string value)
        {
            if (short.TryParse(value?.Trim(), out short number))
            {
                return number.ToString();
            }

            return "(SELECT IFNULL(MAX(x.Equipment_Type) + 1, 0) FROM info_equipment_type x)";
        }
    }
}
