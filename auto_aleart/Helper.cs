using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace auto_aleart
{
     public class HelperFile
    {
        //lay gia tri config
        public static string GetServoPortFromConfig(String s_search)
        {
            string configPath = @"C:\config_Packing_Aleart\config.txt";

            try
            {
                // Kiểm tra file có tồn tại không
                if (!File.Exists(configPath))
                {
                    return null;
                }

                // Đọc tất cả các dòng trong file
                string[] lines = File.ReadAllLines(configPath);

                foreach (string line in lines)
                {
                    if (line.StartsWith($"{s_search}:"))
                    {

                        string port = line.Substring(line.IndexOf(':') + 1);
                        return port;
                    }
                }
                // Không tìm thấy dòng Name_Servo
                return null;
            }
            catch (Exception ex)
            {
                return null;
            }
        }
    }
}
