using auto_aleart.Model;
using ClosedXML.Excel;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace auto_aleart.Export
{
    /// <summary>Kết quả xuất báo cáo: đường dẫn hai file đã ghi.</summary>
    public class ExportResult
    {
        public string ExcelFile { get; set; }
        public string JsonFile { get; set; }
    }

    public class Excel_UP
    {
        private static readonly string[] Headers =
        {
            "Lot", "AUFNR", "PHCD", "PHTX", "PSTX", "FERTH", "UPDDT", "RequestD", "TtlWeightGr", "TrangThai"
        };

        private static readonly double[] Widths = { 20, 16, 14, 18, 14, 18, 20, 20, 16, 12 };

        /// <summary>Tên file theo ngày giao (SSD): Report-yyyy-MM-dd.xlsx / .json.</summary>
        public static string FileBaseName(DateTime ssd) { return "Report-" + ssd.ToString("yyyy-MM-dd"); }

        public static string ExcelPath(DateTime ssd, string folderOverride = null)
            => Path.Combine(HelperFile.ResolveFolder("excel", folderOverride), FileBaseName(ssd) + ".xlsx");

        public static string JsonPath(DateTime ssd, string folderOverride = null)
            => Path.Combine(HelperFile.ResolveFolder("json", folderOverride), FileBaseName(ssd) + ".json");

        /// <summary>
        /// Ghi Excel rồi JSON (JSON ghi sau cùng vì cũng là dấu hiệu "đã xong" của ngày đó). Luôn ghi, kể cả khi danh sách rỗng,
        /// để Power Automate / Make có file mà đọc. File được ghi ra tên tạm rồi đổi tên nên không bao giờ đọc phải file dở.
        /// </summary>
        public static ExportResult Export(DateTime ssd, List<data> list, string folderOverride = null)
        {
            string excelFile = ExcelPath(ssd, folderOverride);
            string jsonFile = JsonPath(ssd, folderOverride);

            WriteAtomic(excelFile, BuildExcel(ssd, list));
            Log.Info("Đã ghi Excel: " + excelFile);

            string json = JsonConvert.SerializeObject(list, Formatting.Indented,
                new JsonSerializerSettings { DateFormatString = "yyyy-MM-dd HH:mm:ss" });
            WriteAtomic(jsonFile, new UTF8Encoding(false).GetBytes(json));
            Log.Info("Đã ghi JSON : " + jsonFile);

            return new ExportResult { ExcelFile = excelFile, JsonFile = jsonFile };
        }

        private static byte[] BuildExcel(DateTime ssd, List<data> list)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Report");
                for (int c = 0; c < Headers.Length; c++)
                    ws.Cell(1, c + 1).Value = Headers[c];

                int row = 2;
                foreach (var item in list)
                {
                    ws.Cell(row, 1).SetValue(item.Lot ?? "");        // giữ dạng chữ để Excel không đổi mã thành số
                    ws.Cell(row, 2).SetValue(item.AUFNR ?? "");
                    ws.Cell(row, 3).SetValue(item.PHCD ?? "");
                    ws.Cell(row, 4).SetValue(item.PHTX ?? "");
                    ws.Cell(row, 5).SetValue(item.PSTX ?? "");
                    ws.Cell(row, 6).SetValue(item.FERTH ?? "");
                    if (item.UPDDT.HasValue) ws.Cell(row, 7).SetValue(item.UPDDT.Value);
                    ws.Cell(row, 8).SetValue(item.RequestD ?? "");
                    if (item.TtlWeightGr.HasValue) ws.Cell(row, 9).SetValue(item.TtlWeightGr.Value);
                    ws.Cell(row, 10).SetValue(item.TrangThai ?? "");

                    if (!item.Weighed)
                        ws.Range(row, 1, row, Headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FDE2E2");

                    row++;
                }

                if (list.Count > 0)
                {
                    var table = ws.Range(1, 1, row - 1, Headers.Length).CreateTable("Report");
                    table.Theme = XLTableTheme.TableStyleLight9;
                }
                else
                {
                    ws.Range(1, 1, 1, Headers.Length).Style.Font.Bold = true;
                }

                for (int c = 0; c < Widths.Length; c++)
                    ws.Column(c + 1).Width = Widths[c];
                ws.Column(7).Style.DateFormat.Format = "yyyy-mm-dd hh:mm:ss";
                ws.Column(9).Style.NumberFormat.Format = "#,##0.###";
                ws.SheetView.FreezeRows(1);

                // Trang tóm tắt
                var sum = wb.Worksheets.Add("Tong hop");
                int done = list.Count(x => x.Weighed);
                int lots = list.Select(x => x.Lot).Distinct().Count();
                int lotsMissing = list.Where(x => !x.Weighed).Select(x => x.Lot).Distinct().Count();
                double totalScale = list.Where(x => x.TtlWeightGr.HasValue).Sum(x => x.TtlWeightGr.Value);

                var rows = new[]
                {
                    new[] { "Ngày giao (SSD)", ssd.ToString("yyyy-MM-dd") },
                    new[] { "Thời điểm tạo báo cáo", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") },
                    new[] { "Tổng số lot", lots.ToString() },
                    new[] { "Lot còn PO chưa cân", lotsMissing.ToString() },
                    new[] { "Tổng số PO", list.Count.ToString() },
                    new[] { "PO đã cân", done.ToString() },
                    new[] { "PO chưa cân", (list.Count - done).ToString() },
                    new[] { "Tổng TtlWeightGr đã cân", totalScale.ToString("#,##0.###") }
                };
                for (int r = 0; r < rows.Length; r++)
                {
                    sum.Cell(r + 1, 1).SetValue(rows[r][0]);
                    sum.Cell(r + 1, 2).SetValue(rows[r][1]);
                }

                sum.Range(1, 1, rows.Length, 1).Style.Font.Bold = true;
                sum.Column(1).Width = 26;
                sum.Column(2).Width = 22;

                using (var ms = new MemoryStream())
                {
                    wb.SaveAs(ms);
                    return ms.ToArray();
                }
            }
        }

        /// <summary>Ghi ra file tạm cùng thư mục rồi thay thế file đích (không để lại file dở khi lỗi hoặc đang có người đọc).</summary>
        private static void WriteAtomic(string path, byte[] content)
        {
            string tmp = path + ".tmp";
            File.WriteAllBytes(tmp, content);
            try
            {
                if (File.Exists(path))
                    File.Replace(tmp, path, null);
                else
                    File.Move(tmp, path);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }
    }
}
