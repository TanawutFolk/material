using RawMat.Utilities;
using RawMat.Property;
using RawMat.Controllers;
using System;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Excel = Microsoft.Office.Interop.Excel;

namespace RawMat.ViewsMaterial.RegularCheck
{
    internal static class ExportExcell
    {
        private const string DefaultReportTitle = "FM-QA-B13-A Material Regular Inspection Record Sheet";
        private const bool ShowExcelDebugMessage = false;
        private const int AutoReportStartRow = 2;
        private const int AutoReportStartColumn = 2;
        private const int AutoReportLastColumn = 31;      // ขอบขวาเมื่อมี 5 คู่เท่าฟอร์มกระดาษ เกินกว่านั้นขยายออกขวา
        private const int AutoReportPageRows = 42;
        private const int AutoReportTableBodyRows = 15;
        private const int AutoReportBaseSamples = 5;      // จำนวนคู่ Cavity No | Actual ของฟอร์มกระดาษ FM-QA-B13-A
        private const int AutoReportSampleColumns = 4;    // 1 คู่ = Cavity No 2 กริด + Actual 2 กริด
        private const string StampShapeName = "RawMat_EStamp_Approve";
        private static readonly string[] LegacyStampProtectionPasswords = { "B13", "RawMatRegularStamp" };



        public static string CreateWaitApprovedExcel(QAdataProperty dataItem, DataTable regularData)
        {
            return CreateWaitApprovedExcel(dataItem, regularData, dataItem?.FORMAT_REPORT_NAME, null);
        }

        public static string CreateWaitApprovedExcel(QAdataProperty dataItem, DataTable regularData, string reportTitle)
        {
            return CreateWaitApprovedExcel(dataItem, regularData, reportTitle, null);
        }

        public static string CreateWaitApprovedExcel(QAdataProperty dataItem, DataTable regularData, string reportTitle, DataTable formatMap)
        {
            if (!string.IsNullOrWhiteSpace(reportTitle) && dataItem != null)
            {
                dataItem.FORMAT_REPORT_NAME = reportTitle.Trim();
            }

            string filePath = Path.Combine(GetWaitApprovedPath(dataItem), BuildExcelFileName(dataItem));
            Directory.CreateDirectory(Path.GetDirectoryName(filePath));

            if (IsExcelDebugMessageEnabled())
            {
                ShowExcelDataDebugMessage(dataItem, regularData, filePath);
            }

            Excel.Application excelApp = null;
            Excel.Workbook workbook = null;
            Excel.Worksheet sheet = null;

            try
            {
                excelApp = new Excel.Application
                {
                    DisplayAlerts = false,
                    Visible = false
                };

                string templatePath = GetRegularTemplatePath(dataItem);
                workbook = string.IsNullOrWhiteSpace(templatePath)
                    ? excelApp.Workbooks.Add()
                    : excelApp.Workbooks.Open(templatePath);
                sheet = (Excel.Worksheet)workbook.Worksheets[1];

                if (HasFormatMap(formatMap))
                {
                    ApplyFormatReportMapping(sheet, dataItem, regularData, formatMap);
                }
                else
                {
                    sheet.Name = "master";
                    BuildReportSheet(sheet, dataItem, regularData);
                }

                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }

                workbook.SaveAs(filePath, Excel.XlFileFormat.xlOpenXMLWorkbook);
                return filePath;
            }
            finally
            {
                workbook?.Close(false);
                excelApp?.Quit();
                ReleaseCom(sheet);
                ReleaseCom(workbook);
                ReleaseCom(excelApp);
            }
        }

        public static string GetWaitApprovedFilePath(QAdataProperty dataItem)
        {
            return Path.Combine(GetWaitApprovedPath(dataItem), BuildExcelFileName(dataItem));
        }

        public static string GetApprovedFilePath(QAdataProperty dataItem)
        {
            return Path.Combine(GetApprovedPath(dataItem), BuildExcelFileName(dataItem));
        }

        public static string GetPdfFilePath(QAdataProperty dataItem)
        {
            string pdfName = $"{BuildReportFileBaseName(dataItem)}.pdf";
            return Path.Combine(GetPdfSavePath(dataItem), pdfName);
        }

        public static void ApproveExcelReport(QAdataProperty dataItem, string stampImagePath)
        {
            string waitPath = GetWaitApprovedFilePath(dataItem);
            string approvedPath = GetApprovedFilePath(dataItem);
            string pdfPath = GetPdfFilePath(dataItem);

            if (!File.Exists(waitPath) && File.Exists(approvedPath))
            {
                waitPath = approvedPath;
            }

            if (!File.Exists(waitPath))
            {
                throw new FileNotFoundException("ไม่พบไฟล์ Regular Report Excel ใน Wait Approved", waitPath);
            }


            EnsureFileCanBeUpdated(waitPath);

            Directory.CreateDirectory(Path.GetDirectoryName(pdfPath));
            Directory.CreateDirectory(Path.GetDirectoryName(approvedPath));

            Excel.Application excelApp = null;
            Excel.Workbook workbook = null;
            Excel.Worksheet sheet = null;

            try
            {
                excelApp = new Excel.Application
                {
                    DisplayAlerts = false,
                    Visible = false
                };

                workbook = excelApp.Workbooks.Open(waitPath);
                sheet = (Excel.Worksheet)workbook.Worksheets[1];

                UnprotectStampSheet(sheet);
                AddStampImage(sheet, stampImagePath);

                workbook.Save();
                if (File.Exists(pdfPath))
                {
                    File.Delete(pdfPath);
                }

                workbook.ExportAsFixedFormat(Excel.XlFixedFormatType.xlTypePDF, pdfPath);
                workbook.Close(false);
                workbook = null;
            }
            finally
            {
                if (workbook != null)
                {
                    workbook.Close(false);
                }

                excelApp?.Quit();
                ReleaseCom(sheet);
                ReleaseCom(workbook);
                ReleaseCom(excelApp);
            }

            if (!string.Equals(waitPath, approvedPath, StringComparison.OrdinalIgnoreCase))
            {
                if (File.Exists(approvedPath))
                {
                    File.Delete(approvedPath);
                }

                File.Move(waitPath, approvedPath);
            }
        }

        private static void EnsureFileCanBeUpdated(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return;
            }

