using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QUAN_LY_THUE_XE.Models
{
    public class TaiKhoan
    {
        [Key]
        public int MaTK { get; set; }

        [Required, MaxLength(50)]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string MatKhau { get; set; } = string.Empty;

        // "KhachHang", "NhanVien", "Admin"
        [Required, MaxLength(20)]
        public string VaiTro { get; set; } = "KhachHang";

        public bool TrangThaiHoatDong { get; set; } = true;

        public DateTime NgayTao { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual KhachHang? KhachHang { get; set; }
        public virtual ICollection<DonThue> DonThuesDaDuyet { get; set; } = new List<DonThue>();
        public virtual ICollection<BienBanGiaoNhan> BienBansThucHien { get; set; } = new List<BienBanGiaoNhan>();
    }
}
