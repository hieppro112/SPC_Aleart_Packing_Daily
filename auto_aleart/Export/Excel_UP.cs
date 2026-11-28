using auto_aleart.Model;
using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Text.Json;
using System.Threading;

namespace auto_aleart.Export
{
    public class Excel_UP
    {
        public static void Export_excel(DateTime timmer,List<data> list,string n_ex = "excel", string n_json = "json")
        {
            if (list.Count>0)
            {
                //DateTime date = DateTime.Now.AddDays(-1);
                using (var wb = new XLWorkbook())
                {
                    var wx = wb.Worksheets.Add("Report");


                    wx.Cell(1, 1).Value = "CusID";
                    wx.Cell(1, 2).Value = "TRANSPORT";
                    wx.Cell(1, 3).Value = "PoNo";
                    wx.Cell(1, 4).Value = "Div";
                    wx.Cell(1, 5).Value = "FERTH";
                    wx.Cell(1, 6).Value = "SSD";
                    wx.Cell(1, 7).Value = "RODENK";
                    wx.Cell(1, 8).Value = "SumQty";
                    wx.Cell(1, 9).Value = "SumNW";
                    wx.Cell(1, 10).Value = "CaseKG";
                    wx.Cell(1, 11).Value = "TtlPO";
                    wx.Cell(1, 12).Value = "TtlPoRec";
                    wx.Cell(1, 13).Value = "TtlKg";



                    int row = 2;

                    foreach (var item in list)
                    {
                        wx.Cell(row, 1).Value = item.CusID;
                        wx.Cell(row, 2).Value = item.TRANSPORT;
                        wx.Cell(row, 3).SetValue(item.PoNo);
                        wx.Cell(row, 4).SetValue(item.Div);
                        wx.Cell(row, 5).Value = item.FERTH;
                        wx.Cell(row, 6).Value = item.SSD;
                        wx.Cell(row, 7).Value = item.RODENK;
                        wx.Cell(row, 8).Value = item.SumQty;
                        wx.Cell(row, 9).Value = item.SumNW;
                        wx.Cell(row, 10).Value = item.CaseKG;
                        wx.Cell(row, 11).Value = item.TtlPO;
                        wx.Cell(row, 12).Value = item.TtlPoRec;
                        wx.Cell(row, 13).Value = item.TtlKg;

                        row++;
                    }

                    var range = wx.Range(1, 1, row - 1, 15);
                    range.CreateTable("Table1");
                    string name_file = $"Report-{timmer.ToString("yyyy - MM - dd")}";
                    string file =
                        $@"{HelperFile.GetServoPortFromConfig($"{n_ex}")}{name_file}.xlsx";
                    Console.WriteLine(" file: " + file);

                    wx.Column(1).Width = 20;
                    wx.Column(2).Width = 20;
                    wx.Column(3).Width = 15;
                    wx.Column(4).Width = 15;
                    wx.Column(5).Width = 15;
                    wx.Column(6).Width = 15;
                    wx.Column(7).Width = 15;
                    wx.Column(8).Width = 15;
                    wx.Column(9).Width = 15;
                    wx.Column(10).Width = 25;
                    wx.Column(11).Width = 15;
                    wx.Column(12).Width = 15;
                    wx.Column(13).Width = 40;



                    wb.SaveAs(file);

                    //xuat file json 
                    string json = JsonSerializer.Serialize(list);

                    File.WriteAllText(
                        $@"{HelperFile.GetServoPortFromConfig($"{n_json}")}{name_file}",
                        json
                    );
                }
            }
        }
    }
}
