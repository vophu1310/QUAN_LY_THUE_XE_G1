using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QUAN_LY_THUE_XE.Models
{
    public class HoaDon
    {
        [Key]
        public int MaHD { get; set; }

        public int MaDon { get; set; }
        [ForeignKey(nameof(MaDon))]
        public virtual DonThue DonThue { get; set; } = null!;

        public DateTime NgayThanhToan { get; set; } = DateTime.Now;

        public decimal TienThueThucTe { get; set; }

        public decimal TongPhuPhi { get; set; }

        public decimal TienCocGiuChoDaTru { get; set; }

        public decimal SoTienThanhToanCuoi { get; set; }

        public decimal TienCocNhanXeHoanLai { get; set; }

        [MaxLength(50)]
        public string PhuongThucThanhToan { get; set; } = "ChuyenKhoan";
    }
}
