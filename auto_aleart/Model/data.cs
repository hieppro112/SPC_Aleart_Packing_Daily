using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace auto_aleart.Model
{
    /// <summary>
    /// Một dòng báo cáo: một PO của lot giao trong ngày. Thứ tự thuộc tính = thứ tự cột trong Excel và JSON:
    /// Lot, AUFNR, PHCD, PHTX, PSTX, UPDDT, RequestD, TtlWeightGr, TrangThai (rồi Weighed chỉ có trong JSON).
    /// </summary>
    public class data
    {
        /// <summary>Lot (PoNo trong packing list) mà PO thuộc về.</summary>
        public string Lot { get; set; }

        public string AUFNR { get; set; }
        public string PHCD { get; set; }
        public string PHTX { get; set; }
        public string PSTX { get; set; }

        /// <summary>Cột FERTH lấy từ F2_PackingList_Main (dòng mới nhất của lot, nối PoNo = Lot); rỗng nếu lot không có trong packing list.</summary>
        public string FERTH { get; set; }

        /// <summary>Thời điểm cân gần nhất; null nếu chưa cân.</summary>
        public DateTime? UPDDT { get; set; }

        /// <summary>Cột RequestD từ bảng QC_KAOshakaData_BK07 (theo OrderNo = AUFNR).</summary>
        public string RequestD { get; set; }

        /// <summary>Số cân mới nhất của PO (cột TtlWeightGr trong PackingScaleHistory); null nếu PO chưa cân.</summary>
        public double? TtlWeightGr { get; set; }

        /// <summary>"Đã cân" hoặc "Chưa cân" — để Power Automate / Make lọc cảnh báo.</summary>
        public string TrangThai { get; set; }

        /// <summary>true khi PO đã có số cân.</summary>
        public bool Weighed { get; set; }
    }
}
