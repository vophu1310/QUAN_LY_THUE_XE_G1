using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QUAN_LY_THUE_XE.Models
{
    public class DonThue
    {
        [Key]
        public int MaDon { get; set; }

        public int MaKH { get; set; }
        [ForeignKey(nameof(MaKH))]
        public virtual KhachHang KhachHang { get; set; } = null!;

        public int MaXe { get; set; }
        [ForeignKey(nameof(MaXe))]
        public virtual Xe Xe { get; set; } = null!;

        public DateTime NgayBatDau { get; set; }

        public DateTime NgayKetThuc { get; set; }

        [MaxLength(300)]
        public string TuyenDuongDuKien { get; set; } = string.Empty;

        public int QuangDuongDuKienKm { get; set; }

        public decimal TienThueDuKien { get; set; }

        public decimal TienVAT { get; set; }

        // Tiền cọc giữ chỗ mặc định 30%
        public decimal TienCocGiuCho { get; set; }

        // Tiền cọc nhận xe thế chấp (không áp dụng, mặc định 0đ)
        public decimal TienCocNhanXe { get; set; } = 0m;

        // Cơ chế Soft Lock giữ chỗ 30 phút
        public DateTime? HanGiuCho { get; set; }

        // "ChoDuyet", "ChoCoc", "DaCoc", "DangThue", "HoanThanh", "DaHuy", "HetHan"
        [Required, MaxLength(30)]
        public string TrangThai { get; set; } = "ChoDuyet";

        [MaxLength(500)]
        public string LyDoHuyHoacTuChoi { get; set; } = string.Empty;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public int? MaNhanVienDuyet { get; set; }
        [ForeignKey(nameof(MaNhanVienDuyet))]
        public virtual TaiKhoan? NhanVienDuyet { get; set; }

        // Navigation Properties
        public virtual ICollection<BienBanGiaoNhan> DanhSachBienBan { get; set; } = new List<BienBanGiaoNhan>();
        public virtual ICollection<PhuPhi> DanhSachPhuPhi { get; set; } = new List<PhuPhi>();
        public virtual HoaDon? HoaDon { get; set; }
    }
}
