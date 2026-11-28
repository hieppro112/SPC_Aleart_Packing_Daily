using auto_aleart.Model;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace auto_aleart.SQL
{
    public class SQL_data
    {
        public static string connectionString { get; } = "Data Source=192.168.122.2;Initial Catalog=MANUFASPCPD;User ID=kuser;Password=SPC123@";

        //lay danh sach err
        public static string query_getData_err { get; } = @"
            
            WITH weiTTL as (
             SELECT 
              CASE 
               WHEN dtl.RRONYU1 IN ('KJS', 'KJK', 'KJS_TK', 'ERC', 'WRC', 'CRC', 'FJS')
                 AND SUBSTRING(dtl.ZGLOBAL_CODE, 7, 1) = '-'
               THEN SUBSTRING(dtl.ZGLOBAL_CODE, 8, LEN(dtl.ZGLOBAL_CODE))
               ELSE dtl.ZGLOBAL_CODE
              END as Lot,
              SUM(wei.kg)/1000 as TtlKg,
              Count(hed.AUFNR) as TtlPo,
              Count(wei.AUFNR) as TtlPoRec
             FROM  MANUFASPCPD.dbo.MANUFA_F_PD_DT_REQ_HED hed 
             INNER JOIN MANUFASPCPD.dbo.MANUFA_F_PD_DT_ORDER_DTL dtl ON hed.KDAUF = dtl.VBELN
             INNER JOIN MANUFASPCPD.dbo.MANUFA_F_PD_DT_ASSIST ast ON hed.AUFNR = ast.AUFNR
             LEFT JOIN KVH.dbo.PackingScaleHistory wei ON wei.AUFNR  = hed.AUFNR
             LEFT JOIN MANUFASPCPD.dbo.MANUFA_F_PD_DT_REQ_CMT cmt ON hed.AUFNR = cmt.AUFNR
             WHERE ast.CANCEL_STS = '0' 
             AND cmt.PRT_ADDCMT2 not like '%cancel%'

             GROUP BY CASE 
               WHEN dtl.RRONYU1 IN ('KJS', 'KJK', 'KJS_TK', 'ERC', 'WRC', 'CRC', 'FJS')
                 AND SUBSTRING(dtl.ZGLOBAL_CODE, 7, 1) = '-'
               THEN SUBSTRING(dtl.ZGLOBAL_CODE, 8, LEN(dtl.ZGLOBAL_CODE))
               ELSE dtl.ZGLOBAL_CODE
              END
             HAVING Count(hed.AUFNR) = Count(wei.AUFNR)),
            Packing as (
             SELECT pk.CusID,pk.TRANSPORT,pk.PoNo,pk.Div,pk.FERTH,pk.SSD, dtl.RODENK, 
              Sum(Qty) as SumQty, Sum(NW) as SumNW, Min(CaseKGS) as CaseKG
             FROM [F2Database].[dbo].[F2_PackingList_Main] pk
             INNER JOIN MANUFASPCPD.dbo.MANUFA_F_PD_DT_ORDER_DTL dtl 
              ON pk.PoNo = Case WHEN dtl.RRONYU1 IN ('KJS', 'KJK', 'KJS_TK', 'ERC', 'WRC', 'CRC', 'FJS')
                   AND SUBSTRING(dtl.ZGLOBAL_CODE, 7, 1) = '-'
                 THEN SUBSTRING(dtl.ZGLOBAL_CODE, 8, LEN(dtl.ZGLOBAL_CODE))
                 ELSE dtl.ZGLOBAL_CODE
                 END 
              AND pk.SSD = dtl.EDATU
             WHERE SSD = '20261118' 
             AND dtl.RODENK like '1%'
             GROUP BY pk.CusID,pk.TRANSPORT,pk.PoNo,pk.Div,pk.FERTH,pk.SSD, dtl.RODENK)

            SELECT Packing.*, weiTTL.TtlPo, weiTTL.TtlPoRec, weiTTL.TtlKg
            FROM Packing
            LEFT JOIN weiTTL on Packing.PoNo = weiTTL.Lot;";
           
        
        public static List<data> GetdataErr(DateTime date)
            {
                List<data> LdataErr = new List<data>();
            //DateTime datetimeNowST = new DateTime(DateTime.Now.Year,DateTime.Now.Month,1);
            DateTime datetimeNowST = new DateTime(2026,06,01);


            using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    using (SqlCommand cmd = new SqlCommand(query_getData_err, conn))
                    {
                        cmd.Parameters.AddWithValue("@Datest", datetimeNowST.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@DateEN", DateTime.Now.ToString("yyyy-MM-dd"));


                    using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                int.TryParse(reader["SumQty"].ToString(), out int SumQty);
                                int.TryParse(reader["SumNW"].ToString(), out int SumNW);
                                int.TryParse(reader["CaseKG"].ToString(), out int CaseKG);
                                int.TryParse(reader["TtlPo"].ToString(), out int TtlPo);
                                int.TryParse(reader["TtlPoRec"].ToString(), out int TtlPoRec);
                                int.TryParse(reader["TtlKg"].ToString(), out int TtlKg);

                                LdataErr.Add(new data
                                {
                                    CusID = reader["AUFNR"].ToString(),
                                    TRANSPORT = reader["TRANSPORT"].ToString(),
                                    PoNo = reader["PoNo"].ToString(),
                                    FERTH = reader["AFVC_LTXA1"].ToString(),
                                    SSD = reader["LNMGA"].ToString(),
                                    RODENK = reader["XMNGA"].ToString(),
                                    SumQty = SumQty,
                                    SumNW = SumNW,
                                    CaseKG = CaseKG,
                                    TtlPO = TtlPo,
                                    TtlPoRec = TtlPoRec,
                                    TtlKg = TtlKg
                                });
                            }
                        }
                    }
                }
                return LdataErr;
            }
    }
}
