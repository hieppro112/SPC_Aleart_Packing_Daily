using auto_aleart.Model;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace auto_aleart.SQL
{
    public class SQL_data
    {
        public static string connectionString { get; } = "Data Source=192.168.122.2;Initial Catalog=MANUFASPCPD;User ID=kvh_write;Password=kvh_wr0te@";

        // Query lấy số cân (TtlSacaleGr) theo từng PO của các lot giao trong ngày (@SSD, định dạng yyyyMMdd) + RequestD từ bảng QC.
        // Thứ tự cột kết quả: Lot, AUFNR, PHCD, PHTX, PSTX, UPDDT, RequestD, TtlSacaleGr, TrangThai.
        public static string query_getData_err { get; } = @"
WITH Packing AS (            -- các lot giao trong ngày
    SELECT DISTINCT pk.PoNo, pk.SSD
    FROM F2Database.dbo.F2_PackingList_Main pk
    WHERE pk.SSD = @SSD
),
PoLot AS (                   -- mỗi PO còn hiệu lực kèm lot của nó
    SELECT DISTINCT
        hed.AUFNR, hed.PHCD, hed.PHTX, hed.PSTX, dtl.EDATU,
        CASE WHEN dtl.RRONYU1 IN ('KJS','KJK','KJS_TK','ERC','WRC','CRC','FJS')
                  AND SUBSTRING(dtl.ZGLOBAL_CODE, 7, 1) = '-'
             THEN SUBSTRING(dtl.ZGLOBAL_CODE, 8, LEN(dtl.ZGLOBAL_CODE))
             ELSE dtl.ZGLOBAL_CODE END AS Lot
    FROM MANUFASPCPD.dbo.MANUFA_F_PD_DT_REQ_HED hed
    JOIN MANUFASPCPD.dbo.MANUFA_F_PD_DT_ORDER_DTL dtl ON hed.KDAUF = dtl.VBELN
    JOIN MANUFASPCPD.dbo.MANUFA_F_PD_DT_ASSIST ast    ON hed.AUFNR = ast.AUFNR
    WHERE ast.CANCEL_STS = '0'
      AND dtl.RODENK LIKE '1%'
      AND NOT EXISTS (SELECT 1 FROM MANUFASPCPD.dbo.MANUFA_F_PD_DT_REQ_CMT cmt
                      WHERE cmt.AUFNR = hed.AUFNR AND cmt.PRT_ADDCMT2 LIKE '%cancel%')
),
LastWei AS (                 -- mỗi PO lấy dòng cân mới nhất
    SELECT AUFNR, TtlSacaleGr, UPDDT,
           ROW_NUMBER() OVER (PARTITION BY AUFNR ORDER BY Id DESC) AS rn
    FROM KVH.dbo.PackingScaleHistory
)
SELECT p.PoNo AS Lot, pl.AUFNR, pl.PHCD, pl.PHTX, pl.PSTX,
       w.UPDDT,
       ka.RequestD, w.TtlSacaleGr,
       CASE WHEN w.AUFNR IS NULL THEN N'Chưa cân' ELSE N'Đã cân' END AS TrangThai
FROM Packing p
JOIN PoLot pl        ON pl.Lot = p.PoNo AND pl.EDATU = p.SSD
LEFT JOIN LastWei w  ON w.AUFNR = pl.AUFNR AND w.rn = 1
OUTER APPLY (
    SELECT TOP (1) k.RequestD
    FROM F2Database.dbo.QC_KAOshakaData_BK07 k
    WHERE k.OrderNo = pl.AUFNR
    ORDER BY k.RequestD DESC
) ka
WHERE LTRIM(pl.PHCD) NOT LIKE 'H%'     -- bỏ PO có PHCD bắt đầu bằng H
  AND ka.RequestD IS NOT NULL          -- bỏ PO không có RequestD
ORDER BY p.PoNo, pl.AUFNR;";

        /// <summary>Chuỗi kết nối: ưu tiên dòng "connection:" trong config.txt, không có thì dùng chuỗi mặc định ở trên.</summary>
        public static string ResolveConnectionString()
        {
            string fromConfig = HelperFile.GetServoPortFromConfig("connection");
            return string.IsNullOrWhiteSpace(fromConfig) ? connectionString : fromConfig;
        }

        /// <summary>Lấy các PO của lot giao ngày <paramref name="ssd"/> kèm số cân và RequestD.</summary>
        public static List<data> GetdataErr(DateTime ssd)
        {
            var result = new List<data>();

            using (var conn = new SqlConnection(ResolveConnectionString()))
            {
                conn.Open();

                using (var cmd = new SqlCommand(query_getData_err, conn))
                {
                    cmd.CommandTimeout = 180;
                    cmd.Parameters.Add("@SSD", SqlDbType.VarChar, 8).Value = ssd.ToString("yyyyMMdd");

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            double? scale = ReadDouble(reader, "TtlSacaleGr");

                            result.Add(new data
                            {
                                Lot = ReadText(reader, "Lot"),
                                AUFNR = ReadText(reader, "AUFNR"),
                                PHCD = ReadText(reader, "PHCD"),
                                PHTX = ReadText(reader, "PHTX"),
                                PSTX = ReadText(reader, "PSTX"),
                                UPDDT = ReadDate(reader, "UPDDT"),
                                RequestD = ReadAnyAsText(reader, "RequestD"),
                                TtlSacaleGr = scale,
                                TrangThai = ReadText(reader, "TrangThai"),
                                Weighed = scale.HasValue
                            });
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>Dữ liệu mẫu để thử xuất Excel/JSON khi không có SQL (chạy với --demo).</summary>
        public static List<data> GetDemo(DateTime ssd)
        {
            DateTime d = ssd.Date;
            Func<string, string, string, double?, int, string, data> make = (lot, po, phtx, scale, minutesAgo, request) => new data
            {
                Lot = lot, AUFNR = po, PHCD = "P0003983", PHTX = phtx, PSTX = "PJXB",
                UPDDT = scale.HasValue ? d.AddHours(7).AddMinutes(-minutesAgo) : (DateTime?)null,
                RequestD = request,
                TtlSacaleGr = scale,
                TrangThai = scale.HasValue ? "Đã cân" : "Chưa cân",
                Weighed = scale.HasValue
            };

            string req = d.AddDays(-2).ToString("yyyy-MM-dd");
            return new List<data>
            {
                make("CP025994044966", "520006808912", "PJXB4-60-0", 12450, 30, req),
                make("CP025994044977", "520006808913", "PJXB4-60-1", 8200, 55, req),
                make("CP025994044977", "520006808914", "PJXB4-60-2", null, 0, req),
                make("CP025994055120", "520006809001", "MSTH5-10", 150750, 600, req),
                make("CP025994061345", "520006809102", "MSTH5-12", null, 0, req)
            };
        }

        private static string ReadText(SqlDataReader r, string col)
        {
            int i = r.GetOrdinal(col);
            return r.IsDBNull(i) ? "" : Convert.ToString(r.GetValue(i)).Trim();
        }

        /// <summary>Đọc cột có kiểu chưa biết trước (ngày hoặc chữ) thành chuỗi: ngày thì định dạng yyyy-MM-dd[ HH:mm:ss].</summary>
        private static string ReadAnyAsText(SqlDataReader r, string col)
        {
            int i = r.GetOrdinal(col);
            if (r.IsDBNull(i))
                return "";

            object v = r.GetValue(i);
            if (v is DateTime)
            {
                var dt = (DateTime)v;
                return dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("yyyy-MM-dd") : dt.ToString("yyyy-MM-dd HH:mm:ss");
            }

            return Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture).Trim();
        }

        private static DateTime? ReadDate(SqlDataReader r, string col)
        {
            int i = r.GetOrdinal(col);
            if (r.IsDBNull(i))
                return null;

            object v = r.GetValue(i);
            return v is DateTime ? (DateTime?)v : null;
        }

        private static double? ReadDouble(SqlDataReader r, string col)
        {
            int i = r.GetOrdinal(col);
            return r.IsDBNull(i) ? (double?)null : Convert.ToDouble(r.GetValue(i), System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}