using System;
using System.Globalization;

namespace RawMat.Utilities
{
    /// <summary>
    /// กติกาการเขียนตัวเลขวัดลงหน้าจอและลงเอกสาร ให้เหมือนกันทุกที่
    ///
    /// ทุกคอลัมน์ที่เก็บค่าวัดเป็น decimal(12,6) พออ่านมาตรงๆ จะได้ 1.150000
    /// ศูนย์ท้ายไม่ได้เพิ่มค่าอะไร แต่ทำให้อ่านยากและไม่ตรงกับเอกสารต้นทาง
    ///
    /// สำคัญ : ตัดแค่ตอนแสดงผล ค่าใน DB ยังเป็น decimal(12,6) เหมือนเดิม
    /// และ 6 ตำแหน่งนี้เท่ากับความละเอียดสูงสุดของคอลัมน์ จึงไม่มีทางปัดค่าทิ้ง
    /// </summary>
    internal static class NumberDisplay
    {
        /// <summary>ใช้กับ DataGridViewColumn.DefaultCellStyle.Format ของคอลัมน์ที่ผูกกับ decimal</summary>
        public const string GridFormat = "0.######";

        /// <summary>
        /// ใช้กับค่าที่ถูกแปลงเป็นข้อความไปแล้ว เช่นตอนประกอบตารางหรือเขียนลง Excel
        /// (คอลัมน์ที่เป็น string ตั้ง Format ไม่มีผล ต้องตัดตั้งแต่ตอนใส่ค่า)
        /// อะไรที่ไม่ใช่ตัวเลขคืนกลับไปเหมือนเดิม ไม่กลืนข้อมูล
        /// </summary>
        public static string Trim(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            string text = value.ToString().Trim();

            if (text.Length == 0)
            {
                return string.Empty;
            }

            if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number))
            {
                return text;
            }

            return number.ToString(GridFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// ใช้ใน DataGridView.CellFormatting ของช่องที่ผู้ใช้พิมพ์ได้ เช่นเกณฑ์ Min / Max ในหน้าตั้งค่า
        /// ตารางตอน Add ยังเป็นคอลัมน์ string ทำให้ DefaultCellStyle.Format (GridFormat) ไม่มีผล ต้องตัดเองตอนแสดง
        /// รับเฉพาะตัวเลขธรรมดา (ไม่มีคอมมาหลักพัน) กันพิมพ์ 3,5 แล้วโชว์กลายเป็น 35
        /// คืน false = ไม่ใช่ตัวเลข ให้แสดงตามที่พิมพ์ไว้ (ไม่กลืนข้อมูล)
        /// </summary>
        public static bool TryTrimCell(object value, out string text)
        {
            text = null;
            if (value == null || value == DBNull.Value) return false;

            if (value is decimal || value is double || value is float)
            {
                text = Convert.ToDecimal(value).ToString(GridFormat, CultureInfo.InvariantCulture);
                return true;
            }

            const NumberStyles plainNumber = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
                                           | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
            if (!decimal.TryParse(value.ToString(), plainNumber, CultureInfo.InvariantCulture, out decimal number))
            {
                return false;
            }

            text = number.ToString(GridFormat, CultureInfo.InvariantCulture);
            return true;
        }
    }
}
