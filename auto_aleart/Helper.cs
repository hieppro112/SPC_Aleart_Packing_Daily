using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace auto_aleart
{
    /// <summary>
    /// Đọc cấu hình từ C:\config_Packing_Aleart\config.txt (mỗi dòng "khóa:giá trị"):
    ///   excel:   thư mục lưu file Excel
    ///   json:    thư mục lưu file JSON (Power Automate / Make đọc)
    ///   connection: (tùy chọn) chuỗi kết nối SQL, thay cho chuỗi mặc định trong mã
    ///   run_time:   (tùy chọn) giờ chạy hằng ngày HH:mm, mặc định 07:00
    ///   ssd_offset: (tùy chọn) ngày giao = hôm nay + số ngày này, mặc định 0
    /// </summary>
    public class HelperFile
    {
        private const string ConfigPath = @"C:\config_Packing_Aleart\config.txt";

        //lay gia tri config
        public static string GetServoPortFromConfig(String s_search)
        {
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    return null;
                }

                foreach (string line in File.ReadAllLines(ConfigPath))
                {
                    if (line.StartsWith($"{s_search}:", StringComparison.OrdinalIgnoreCase))
                    {
                        return line.Substring(line.IndexOf(':') + 1).Trim();
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Log.Error("Không đọc được file cấu hình " + ConfigPath, ex);
                return null;
            }
        }

        /// <summary>Thư mục xuất file theo khóa cấu hình ("excel" / "json"); thiếu cấu hình thì dùng thư mục output cạnh file chạy.</summary>
        public static string ResolveFolder(string key, string overrideFolder = null)
        {
            string folder = overrideFolder;
            if (string.IsNullOrWhiteSpace(folder))
                folder = GetServoPortFromConfig(key);
            if (string.IsNullOrWhiteSpace(folder))
                folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "output");

            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    /// <summary>Ghi log ra màn hình và file logs\log-yyyyMMdd.txt cạnh file chạy.</summary>
    public static class Log
    {
        private static readonly object Gate = new object();

        public static void Info(string message) { Write("INFO ", message); }

        public static void Warn(string message) { Write("WARN ", message); }

        public static void Error(string message, Exception ex = null)
        {
            Write("ERROR", ex == null ? message : message + ": " + ex);
        }

        private static void Write(string level, string message)
        {
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
            lock (Gate)
            {
                try { Console.WriteLine(line); } catch { /* không có console (chạy nền) */ }

                try
                {
                    string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
                    Directory.CreateDirectory(dir);
                    File.AppendAllText(Path.Combine(dir, $"log-{DateTime.Now:yyyyMMdd}.txt"), line + Environment.NewLine, Encoding.UTF8);
                }
                catch { /* log lỗi thì bỏ qua, không làm hỏng chương trình */ }
            }
        }
    }
}
