using auto_aleart.Export;
using auto_aleart.Model;
using auto_aleart.SQL;
using ClosedXML;
using DocumentFormat.OpenXml.Bibliography;
using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace auto_aleart
{
    class Program
    {
        private static List<data> Ldata = new List<data>();
        Excel_UP excel = new Excel_UP();
        SQL_data sql = new SQL_data();
        //private static DateTime date = DateTime.Now.AddDays(-1);
        private static DateTime date = new DateTime(DateTime.Now.Year,DateTime.Now.Month,1);

        static void Main(string[] args)
        {
            var oldColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("CHƯƠNG TRÌNH ALEART CHO PACKING 7H SÁNG HÀNG NGÀY !!!");
            Console.ForegroundColor = oldColor;

            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Bắt đầu chương trình");
            try
            {
                runtime(date);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - LỖI CHUNG: {ex}");
            }

            // Giữ console mở nếu chạy thủ công
            Console.WriteLine("Nhấn Enter để thoát...");
            Console.ReadLine();
        }

        private static void runtime(DateTime dateFile)
        {
            
            DateTime nextRun = new DateTime(
                  DateTime.Now.Year,
                  DateTime.Now.Month,
                  DateTime.Now.Day,
                  7, 30, 0
                  );

            while (true)
            {
                DateTime now = DateTime.Now;
                DateTime dateNew = DateTime.Now;
                
                if (dateNew >= nextRun)
                {
                    try
                    {
                        string flagFile = $@"{HelperFile.GetServoPortFromConfig("json")}Report-{dateNew.ToString("yyyy - MM - dd")}";

                        Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Kiểm tra file: {flagFile}");

                        if (!File.Exists(flagFile))
                        {
                            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Chạy báo cáo cho ngày {dateNew:yyyy-MM-dd}");
                            runReport(dateNew);
                        }
                        else
                        {
                            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - File đã tồn tại: {flagFile}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - LỖI khi kiểm tra/ghi file: {ex}");
                    }

                    nextRun = nextRun.AddDays(1);
                }

                Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm} Next run 7:30 AM everyday, next in: " + (nextRun - now).ToString());

                // Cho phép điều chỉnh thời gian sleep qua biến môi trường DEBUG_SLEEP_SECONDS khi debug
                int sleepSeconds =  3600; // mặc định 1 giờ
                string env = Environment.GetEnvironmentVariable("DEBUG_SLEEP_SECONDS");
                if (!string.IsNullOrEmpty(env) && int.TryParse(env, out int s))
                {
                    sleepSeconds = s;
                    Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Chạy trong mode debug, sleep {sleepSeconds}s");
                }

                try
                {
                    Thread.Sleep(sleepSeconds * 1000);
                }
                catch (ThreadInterruptedException)
                {
                    Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Sleep bị gián đoạn");
                }
            }
        }

        private static void runReport(DateTime timmer)
        {
            try
            {
                Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Bắt đầu truy vấn dữ liệu từ SQL");
                Ldata = SQL_data.GetdataErr(timmer);
                Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - Số lượng item: {Ldata.Count}");

                if (Ldata.Count > 0)
                {
                    try
                    {
                        Excel_UP.Export_excel(timmer, Ldata);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - LỖI khi xuất Excel: {ex}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - LỖI khi lấy dữ liệu: {ex}");
            }
        }
    }
}
