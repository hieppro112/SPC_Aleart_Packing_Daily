using auto_aleart.Export;
using auto_aleart.Model;
using auto_aleart.SQL;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace auto_aleart
{
    /// <summary>
    /// Báo cáo số cân từng PO của các lot giao trong ngày cho Packing: mỗi ngày đến giờ chạy (mặc định 07:00) truy vấn SQL, ghi Excel + JSON (Power Automate / Make đọc).
    ///
    /// Cách chạy:
    ///   auto_aleart.exe                 chạy liên tục, mỗi ngày một lần lúc 07:00 (đổi bằng run_time: trong config.txt)
    ///   auto_aleart.exe --once          chạy một lần cho ngày giao hôm nay rồi thoát (dùng cho Task Scheduler / thử tay)
    ///   auto_aleart.exe --once --date=20261121   chạy một lần cho ngày giao chỉ định
    ///   auto_aleart.exe --demo --out=D:\thu     ghi file từ dữ liệu mẫu (không cần SQL) để thử xuất Excel/JSON
    ///   --force                         ghi lại dù hôm nay đã có file
    /// </summary>
    class Program
    {
        private static readonly TimeSpan DefaultRunTime = new TimeSpan(7, 0, 0);
        private const int RetryMinutes = 5;

        private class Options
        {
            public bool Once;
            public bool Demo;
            public bool Force;
            public DateTime? Date;
            public string OutDir;
        }

        static int Main(string[] args)
        {
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }

            var opt = ParseArgs(args);
            Log.Info("CHƯƠNG TRÌNH ALEART CHO PACKING - xuất báo cáo cân lot (Excel + JSON)");

            try
            {
                if (opt.Once || opt.Demo)
                {
                    DateTime ssd = ReportDate(DateTime.Now, opt);
                    bool ok = RunReport(ssd, opt);
                    return ok ? 0 : 1;
                }

                RunForever(opt);
                return 0;
            }
            catch (Exception ex)
            {
                Log.Error("LỖI CHUNG", ex);
                return 1;
            }
        }

        private static Options ParseArgs(string[] args)
        {
            var opt = new Options();
            foreach (var a in args)
            {
                if (a.Equals("--once", StringComparison.OrdinalIgnoreCase)) opt.Once = true;
                else if (a.Equals("--demo", StringComparison.OrdinalIgnoreCase)) opt.Demo = true;
                else if (a.Equals("--force", StringComparison.OrdinalIgnoreCase)) opt.Force = true;
                else if (a.StartsWith("--date=", StringComparison.OrdinalIgnoreCase))
                {
                    DateTime d;
                    if (DateTime.TryParseExact(a.Substring(7), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
                        opt.Date = d.Date;
                    else
                        Log.Warn("Bỏ qua --date không hợp lệ (cần yyyyMMdd): " + a);
                }
                else if (a.StartsWith("--out=", StringComparison.OrdinalIgnoreCase)) opt.OutDir = a.Substring(6).Trim('"');
            }

            return opt;
        }

        /// <summary>Ngày giao cần báo cáo: --date nếu có, không thì hôm nay + ssd_offset (mặc định 0).</summary>
        private static DateTime ReportDate(DateTime now, Options opt)
        {
            if (opt.Date.HasValue)
                return opt.Date.Value;

            int offset = 0;
            int.TryParse(HelperFile.GetServoPortFromConfig("ssd_offset"), out offset);
            return now.Date.AddDays(offset);
        }

        private static TimeSpan ReadRunTime()
        {
            TimeSpan t;
            string cfg = HelperFile.GetServoPortFromConfig("run_time");
            if (!string.IsNullOrWhiteSpace(cfg) && TimeSpan.TryParse(cfg, CultureInfo.InvariantCulture, out t) && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1))
                return t;

            return DefaultRunTime;
        }

        private static void RunForever(Options opt)
        {
            TimeSpan runTime = ReadRunTime();
            Log.Info($"Chạy mỗi ngày lúc {runTime:hh\\:mm}. Thư mục Excel: {HelperFile.ResolveFolder("excel")} | JSON: {HelperFile.ResolveFolder("json")}");

            DateTime lastIdleLog = DateTime.MinValue;

            while (true)
            {
                try
                {
                    DateTime now = DateTime.Now;
                    DateTime ssd = ReportDate(now, opt);

                    if (now.TimeOfDay >= runTime && (opt.Force || !File.Exists(Excel_UP.JsonPath(ssd, opt.OutDir))))
                    {
                        if (!RunReport(ssd, opt))
                        {
                            Log.Warn($"Chưa xuất được báo cáo ngày giao {ssd:yyyy-MM-dd}, thử lại sau {RetryMinutes} phút");
                            Thread.Sleep(TimeSpan.FromMinutes(RetryMinutes));
                            continue;
                        }

                        opt.Force = false;   // --force chỉ áp dụng cho một lần chạy
                    }
                    else if ((now - lastIdleLog).TotalMinutes >= 60)
                    {
                        lastIdleLog = now;
                        DateTime next = now.Date.Add(runTime);
                        if (next <= now) next = next.AddDays(1);
                        Log.Info($"Đang chờ. Lần chạy tiếp theo: {next:yyyy-MM-dd HH:mm} (còn {next - now:hh\\:mm\\:ss})");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("Lỗi trong vòng lặp, thử lại sau 1 phút", ex);
                    Thread.Sleep(TimeSpan.FromMinutes(1));
                    continue;
                }

                Thread.Sleep(TimeSpan.FromSeconds(30));
            }
        }

        /// <summary>Truy vấn dữ liệu rồi ghi Excel + JSON; trả về true khi cả hai file đã được ghi.</summary>
        private static bool RunReport(DateTime ssd, Options opt)
        {
            try
            {
                Log.Info($"Bắt đầu báo cáo ngày giao {ssd:yyyy-MM-dd}{(opt.Demo ? " (DỮ LIỆU MẪU)" : "")}");
                List<data> list = opt.Demo ? SQL_data.GetDemo(ssd) : SQL_data.GetdataErr(ssd);

                int done = list.Count(x => x.Weighed);
                Log.Info($"Số PO: {list.Count} | đã cân: {done} | chưa cân: {list.Count - done}");

                Excel_UP.Export(ssd, list, opt.OutDir);
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("LỖI khi tạo báo cáo", ex);
                return false;
            }
        }
    }
}