            try
            {
                using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                }
            }
            catch (IOException ex)
            {
                throw new IOException("ไฟล์ Regular Report Excel ถูกเปิดใช้งานอยู่ กรุณาปิดไฟล์ก่อนกด E-Stamp อีกครั้ง", ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new IOException("ไม่สามารถแก้ไขไฟล์ Regular Report Excel ได้ กรุณาตรวจสอบสิทธิ์หรือปิดไฟล์ที่เปิดอยู่", ex);
            }
        }
        internal static string GetWaitApprovedPath(QAdataProperty dataItem)
        {
            // return ConfigurationManager.AppSettings["RegularReportWaitAppTest"]  // Test path
            string configuredPath = ConfigurationManager.AppSettings["RegularReportWaitApp"]
                ?? @"C:\192.168.2.100\12_qa\01_Material\Z2_Receipt_Inspection\04_Regular check\2026\Wait Approved";
            return BuildYearFolderPath(configuredPath, GetReportYear(dataItem), "Wait Approved");
        }

        internal static string GetApprovedPath(QAdataProperty dataItem)
        {
            // return ConfigurationManager.AppSettings["RegularReportAppTest"];  // Test path
            string configuredPath = ConfigurationManager.AppSettings["RegularReportApp"]
                ?? @"C:\192.168.2.100\12_qa\01_Material\Z2_Receipt_Inspection\04_Regular check\2026\Approved";
            return BuildYearFolderPath(configuredPath, GetReportYear(dataItem), "Approved");
        }

        internal static string GetPdfSavePath(QAdataProperty dataItem)
        {
            // string scanRoot = ConfigurationManager.AppSettings["RegularReportScanTest"];  // Test path
            string scanRoot = ConfigurationManager.AppSettings["RegularReportScan"]
                ?? @"C:\192.168.2.100\15_Document_Scan\DOCUMENT QA";
            return BuildYearFolderPath(scanRoot, GetReportYear(dataItem), GetReportTitle(dataItem));
        }

        private static int GetReportYear(QAdataProperty dataItem)
        {
            if (dataItem != null && dataItem.dtReceiveDate != DateTime.MinValue)
            {
                return dataItem.dtReceiveDate.Year;
            }

            return DateTime.Now.Year;
        }

        private static string BuildYearFolderPath(string configuredPath, int year, string leafFolderName)
        {
            if (string.IsNullOrWhiteSpace(configuredPath))
            {
                return Path.Combine(year.ToString(), leafFolderName);
            }

            DirectoryInfo configuredDirectory = new DirectoryInfo(configuredPath);
            if (IsYearLeafPath(configuredDirectory, year, leafFolderName))
            {
                return configuredPath;
            }

            if (IsTestPathUnderYearLeaf(configuredDirectory))
            {
                DirectoryInfo configuredYearDirectory = configuredDirectory.Parent.Parent;
                if (string.Equals(configuredYearDirectory.Name, year.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    return configuredPath;
                }

                string basePath = configuredYearDirectory.Parent?.FullName ?? configuredPath;
                return Path.Combine(basePath, year.ToString(), leafFolderName, configuredDirectory.Name);
            }

            if (string.Equals(configuredDirectory.Name, leafFolderName, StringComparison.OrdinalIgnoreCase))
            {
                DirectoryInfo yearDirectory = configuredDirectory.Parent;
                if (yearDirectory != null && int.TryParse(yearDirectory.Name, out _))
                {
                    string basePath = yearDirectory.Parent?.FullName ?? configuredPath;
                    return Path.Combine(basePath, year.ToString(), leafFolderName);
                }

                return Path.Combine(yearDirectory?.FullName ?? configuredPath, year.ToString(), leafFolderName);
            }

            return Path.Combine(configuredPath, year.ToString(), leafFolderName);
        }

        private static bool IsYearLeafPath(DirectoryInfo directory, int year, string leafFolderName)
        {
            return directory != null
                && directory.Parent != null
                && string.Equals(directory.Name, leafFolderName, StringComparison.OrdinalIgnoreCase)
                && string.Equals(directory.Parent.Name, year.ToString(), StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTestPathUnderYearLeaf(DirectoryInfo directory)
        {
            return directory != null
                && directory.Parent != null
                && directory.Parent.Parent != null
                && string.Equals(directory.Name, "Test", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(directory.Parent.Parent.Name, out _);
        }

        private static string BuildExcelFileName(QAdataProperty dataItem)
        {
            return $"{BuildReportFileBaseName(dataItem)}.xlsx";
        }

        private static string BuildReportFileBaseName(QAdataProperty dataItem)
        {
            string reportName = dataItem?.Regular_No ?? dataItem?.Report_No ?? "Regular_Report";
            string mCode = dataItem?.M_CODE;
            if (!string.IsNullOrWhiteSpace(mCode))
            {
                reportName = $"{reportName}_{mCode.Trim()}";
            }

            return SanitizeFileName(reportName);
        }

        private static string SanitizeFileName(string value)
        {
            string result = string.IsNullOrWhiteSpace(value) ? "Regular_Report" : value.Trim();
            foreach (char invalidChar in Path.GetInvalidFileNameChars())
            {
                result = result.Replace(invalidChar, '_');
            }

            return result;
        }

        private static void BuildReportSheet(Excel.Worksheet sheet, QAdataProperty dataItem, DataTable regularData)
        {
            sheet.Cells.Font.Name = "Tahoma";
            sheet.Cells.Font.Size = 10;
            sheet.Cells.Font.Bold = false;

            DataTable data = regularData ?? new DataTable();
            string referenceText = GetReferenceText(dataItem);
            var regularImagePaths = GetReportImagePaths("RegularPath", dataItem?.M_CODE);
            var sampleNos = data.AsEnumerable()
                .Select(row => GetString(row, "SAMPLING_NO"))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct()
                .OrderBy(value => int.TryParse(value, out int n) ? n : int.MaxValue)
                .ToList();

            if (sampleNos.Count == 0)
            {
                sampleNos.Add("1");
            }

            // ทุกชิ้นอยู่หน้าเดียว : เกิน 5 ชิ้นให้ "ยืดออกข้าง" เพิ่มคู่ Cavity No | Actual ต่อท้ายไปทางขวา
            // แล้วให้ FitToPagesWide ย่อทั้งหน้าลง A4 แผ่นเดียว (QA เลือกแบบนี้ 2026-09-17)
            // แทนการตัดทุก 5 ชิ้นเป็นหน้า 2 ซึ่งวาดหัวฟอร์ม/รูป/ช่อง Approve ซ้ำ และ stamp ลงได้แค่หน้าแรก
            // ต่ำกว่าหรือเท่ากับ 5 ชิ้น หน้าตาเท่าฟอร์มกระดาษเดิมทุกประการ
            // SHIN005-01 แต่ละจุดวัดแค่ครึ่งหนึ่งของชิ้นทั้งหมด จึงนับเฉพาะชิ้นที่วัดจุดนั้นจริง (ดู GetRowSampleNos)
            bool isSplitPiece = IsSplitPieceReport(dataItem);
            int samplesPerRow = isSplitPiece
                ? data.AsEnumerable()
                    .GroupBy(row => GetString(row, "POINT_ORDER"))
                    .Select(group => GetRowSampleNos(group, sampleNos, true).Count)
                    .DefaultIfEmpty(0)
                    .Max()
                : sampleNos.Count;
            int sampleSlots = Math.Max(AutoReportBaseSamples, samplesPerRow);
            int lastColumn = AutoReportLastColumn + ((sampleSlots - AutoReportBaseSamples) * AutoReportSampleColumns);

            ApplyAutoReportColumnLayout(sheet, lastColumn);
            BuildReportPage(
                sheet,
                dataItem,
                data,
                sampleNos,
                isSplitPiece,
                sampleSlots,
                lastColumn,
                AutoReportStartRow,
                referenceText,
                GetImagePathForPage(regularImagePaths, 1));

            ApplyPageSetup(
                sheet,
                lastColumn,
                AutoReportStartRow,
                AutoReportStartColumn);
        }

        private static bool IsSplitPieceReport(QAdataProperty dataItem)
        {
            return string.Equals(
                dataItem?.M_CODE?.Trim(),
                userControlRegular.SplitPieceMCode,
                StringComparison.OrdinalIgnoreCase);
        }

        // เลขชิ้นที่จะวางลงคู่ Cavity No | Actual ของแถวนี้ เรียงจากซ้ายไปขวา
        // SHIN005-01 : จุด 1-9 วัดจากชิ้นผ่าแนวตั้ง จุด 10-13 วัดจากชิ้นผ่าแนวนอน (คนละเลขชิ้น)
        //              เอาเฉพาะชิ้นที่วัดจุดนั้นจริง 4 แถวท้ายจะได้ชิดซ้ายเหมือนแถวอื่น
        // M-Code อื่น : คืนชุดเดิมทั้งใบ คอลัมน์เดียวกัน = ชิ้นเดียวกันทุกแถว
        private static System.Collections.Generic.List<string> GetRowSampleNos(
            System.Collections.Generic.IEnumerable<DataRow> pointRows,
            System.Collections.Generic.List<string> sampleNos,
            bool isSplitPiece)
        {
            if (!isSplitPiece || pointRows == null)
            {
                return sampleNos;
            }

            return sampleNos
                .Where(sampleNo => pointRows.Any(row => GetString(row, "SAMPLING_NO") == sampleNo))
                .ToList();
        }

        private static void ApplyPageSetup(
            Excel.Worksheet sheet,
            int printColumns = 0,
            int printStartRow = 1,
            int printStartColumn = 1)
        {
            Excel.PageSetup pageSetup = sheet.PageSetup;
            Excel.Range lastCell = null;
            Excel.Range printRange = null;
            pageSetup.Orientation = Excel.XlPageOrientation.xlPortrait;
            pageSetup.PaperSize = Excel.XlPaperSize.xlPaperA4;
            pageSetup.Zoom = false;
            pageSetup.FitToPagesWide = 1;
            pageSetup.FitToPagesTall = false;
            pageSetup.LeftMargin = 18;
            pageSetup.RightMargin = 18;
            pageSetup.TopMargin = 18;
            pageSetup.BottomMargin = 18;
            pageSetup.CenterHorizontally = true;
            try
            {
                lastCell = sheet.Cells.SpecialCells(Excel.XlCellType.xlCellTypeLastCell);
                int lastRow = Math.Max(1, Convert.ToInt32(lastCell.Row));
                int lastColumn = printColumns > 0
                    ? printColumns
                    : Math.Max(1, Convert.ToInt32(lastCell.Column));
                printRange = sheet.Range[
                    sheet.Cells[printStartRow, printStartColumn],
                    sheet.Cells[lastRow, lastColumn]];
                pageSetup.PrintArea = printRange.Address;
            }
            finally
            {
                ReleaseCom(printRange);
                ReleaseCom(lastCell);
            }

            ReleaseCom(pageSetup);
        }

        private static void ApplyAutoReportColumnLayout(Excel.Worksheet sheet, int lastColumn)
        {
            for (int col = AutoReportStartColumn; col <= lastColumn; col++)
            {
                Excel.Range column = null;
                try
                {
                    column = (Excel.Range)sheet.Columns[col];
                    column.ColumnWidth = 3.2;
                }
                finally
                {
                    ReleaseCom(column);
                }
            }

            SetColumnWidth(sheet, 2, 4.7);
            SetColumnWidth(sheet, 3, 4.7);
            SetColumnWidth(sheet, 4, 4.7);
            SetColumnWidth(sheet, 5, 4.2);
            SetColumnWidth(sheet, 6, 4.2);
            SetColumnWidth(sheet, 7, 4.2);
            SetColumnWidth(sheet, 8, 4.2);
            SetColumnWidth(sheet, 9, 4.8);
            SetColumnWidth(sheet, 10, 4.8);
            SetColumnWidth(sheet, lastColumn - 1, 4.2);
            // คอลัมน์สุดท้าย = Judgment หัวตารางเป็น Tahoma 8 Bold + WrapText
            // 8.0 พอดีเกินไป บนเครื่องที่ font ปกติของ workbook เป็น Aptos Narrow (Office 365) ตัว t จะตกไปบรรทัด 2
            // 9.5 เผื่อไว้ราว 20% ทั้งหน้ากว้างขึ้นแค่ ~1.3% (FitToPagesWide=1 จัด scale ให้เอง)
            SetColumnWidth(sheet, lastColumn, 9.5);
        }

        private static void SetColumnWidth(Excel.Worksheet sheet, int columnIndex, double width)
        {
            Excel.Range column = null;
            try
            {
                column = (Excel.Range)sheet.Columns[columnIndex];
                column.ColumnWidth = width;
            }
            finally
            {
                ReleaseCom(column);
            }
        }

        private static void ApplyAutoReportRowLayout(Excel.Worksheet sheet, int topRow)
        {
            for (int row = topRow; row < topRow + AutoReportPageRows; row++)
            {
                SetRowHeight(sheet, row, 20.4);
            }

            for (int row = topRow; row <= topRow + 3; row++)
            {
                SetRowHeight(sheet, row, 22.8);
            }

            for (int row = topRow + 4; row <= topRow + 8; row++)
            {
                SetRowHeight(sheet, row, 21.6);
            }

            SetRowHeight(sheet, topRow + 7, 25.92);
            SetRowHeight(sheet, topRow + 8, 25.92);
            SetRowHeight(sheet, topRow + 9, 20.4);

            for (int row = topRow + 10; row <= topRow + 25; row++)
            {
                SetRowHeight(sheet, row, 26.4);
            }

            SetRowHeight(sheet, topRow + 26, 36);
        }

        private static void SetRowHeight(Excel.Worksheet sheet, int rowIndex, double height)
        {
            Excel.Range row = null;
            try
            {
                row = (Excel.Range)sheet.Rows[rowIndex];
                row.RowHeight = height;
            }
            finally
            {
                ReleaseCom(row);
            }
        }

        private static void BuildReportPage(Excel.Worksheet sheet, QAdataProperty dataItem, DataTable data, System.Collections.Generic.List<string> sampleNos, bool isSplitPiece, int sampleSlots, int lastColumn, int topRow, string referenceText, string imagePath)
        {
            int imageTop = topRow + 9;
            int tableTop = topRow + 26;

            // บล็อกขวาของหัวฟอร์ม (Report No. / Approve / INV. No. / Lot No. / Reference / Inspector)
            // เลื่อนออกขวาเท่ากับคอลัมน์ที่เพิ่มให้ตาราง ส่วนช่องที่ยาวถึงขอบขวาให้ยืดถึง lastColumn
            int shift = lastColumn - AutoReportLastColumn;

            ApplyAutoReportRowLayout(sheet, topRow);

            StylePageFont(sheet, topRow, topRow + AutoReportPageRows - 1, lastColumn);

            string reportHeader = $"{GetReportTitle(dataItem)}\n{BuildMaterialHeaderText(dataItem)}";
            MergeLeft(sheet, topRow, 2, topRow + 3, 22 + shift, reportHeader);
            StyleFont(sheet, topRow, 2, topRow + 3, 22 + shift, 13, true);


            SetLabel(sheet, topRow, 23 + shift, topRow, 27 + shift, "Report No.");
            SetLabel(sheet, topRow, 28 + shift, topRow, lastColumn, "Approve");
            Merge(sheet, topRow + 1, 23 + shift, topRow + 3, 27 + shift, dataItem?.Report_No);
            Merge(sheet, topRow + 1, 28 + shift, topRow + 3, lastColumn, string.Empty);

            SetLabel(sheet, topRow + 4, 2, topRow + 4, 6, "Vender");
            MergeLeft(sheet, topRow + 4, 7, topRow + 4, lastColumn, dataItem?.Vendor_Name);
            SetLabel(sheet, topRow + 5, 2, topRow + 5, 6, "Receipt Date");
            Merge(sheet, topRow + 5, 7, topRow + 5, 17 + shift, FormatDate(dataItem?.dtReceiveDate));
            SetLabel(sheet, topRow + 5, 18 + shift, topRow + 5, 22 + shift, "INV. No.");
            Merge(sheet, topRow + 5, 23 + shift, topRow + 5, lastColumn, dataItem?.Invoice_No);
            SetLabel(sheet, topRow + 6, 2, topRow + 6, 6, "Lot Size");
            Merge(sheet, topRow + 6, 7, topRow + 6, 17 + shift, dataItem?.Qty);
            SetLabel(sheet, topRow + 6, 18 + shift, topRow + 6, 22 + shift, "Lot No.");
            Merge(sheet, topRow + 6, 23 + shift, topRow + 6, lastColumn, dataItem?.Lot_No);
            SetLabel(sheet, topRow + 7, 2, topRow + 7, 6, "Inspection Size");
            Merge(sheet, topRow + 7, 7, topRow + 7, 17 + shift, dataItem?.SAMPLING_QTY);
            SetLabel(sheet, topRow + 7, 18 + shift, topRow + 7, 22 + shift, "Reference");
            Merge(sheet, topRow + 7, 23 + shift, topRow + 7, lastColumn, referenceText);
            SetLabel(sheet, topRow + 8, 2, topRow + 8, 6, "Inspection Date");
            Merge(sheet, topRow + 8, 7, topRow + 8, 17 + shift, DateTime.Now.ToString("dd-MMM-yyyy"));
            SetLabel(sheet, topRow + 8, 18 + shift, topRow + 8, 22 + shift, "Inspector");
            Merge(sheet, topRow + 8, 23 + shift, topRow + 8, lastColumn, dataItem?.EMP_ID);

            MergeLeft(sheet, imageTop, 2, imageTop, lastColumn, "Check Point");
            StyleCheckPointHeader(sheet, imageTop, 2, lastColumn);
            Merge(sheet, imageTop + 1, 2, tableTop - 1, lastColumn, string.Empty);
            AddReportImage(sheet, imagePath, imageTop + 1, 2, tableTop - 1, lastColumn);

            BuildAutoReportTable(sheet, data, sampleNos, isSplitPiece, sampleSlots, tableTop, lastColumn);

            Excel.Range pageBorder = sheet.Range[
                sheet.Cells[topRow, AutoReportStartColumn],
                sheet.Cells[topRow + AutoReportPageRows - 1, lastColumn]];
            pageBorder.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;
            pageBorder.Borders.Weight = Excel.XlBorderWeight.xlThin;
            pageBorder.BorderAround(Excel.XlLineStyle.xlContinuous, Excel.XlBorderWeight.xlMedium);
            ReleaseCom(pageBorder);
        }

        private static System.Collections.Generic.List<string> GetReportImagePaths(string appSettingKey, string fileName)
        {
            var imagePaths = new System.Collections.Generic.List<string>();
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return imagePaths;
            }

            string folderPath = ConfigurationManager.AppSettings[appSettingKey];
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
            {
                return imagePaths;
            }

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
            var files = Directory.GetFiles(folderPath, fileName + "*.*")
                .Where(path => allowedExtensions.Contains(Path.GetExtension(path).ToLower()))
                .OrderBy(path => GetImageSortKey(path, fileName))
                .ToList();

            if (files.Count > 0)
            {
                return files;
            }

            foreach (string extension in allowedExtensions)
            {
                string fullPath = Path.Combine(folderPath, fileName + extension);
                if (File.Exists(fullPath))
                {
                    imagePaths.Add(fullPath);
                    break;
                }
            }

            return imagePaths;
        }

        private static string GetImageSortKey(string path, string fileName)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (name.StartsWith(fileName))
            {
                string suffix = name.Substring(fileName.Length);
                if (int.TryParse(suffix, out int number))
                {
                    return number.ToString("D10");
                }

                return suffix;
            }

            return name;
        }

        private static string GetImagePathForPage(System.Collections.Generic.List<string> imagePaths, int page)
        {
            if (imagePaths == null || imagePaths.Count == 0)
            {
                return string.Empty;
            }

            int index = Math.Min(page - 1, imagePaths.Count - 1);
            return imagePaths[index];
        }

        private static void AddReportImage(Excel.Worksheet sheet, string imagePath, int row1, int col1, int row2, int col2)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
            {
                return;
            }

            Excel.Range imageRange = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
            float left = Convert.ToSingle(imageRange.Left) + 6;
            float top = Convert.ToSingle(imageRange.Top) + 4;
            float width = Convert.ToSingle(imageRange.Width) - 12;
            float height = Convert.ToSingle(imageRange.Height) - 8;

            // วางขนาดจริงก่อนแล้วย่อให้พอดีกรอบโดยคงสัดส่วน : กรอบ Check Point กว้างขึ้นตามจำนวนชิ้น
            // ถ้ายืดรูปให้เต็มกรอบเหมือนเดิม รูปจะถูกดึงออกข้างจนผิดสัดส่วน
            Excel.Shape picture = sheet.Shapes.AddPicture(
                imagePath,
                Microsoft.Office.Core.MsoTriState.msoFalse,
                Microsoft.Office.Core.MsoTriState.msoTrue,
                left,
                top,
                -1,
                -1);
            picture.LockAspectRatio = Microsoft.Office.Core.MsoTriState.msoTrue;
            float scale = Math.Min(width / picture.Width, height / picture.Height);
            picture.Width = picture.Width * scale;
            picture.Left = left + ((width - picture.Width) / 2);
            picture.Top = top + ((height - picture.Height) / 2);

            ReleaseCom(picture);
            ReleaseCom(imageRange);
        }

        private static string GetReferenceText(QAdataProperty dataItem)
        {
            if (dataItem == null || string.IsNullOrWhiteSpace(dataItem.M_CODE))
            {
                return string.Empty;
            }

            return new QAdataControllers().SearchReferenceByMCode(dataItem);
        }

        private static string BuildMaterialHeaderText(QAdataProperty dataItem)
        {
            if (dataItem == null)
            {
                return string.Empty;
            }

            string mCode = dataItem.M_CODE?.Trim() ?? string.Empty;
            string materialName = dataItem.Material_Name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(mCode))
            {
                return materialName;
            }

            if (string.IsNullOrWhiteSpace(materialName))
            {
                return mCode;
            }

            return $"{mCode} : {materialName}";
        }

        private static string GetReportTitle(QAdataProperty dataItem)
        {
            return DefaultReportTitle;
        }

        private static bool IsExcelDebugMessageEnabled()
        {
            string configuredValue = ConfigurationManager.AppSettings["RegularReportExcelDebug"];
            return bool.TryParse(configuredValue, out bool isEnabled)
                ? isEnabled
                : ShowExcelDebugMessage;
        }

        private static bool HasFormatMap(DataTable formatMap)
        {
            return formatMap != null
                && formatMap.Rows.Count > 0
                && FindColumn(formatMap, "CELL") != null
                && FindColumn(formatMap, "CELL_NAME") != null;
        }

        private static string GetRegularTemplatePath(QAdataProperty dataItem)
        {
            string configuredTemplate = ConfigurationManager.AppSettings["RegularReportTemplateFile"];
            if (!string.IsNullOrWhiteSpace(configuredTemplate) && File.Exists(configuredTemplate))
            {
                return configuredTemplate;
            }

            string templateRoot = ConfigurationManager.AppSettings["ReportFormatFile"];
            if (string.IsNullOrWhiteSpace(templateRoot))
            {
                return string.Empty;
            }

            string configuredTitle = GetReportTitle(dataItem);
            string byTitle = FindExcelFile(Path.Combine(templateRoot, configuredTitle));
            if (!string.IsNullOrWhiteSpace(byTitle))
            {
                return byTitle;
            }

            string byMCode = FindExcelFile(Path.Combine(templateRoot, dataItem?.M_CODE ?? string.Empty));
            return byMCode ?? string.Empty;
        }

        private static string FindExcelFile(string basePath)
        {
            if (string.IsNullOrWhiteSpace(basePath))
            {
                return null;
            }

            if (File.Exists(basePath))
            {
                return basePath;
            }

            if (File.Exists(basePath + ".xlsx")) return basePath + ".xlsx";
            if (File.Exists(basePath + ".xls")) return basePath + ".xls";
            return null;
        }

        private static void ApplyFormatReportMapping(Excel.Worksheet sheet, QAdataProperty dataItem, DataTable regularData, DataTable formatMap)
        {
            DataTable data = regularData ?? new DataTable();
            foreach (DataRow row in formatMap.Rows)
            {
                string cell = GetMapValue(row, "CELL");
                string cellName = GetMapValue(row, "CELL_NAME");
                if (string.IsNullOrWhiteSpace(cell) || string.IsNullOrWhiteSpace(cellName))
                {
                    continue;
                }

                string normalizedCellName = NormalizeCellName(cellName);
                if (normalizedCellName == "REGULARTABLESTART")
                {
                    if (TryGetCellPosition(sheet, cell, out int tableRow, out int tableColumn))
                    {
                        BuildTable(sheet, data, GetSampleNos(data), tableRow, tableColumn);
                    }
                    continue;
                }

                if (normalizedCellName == "CHECKPOINTIMAGE")
                {
                    if (TryGetCellPosition(sheet, cell, out int imageRow, out int imageColumn))
                    {
                        string imagePath = GetImagePathForPage(GetReportImagePaths("RegularPath", dataItem?.M_CODE), 1);
                        AddReportImage(sheet, imagePath, imageRow, imageColumn, imageRow + 18, imageColumn + 15);
                    }
                    continue;
                }

                Excel.Range range = null;
                try
                {
                    range = sheet.Range[cell];
                    range.Value2 = GetValueForCellName(cellName, dataItem);
                }
                finally
                {
                    ReleaseCom(range);
                }
            }

            ApplyPageSetup(sheet);
        }

        private static string GetValueForCellName(string cellName, QAdataProperty dataItem)
        {
            if (string.IsNullOrWhiteSpace(cellName))
            {
                return string.Empty;
            }

            if (cellName.StartsWith("Text:", StringComparison.OrdinalIgnoreCase))
            {
                return cellName.Substring("Text:".Length);
            }

            switch (NormalizeCellName(cellName))
            {
                case "REPORTTITLE":
                case "FORMATREPORTNAME":
                    return GetReportTitle(dataItem);
                case "MATERIALHEADER":
                case "MCODEMATERIALNAME":
                    return BuildMaterialHeaderText(dataItem);
                case "REPORTNO":
                    return dataItem?.Report_No ?? string.Empty;
                case "REGULARNO":
                    return dataItem?.Regular_No ?? string.Empty;
                case "MCODE":
                    return dataItem?.M_CODE ?? string.Empty;
                case "MATERIALNAME":
                    return dataItem?.Material_Name ?? string.Empty;
                case "VENDOR":
                case "VENDER":
                case "VENDORNAME":
                    return dataItem?.Vendor_Name ?? string.Empty;
                case "RECEIVEDATE":
                    return FormatDate(dataItem?.dtReceiveDate);
                case "INVNO":
                case "INVOICENO":
                    return dataItem?.Invoice_No ?? string.Empty;
                case "LOTSIZE":
                case "QTY":
                    return dataItem?.Qty ?? string.Empty;
                case "LOTNO":
                    return dataItem?.Lot_No ?? string.Empty;
                case "INSPECTIONSIZE":
                case "SAMPLINGQTY":
                    return dataItem?.SAMPLING_QTY ?? string.Empty;
                case "REFERENCE":
                    return GetReferenceText(dataItem);
                case "INSPECTIONDATE":
                case "TODAY":
                    return DateTime.Now.ToString("dd-MMM-yyyy");
                case "INSPECTOR":
                case "EMPID":
                case "ISSUEEMPID":
                    return dataItem?.EMP_ID ?? string.Empty;
                case "ISSUEEMPNAME":
                    return dataItem?.EMP_NAME ?? string.Empty;
                case "CHECKPOINT":
                    return "Check Point";
                default:
                    return string.Empty;
            }
        }

        private static System.Collections.Generic.List<string> GetSampleNos(DataTable data)
        {
            var sampleNos = data.AsEnumerable()
                .Select(row => GetString(row, "SAMPLING_NO"))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct()
                .OrderBy(value => int.TryParse(value, out int n) ? n : int.MaxValue)
                .Take(5)
                .ToList();

            if (sampleNos.Count == 0)
            {
                sampleNos.Add("1");
            }

            return sampleNos;
        }

        private static bool TryGetCellPosition(Excel.Worksheet sheet, string cell, out int row, out int column)
        {
            row = 0;
            column = 0;
            Excel.Range range = null;
            try
            {
                range = sheet.Range[cell];
                row = range.Row;
                column = range.Column;
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(range);
            }
        }

        private static string GetMapValue(DataRow row, string columnName)
        {
            DataColumn column = FindColumn(row.Table, columnName);
            return column != null && row[column] != DBNull.Value
                ? row[column]?.ToString()
                : string.Empty;
        }

        private static DataColumn FindColumn(DataTable table, string columnName)
        {
            if (table == null || string.IsNullOrWhiteSpace(columnName))
            {
                return null;
            }

            foreach (DataColumn column in table.Columns)
            {
                if (string.Equals(column.ColumnName, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return column;
                }
            }

            return null;
        }

        private static string NormalizeCellName(string cellName)
        {
            return new string((cellName ?? string.Empty)
                .Where(char.IsLetterOrDigit)
                .Select(char.ToUpperInvariant)
                .ToArray());
        }

        private static void ShowExcelDataDebugMessage(QAdataProperty dataItem, DataTable regularData, string filePath)
        {
            string referenceText = GetReferenceText(dataItem);
            var regularImagePaths = GetReportImagePaths("RegularPath", dataItem?.M_CODE);

            var message = new StringBuilder();
            message.AppendLine("Regular Report Excel Debug");
            message.AppendLine();
            message.AppendLine("Output file:");
            message.AppendLine(filePath);
            message.AppendLine();
            message.AppendLine("Header data:");
            message.AppendLine($"Report No. <- propQA.Report_No = {dataItem?.Report_No}");
            message.AppendLine($"Vender <- propQA.Vendor_Name = {dataItem?.Vendor_Name}");
            message.AppendLine($"Receive Date <- propQA.dtReceiveDate = {FormatDate(dataItem?.dtReceiveDate)}");
            message.AppendLine($"INV. No. <- propQA.Invoice_No = {dataItem?.Invoice_No}");
            message.AppendLine($"Lot Size <- propQA.Qty = {dataItem?.Qty}");
            message.AppendLine($"Lot No. <- propQA.Lot_No = {dataItem?.Lot_No}");
            message.AppendLine($"Inspection Size <- propQA.SAMPLING_QTY = {dataItem?.SAMPLING_QTY}");
            message.AppendLine($"Reference <- info_reference.reference where mcode = {dataItem?.M_CODE} = {referenceText}");
            message.AppendLine($"Inspection Date <- DateTime.Now = {DateTime.Now:dd-MMM-yyyy}");
            message.AppendLine($"Inspector <- propQA.EMP_ID = {dataItem?.EMP_ID}");
            message.AppendLine();
            message.AppendLine("Check Point image:");
            message.AppendLine($"Source <- App.config RegularPath + M_CODE = {dataItem?.M_CODE}");
            message.AppendLine($"Found image count = {regularImagePaths.Count}");
            message.AppendLine($"First image -> Check Point area = {(regularImagePaths.Count > 0 ? regularImagePaths[0] : "not found")}");
            message.AppendLine();
            message.AppendLine("Bottom table:");
            message.AppendLine($"Source <- originalDataTable / regularData rows = {regularData?.Rows.Count ?? 0}");
            message.AppendLine("Point <- POINT_NAME");
            message.AppendLine("Min <- CRITERIA_MIN");
            message.AppendLine("Max <- CRITERIA_MAX");
            message.AppendLine("Equipment <- EQUIPMENT_NAME");
            message.AppendLine("Cavity No <- CAVITY_NAME");
            message.AppendLine("Actual <- VALUE");
            message.AppendLine("Judg <- POINT_JUDGE summary");

            MessageBox.Show(message.ToString(), "Excel Debug", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static void BuildAutoReportTable(Excel.Worksheet sheet, DataTable data, System.Collections.Generic.List<string> sampleNos, bool isSplitPiece, int sampleSlots, int tableTop, int lastColumn)
        {
            SetMergedHeader(sheet, tableTop, 2, 4, "Point", Color.LightBlue, Color.Black);
            SetMergedHeader(sheet, tableTop, 5, 6, "Min", Color.LightBlue, Color.Black);
            SetMergedHeader(sheet, tableTop, 7, 8, "Max", Color.LightBlue, Color.Black);
            SetMergedHeader(sheet, tableTop, 9, 10, "Equipment", Color.LightYellow, Color.Black);

            for (int i = 0; i < sampleSlots; i++)
            {
                int col = 11 + (i * AutoReportSampleColumns);
                SetMergedHeader(sheet, tableTop, col, col + 1, "Cavity\nNo", Color.White, Color.Green);
                SetMergedHeader(sheet, tableTop, col + 2, col + 3, "Actual", Color.White, Color.Black);
            }

            SetMergedHeader(sheet, tableTop, lastColumn, lastColumn, "Judgment", Color.White, Color.Blue);

            var points = data.AsEnumerable()
                .GroupBy(row => GetString(row, "POINT_ORDER"))
                .OrderBy(group => int.TryParse(group.Key, out int n) ? n : int.MaxValue)
                .Take(AutoReportTableBodyRows)
                .ToList();

            for (int rowOffset = 0; rowOffset < AutoReportTableBodyRows; rowOffset++)
            {
                int rowIndex = tableTop + 1 + rowOffset;
                var pointGroup = rowOffset < points.Count ? points[rowOffset] : null;
                DataRow point = pointGroup?.First();
                var rowSampleNos = GetRowSampleNos(pointGroup, sampleNos, isSplitPiece);

                Merge(sheet, rowIndex, 2, rowIndex, 4, GetString(point, "POINT_NAME"));
                Merge(sheet, rowIndex, 5, rowIndex, 6, NumberDisplay.Trim(GetString(point, "CRITERIA_MIN")));
                Merge(sheet, rowIndex, 7, rowIndex, 8, NumberDisplay.Trim(GetString(point, "CRITERIA_MAX")));
                Merge(sheet, rowIndex, 9, rowIndex, 10, GetEquipmentText(pointGroup));

                string totalJudge = string.Empty;
                for (int i = 0; i < sampleSlots; i++)
                {
                    int col = 11 + (i * AutoReportSampleColumns);
                    DataRow sampleRow = null;
                    if (pointGroup != null && i < rowSampleNos.Count)
                    {
                        sampleRow = pointGroup.FirstOrDefault(row => GetString(row, "SAMPLING_NO") == rowSampleNos[i]);
                    }

                    Merge(sheet, rowIndex, col, rowIndex, col + 1, GetString(sampleRow, "CAVITY_NAME"));
                    Merge(sheet, rowIndex, col + 2, rowIndex, col + 3, NumberDisplay.Trim(GetString(sampleRow, "VALUE")));

                    string judge = GetString(sampleRow, "POINT_JUDGE");
                    if (judge == "0")
                    {
                        totalJudge = "NG";
                    }
                    else if (judge == "1" && string.IsNullOrWhiteSpace(totalJudge))
                    {
                        totalJudge = "OK";
                    }
                }

                Merge(sheet, rowIndex, lastColumn, rowIndex, lastColumn, totalJudge);
            }

            Excel.Range tableRange = sheet.Range[
                sheet.Cells[tableTop, AutoReportStartColumn],
                sheet.Cells[tableTop + AutoReportTableBodyRows, lastColumn]];
            tableRange.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;
            tableRange.Borders.Weight = Excel.XlBorderWeight.xlThin;
            tableRange.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
            tableRange.VerticalAlignment = Excel.XlVAlign.xlVAlignCenter;
            tableRange.WrapText = true;
            tableRange.Font.Name = "Tahoma";
            tableRange.Font.Size = 9;
            ReleaseCom(tableRange);

            // Apply this after the table-wide font because that formatting would otherwise reset it to 9 pt.
            StyleFont(sheet, tableTop, lastColumn, tableTop, lastColumn, 8, true);

            Excel.Range firstColumns = sheet.Range[sheet.Cells[tableTop, 2], sheet.Cells[tableTop + AutoReportTableBodyRows, 8]];
            firstColumns.Interior.Color = ColorTranslator.ToOle(Color.LightBlue);
            ReleaseCom(firstColumns);

            Excel.Range equipmentColumn = sheet.Range[sheet.Cells[tableTop, 9], sheet.Cells[tableTop + AutoReportTableBodyRows, 10]];
            equipmentColumn.Interior.Color = ColorTranslator.ToOle(Color.LightYellow);
            ReleaseCom(equipmentColumn);

            ApplyAutoTableDataColors(sheet, tableTop, sampleSlots, lastColumn);
        }

        private static void BuildTable(Excel.Worksheet sheet, DataTable data, System.Collections.Generic.List<string> sampleNos, int tableTop, int startCol = 1)
        {
            SetHeader(sheet, tableTop, startCol, "Point");
            SetHeader(sheet, tableTop, startCol + 1, "Min");
            SetHeader(sheet, tableTop, startCol + 2, "Max");
            SetHeader(sheet, tableTop, startCol + 3, "Equipment");

            for (int i = 0; i < 5; i++)
            {
                int col = startCol + 4 + (i * 2);
                SetHeader(sheet, tableTop, col, "Cavity\nNo");
                SetHeader(sheet, tableTop, col + 1, "Actual");
            }

            SetHeader(sheet, tableTop, startCol + 14, "Judgment");

            var points = data.AsEnumerable()
                .GroupBy(row => GetString(row, "POINT_ORDER"))
                .OrderBy(group => int.TryParse(group.Key, out int n) ? n : int.MaxValue)
                .Take(12)
                .ToList();

            int rowIndex = tableTop + 1;
            foreach (var pointGroup in points)
            {
                DataRow point = pointGroup.First();
                sheet.Cells[rowIndex, startCol] = GetString(point, "POINT_NAME");
                sheet.Cells[rowIndex, startCol + 1] = NumberDisplay.Trim(GetString(point, "CRITERIA_MIN"));
                sheet.Cells[rowIndex, startCol + 2] = NumberDisplay.Trim(GetString(point, "CRITERIA_MAX"));
                sheet.Cells[rowIndex, startCol + 3] = GetEquipmentText(pointGroup);

                string totalJudge = "1";
                for (int i = 0; i < sampleNos.Count; i++)
                {
                    DataRow sampleRow = pointGroup.FirstOrDefault(row => GetString(row, "SAMPLING_NO") == sampleNos[i]);
                    if (sampleRow == null)
                    {
                        continue;
                    }

                    int col = startCol + 4 + (i * 2);
                    sheet.Cells[rowIndex, col] = GetString(sampleRow, "CAVITY_NAME");
                    sheet.Cells[rowIndex, col + 1] = NumberDisplay.Trim(GetString(sampleRow, "VALUE"));
                    string judge = GetString(sampleRow, "POINT_JUDGE");
                    if (judge == "0")
                    {
                        totalJudge = "0";
                    }
                }

                sheet.Cells[rowIndex, startCol + 14] = totalJudge == "0" ? "NG" : "OK";
                rowIndex++;
            }

            Excel.Range tableRange = sheet.Range[sheet.Cells[tableTop, startCol], sheet.Cells[tableTop + 13, startCol + 14]];
            tableRange.Borders.LineStyle = Excel.XlLineStyle.xlContinuous;
            tableRange.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
            tableRange.VerticalAlignment = Excel.XlVAlign.xlVAlignCenter;
            tableRange.WrapText = true;
            ReleaseCom(tableRange);

            StyleFont(sheet, tableTop, startCol + 14, tableTop, startCol + 14, 8, true);

            Excel.Range firstColumns = sheet.Range[sheet.Cells[tableTop, startCol], sheet.Cells[tableTop + 13, startCol + 2]];
            firstColumns.Interior.Color = ColorTranslator.ToOle(Color.LightBlue);
            ReleaseCom(firstColumns);

            Excel.Range equipmentColumn = sheet.Range[sheet.Cells[tableTop, startCol + 3], sheet.Cells[tableTop + 13, startCol + 3]];
            equipmentColumn.Interior.Color = ColorTranslator.ToOle(Color.LightYellow);
            ReleaseCom(equipmentColumn);

            ApplyTableDataColors(sheet, tableTop, startCol);
        }

        private static void ApplyAutoTableDataColors(Excel.Worksheet sheet, int tableTop, int sampleSlots, int lastColumn)
        {
            int firstBodyRow = tableTop + 1;
            int lastBodyRow = tableTop + AutoReportTableBodyRows;

            SetRangeBackground(sheet, firstBodyRow, 11, lastBodyRow, lastColumn, Color.FromArgb(217, 217, 217));

            for (int row = firstBodyRow; row <= lastBodyRow; row++)
            {
                for (int i = 0; i < sampleSlots; i++)
                {
                    int column = 11 + (i * AutoReportSampleColumns);
                    SetRangeWhiteWhenHasValue(sheet, row, column, row, column + 1);
                    SetRangeWhiteWhenHasValue(sheet, row, column + 2, row, column + 3);
                }

                SetRangeWhiteWhenHasValue(sheet, row, lastColumn, row, lastColumn);
            }
        }

        private static void ApplyTableDataColors(Excel.Worksheet sheet, int tableTop, int startCol)
        {
            int firstBodyRow = tableTop + 1;
            int lastBodyRow = tableTop + 13;
            int firstDataColumn = startCol + 4;
            int judgmentColumn = startCol + 14;

            SetRangeBackground(
                sheet,
                firstBodyRow,
                firstDataColumn,
                lastBodyRow,
                judgmentColumn,
                Color.FromArgb(217, 217, 217));

            for (int row = firstBodyRow; row <= lastBodyRow; row++)
            {
                for (int column = firstDataColumn; column <= judgmentColumn; column++)
                {
                    SetRangeWhiteWhenHasValue(sheet, row, column, row, column);
                }
            }
        }

        private static void SetRangeWhiteWhenHasValue(
            Excel.Worksheet sheet,
            int row1,
            int col1,
            int row2,
            int col2)
        {
            Excel.Range range = null;
            Excel.Range firstCell = null;
            try
            {
                range = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
                firstCell = (Excel.Range)range.Cells[1, 1];
                string value = firstCell.Value2?.ToString();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    range.Interior.Color = ColorTranslator.ToOle(Color.White);
                }
            }
            finally
            {
                ReleaseCom(firstCell);
                ReleaseCom(range);
            }
        }

        private static void SetRangeBackground(
            Excel.Worksheet sheet,
            int row1,
            int col1,
            int row2,
            int col2,
            Color color)
        {
            Excel.Range range = null;
            try
            {
                range = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
                range.Interior.Color = ColorTranslator.ToOle(color);
            }
            finally
            {
                ReleaseCom(range);
            }
        }

        private static string GetEquipmentText(System.Collections.Generic.IEnumerable<DataRow> rows)
        {
            if (rows == null)
            {
                return string.Empty;
            }

            return string.Join(", ", rows
                .Select(row => GetString(row, "EQUIPMENT_NAME"))
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Reports are no longer protected after stamping, but files approved by earlier versions still
        /// are, so every password those versions used has to be tried before the sheet can be edited.
        /// </summary>
        private static void UnprotectStampSheet(Excel.Worksheet sheet)
        {
            if (!Convert.ToBoolean(sheet.ProtectContents))
            {
                return;
            }

            foreach (string password in LegacyStampProtectionPasswords)
            {
                try
                {
                    sheet.Unprotect(password);
                    return;
                }
                catch
                {
                    // Wrong password for this file; try the next one.
                }
            }

            throw new InvalidOperationException(
                "ไม่สามารถปลดล็อก Sheet ของรายงานนี้ได้ (รหัสป้องกันไม่ตรงกับที่ระบบรู้จัก)");
        }

        private static void AddStampImage(Excel.Worksheet sheet, string stampImagePath)
        {
            if (string.IsNullOrWhiteSpace(stampImagePath) || !File.Exists(stampImagePath))
            {
                throw new FileNotFoundException("ไม่พบไฟล์ E-Stamp", stampImagePath ?? string.Empty);
            }

            Excel.Range approveCell = null;
            string tempStampPath = null;
            try
            {
                string excelStampPath = PrepareStampImageForExcel(stampImagePath, out tempStampPath);
                approveCell = GetApproveStampRange(sheet);
                float left = Convert.ToSingle(approveCell.Left);
                float top = Convert.ToSingle(approveCell.Top);
                float width = Convert.ToSingle(approveCell.Width);
                float height = Convert.ToSingle(approveCell.Height);
                RemoveExistingStampPictures(sheet, left, top, width, height);

                if (!TryAddStampPictureInCell(approveCell, excelStampPath))
                {
                    throw new InvalidOperationException(
                        "ไม่สามารถวาง E-Stamp ลงในเซลล์ได้ (Place in Cell) " +
                        "กรุณาตรวจสอบว่าเครื่องนี้ใช้ Excel for Microsoft 365 ที่รองรับรูปภาพในเซลล์");
                }
            }
            finally
            {
                ReleaseCom(approveCell);
                DeleteTempFile(tempStampPath);
            }
        }

        private static void RemoveExistingStampPictures(
            Excel.Worksheet sheet,
            float cellLeft,
            float cellTop,
            float cellWidth,
            float cellHeight)
        {
            Excel.Shapes shapes = null;
            try
            {
                shapes = sheet.Shapes;
                for (int index = shapes.Count; index >= 1; index--)
                {
                    Excel.Shape shape = null;
                    try
                    {
                        shape = shapes.Item(index);
                        if (IsExistingStampShape(shape, cellLeft, cellTop, cellWidth, cellHeight))
                        {
                            shape.Delete();
                        }
                    }
                    finally
                    {
                        ReleaseCom(shape);
                    }
                }
            }
            finally
            {
                ReleaseCom(shapes);
            }
        }

        private static bool IsExistingStampShape(
            Excel.Shape shape,
            float cellLeft,
            float cellTop,
            float cellWidth,
            float cellHeight)
        {
            if (shape == null)
            {
                return false;
            }

            if (string.Equals(shape.Name, StampShapeName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            float shapeCenterX = Convert.ToSingle(shape.Left + (shape.Width / 2));
            float shapeCenterY = Convert.ToSingle(shape.Top + (shape.Height / 2));
            return shapeCenterX >= cellLeft
                && shapeCenterX <= cellLeft + cellWidth
                && shapeCenterY >= cellTop
                && shapeCenterY <= cellTop + cellHeight;
        }
        /// <summary>
        /// Places the stamp as the value of the Approve cell instead of as a floating picture, so it
        /// cannot be dragged out of the block. Excel for Microsoft 365 only: the members are absent from
        /// the Office 2013 PIA this project references, so they are called late-bound and any failure
        /// falls back to the floating picture. Range.InsertPictureInCell is deliberately not used - it
        /// returns E_FAIL from automation on every Excel build tested, both early and late bound.
        /// </summary>
        private static bool TryAddStampPictureInCell(Excel.Range approveCell, string stampImagePath)
        {
            if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
            {
                // PastePictureInCell reads the clipboard, which is only available on an STA thread.
                return false;
            }

            Excel.Range targetCell = null;
            DataObject savedClipboard = null;

            try
            {
                targetCell = (Excel.Range)approveCell.Cells[1, 1];
                savedClipboard = CaptureClipboard();

                using (Image stampImage = Image.FromFile(stampImagePath))
                {
                    Clipboard.SetImage(stampImage);
                }

                if (HasInCellPicture(targetCell))
                {
                    targetCell.ClearContents();
                }

                targetCell.GetType().InvokeMember(
                    "PastePictureInCell",
                    BindingFlags.InvokeMethod,
                    null,
                    targetCell,
                    null);

                return HasInCellPicture(targetCell);
            }
            catch
            {
                return false;
            }
            finally
            {
                RestoreClipboard(savedClipboard);
                ReleaseCom(targetCell);
            }
        }

        private static bool HasInCellPicture(Excel.Range cell)
        {
            try
            {
                object hasRichDataType = cell.GetType().InvokeMember(
                    "HasRichDataType",
                    BindingFlags.GetProperty,
                    null,
                    cell,
                    null);

                return Convert.ToBoolean(hasRichDataType);
            }
            catch
            {
                // Excel builds without the in-cell picture feature do not expose the property at all.
                return false;
            }
        }

        /// <summary>
        /// Copies the clipboard contents out format by format. The object returned by
        /// Clipboard.GetDataObject only wraps the live clipboard, so it goes stale as soon as the stamp
        /// image is copied over it and cannot be used to put the user's data back.
        /// </summary>
        private static DataObject CaptureClipboard()
        {
            try
            {
                System.Windows.Forms.IDataObject current = Clipboard.GetDataObject();
                if (current == null)
                {
                    return null;
                }

                DataObject snapshot = new DataObject();
                foreach (string format in current.GetFormats())
                {
                    try
                    {
                        object data = current.GetData(format);
                        if (data != null)
                        {
                            snapshot.SetData(format, data);
                        }
                    }
                    catch
                    {
                        // Some formats refuse to marshal; keep whatever else was captured.
                    }
                }

                return snapshot;
            }
            catch
            {
                return null;
            }
        }

        private static void RestoreClipboard(DataObject savedClipboard)
        {
            try
            {
                if (savedClipboard == null)
                {
                    Clipboard.Clear();
                }
                else
                {
                    Clipboard.SetDataObject(savedClipboard, true);
                }
            }
            catch
            {
                // Best effort only; losing the previous clipboard contents must not fail an approval.
            }
        }

        private static string PrepareStampImageForExcel(string stampImagePath, out string tempStampPath)
        {
            tempStampPath = null;
            string extension = Path.GetExtension(stampImagePath);
            if (!string.Equals(extension, ".tif", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(extension, ".tiff", StringComparison.OrdinalIgnoreCase))
            {
                return stampImagePath;
            }

            tempStampPath = Path.Combine(Path.GetTempPath(), $"RawMat_EStamp_{Guid.NewGuid():N}.png");
            using (Image stampImage = Image.FromFile(stampImagePath))
            {
                stampImage.Save(tempStampPath, System.Drawing.Imaging.ImageFormat.Png);
            }

            return tempStampPath;
        }

        private static void DeleteTempFile(string tempFilePath)
        {
            if (string.IsNullOrWhiteSpace(tempFilePath) || !File.Exists(tempFilePath))
            {
                return;
            }

            try
            {
                File.Delete(tempFilePath);
            }
            catch
            {
                // The temporary stamp copy is only used while Excel embeds the image.
            }
        }

        private static Excel.Range GetApproveStampRange(Excel.Worksheet sheet)
        {
            if (TryGetApproveStampRangeFromCell(sheet, "AB2", out Excel.Range stampRange)
                || TryGetApproveStampRangeFromCell(sheet, "AA1", out stampRange))
            {
                return stampRange;
            }

            Excel.Range usedRange = null;
            Excel.Range foundCell = null;
            try
            {
                usedRange = sheet.UsedRange;
                foundCell = usedRange.Find(
                    What: "Approve",
                    LookIn: Excel.XlFindLookIn.xlValues,
                    LookAt: Excel.XlLookAt.xlWhole,
                    MatchCase: false);

                if (foundCell != null && TryBuildStampRangeBelowLabel(sheet, foundCell, out stampRange))
                {
                    return stampRange;
                }
            }
            finally
            {
                ReleaseCom(foundCell);
                ReleaseCom(usedRange);
            }

            return sheet.Range["AB3", "AE4"];
        }

        private static bool TryGetApproveStampRangeFromCell(Excel.Worksheet sheet, string cellAddress, out Excel.Range stampRange)
        {
            stampRange = null;
            Excel.Range cell = null;
            try
            {
                cell = sheet.Range[cellAddress];
                if (!IsRangeText(cell, "Approve"))
                {
                    return false;
                }

                return TryBuildStampRangeBelowLabel(sheet, cell, out stampRange);
            }
            catch
            {
                return false;
            }
            finally
            {
                ReleaseCom(cell);
            }
        }

        private static bool TryBuildStampRangeBelowLabel(Excel.Worksheet sheet, Excel.Range labelCell, out Excel.Range stampRange)
        {
            stampRange = null;
            Excel.Range labelArea = null;
            Excel.Range rows = null;
            Excel.Range columns = null;
            try
            {
                labelArea = Convert.ToBoolean(labelCell.MergeCells) ? labelCell.MergeArea : labelCell;
                rows = labelArea.Rows;
                columns = labelArea.Columns;

                int row = Convert.ToInt32(labelArea.Row);
                int column = Convert.ToInt32(labelArea.Column);
                int rowCount = Convert.ToInt32(rows.Count);
                int columnCount = Convert.ToInt32(columns.Count);
                int stampStartRow = row + rowCount;
                
                int stampEndRow = stampStartRow + 1; // default fallback
                Excel.Range nextCell = null;
                Excel.Range nextMergeArea = null;
                try
                {
                    nextCell = (Excel.Range)sheet.Cells[stampStartRow, column];
                    if (Convert.ToBoolean(nextCell.MergeCells))
                    {
                        nextMergeArea = nextCell.MergeArea;
                        int nextRowCount = Convert.ToInt32(nextMergeArea.Rows.Count);
                        stampEndRow = stampStartRow + nextRowCount - 1;
                    }
                }
                catch
                {
                }
                finally
                {
                    ReleaseCom(nextMergeArea);
                    ReleaseCom(nextCell);
                }

                int stampEndColumn = column + Math.Max(1, columnCount) - 1;

                stampRange = sheet.Range[
                    sheet.Cells[stampStartRow, column],
                    sheet.Cells[stampEndRow, stampEndColumn]];
                return true;
            }
            catch
            {
                ReleaseCom(stampRange);
                stampRange = null;
                return false;
            }
            finally
            {
                ReleaseCom(columns);
                ReleaseCom(rows);
                if (!ReferenceEquals(labelArea, labelCell))
                {
                    ReleaseCom(labelArea);
                }
            }
        }

        private static bool IsRangeText(Excel.Range range, string expectedText)
        {
            Excel.Range firstCell = null;
            Excel.Range mergeArea = null;
            try
            {
                firstCell = range;
                if (Convert.ToBoolean(range.MergeCells))
                {
                    mergeArea = range.MergeArea;
                    firstCell = (Excel.Range)mergeArea.Cells[1, 1];
                }

                string value = firstCell.Value2?.ToString() ?? string.Empty;
                return string.Equals(value.Trim(), expectedText, StringComparison.OrdinalIgnoreCase);
            }
            finally
            {
                if (!ReferenceEquals(firstCell, range))
                {
                    ReleaseCom(firstCell);
                }

                ReleaseCom(mergeArea);
            }
        }

        private static bool IsCellText(Excel.Worksheet sheet, string cellAddress, string expectedText)
        {
            Excel.Range cell = null;
            try
            {
                cell = sheet.Range[cellAddress];
                return IsRangeText(cell, expectedText);
            }
            finally
            {
                ReleaseCom(cell);
            }
        }

        private static void SetLabel(Excel.Worksheet sheet, int row1, int col1, int row2, int col2, string text)
        {
            Merge(sheet, row1, col1, row2, col2, text);
            Excel.Range range = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
            range.Interior.Color = ColorTranslator.ToOle(Color.FromArgb(204, 255, 204));
            range.Font.Name = "Tahoma";
            range.Font.Size = 10;
            range.Font.Bold = true;
            ReleaseCom(range);
        }

        private static void SetMergedHeader(Excel.Worksheet sheet, int row, int col1, int col2, string text, Color backgroundColor, Color fontColor)
        {
            Merge(sheet, row, col1, row, col2, text);
            Excel.Range range = sheet.Range[sheet.Cells[row, col1], sheet.Cells[row, col2]];
            range.Font.Name = "Tahoma";
            range.Font.Size = 9;
            range.Font.Bold = true;
            range.Interior.Color = ColorTranslator.ToOle(backgroundColor);
            range.Font.Color = ColorTranslator.ToOle(fontColor);
            range.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
            range.VerticalAlignment = Excel.XlVAlign.xlVAlignCenter;
            range.WrapText = true;
            ReleaseCom(range);
        }

        private static void StyleCheckPointHeader(Excel.Worksheet sheet, int row, int col1, int col2)
        {
            Excel.Range range = sheet.Range[sheet.Cells[row, col1], sheet.Cells[row, col2]];
            range.Font.Name = "Tahoma";
            range.Font.Size = 10;
            range.Font.Bold = false;
            range.Font.Color = ColorTranslator.ToOle(Color.Blue);
            range.HorizontalAlignment = Excel.XlHAlign.xlHAlignLeft;
            ReleaseCom(range);
        }

        private static void StylePageFont(Excel.Worksheet sheet, int topRow, int bottomRow, int lastColumn)
        {
            Excel.Range range = sheet.Range[
                sheet.Cells[topRow, AutoReportStartColumn],
                sheet.Cells[bottomRow, lastColumn]];
            range.Font.Name = "Tahoma";
            range.Font.Size = 10;
            range.Font.Bold = false;
            ReleaseCom(range);
        }

        private static void StyleFont(
            Excel.Worksheet sheet,
            int row1,
            int col1,
            int row2,
            int col2,
            double size,
            bool bold)
        {
            Excel.Range range = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
            range.Font.Name = "Tahoma";
            range.Font.Size = size;
            range.Font.Bold = bold;
            ReleaseCom(range);
        }

        private static void SetHeader(Excel.Worksheet sheet, int row, int col, string text)
        {
            Excel.Range range = (Excel.Range)sheet.Cells[row, col];
            range.Value2 = text;
            range.Font.Bold = true;
            range.Interior.Color = ColorTranslator.ToOle(col <= 3 ? Color.LightBlue : Color.White);
            range.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
            range.VerticalAlignment = Excel.XlVAlign.xlVAlignCenter;
            range.WrapText = true;
            ReleaseCom(range);
        }

        private static void Merge(Excel.Worksheet sheet, int row1, int col1, int row2, int col2, string text)
        {
            Excel.Range range = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
            range.Merge();
            range.Value2 = text ?? string.Empty;
            range.HorizontalAlignment = Excel.XlHAlign.xlHAlignCenter;
            range.VerticalAlignment = Excel.XlVAlign.xlVAlignCenter;
            range.WrapText = true;
            ReleaseCom(range);
        }

        private static void MergeLeft(Excel.Worksheet sheet, int row1, int col1, int row2, int col2, string text)
        {
            Excel.Range range = sheet.Range[sheet.Cells[row1, col1], sheet.Cells[row2, col2]];
            range.Merge();
            range.Value2 = text ?? string.Empty;
            range.HorizontalAlignment = Excel.XlHAlign.xlHAlignLeft;
            range.VerticalAlignment = Excel.XlVAlign.xlVAlignCenter;
            range.WrapText = true;
            ReleaseCom(range);
        }

        private static string GetString(DataRow row, string columnName)
        {
            return row?.Table.Columns.Contains(columnName) == true && row[columnName] != DBNull.Value
                ? row[columnName]?.ToString()
                : string.Empty;
        }

        private static string FormatDate(DateTime? date)
        {
            return date.HasValue && date.Value != DateTime.MinValue
                ? date.Value.ToString("dd-MMM-yyyy")
                : string.Empty;
        }

        private static void ReleaseCom(object comObject)
        {
            if (comObject != null && Marshal.IsComObject(comObject))
            {
#pragma warning disable CA1416
                Marshal.ReleaseComObject(comObject);
#pragma warning restore CA1416
            }
        }
    }
}
