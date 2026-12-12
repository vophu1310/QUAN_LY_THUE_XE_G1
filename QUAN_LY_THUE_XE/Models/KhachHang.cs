using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QUAN_LY_THUE_XE.Models
{
    public class KhachHang
    {
        [Key]
        public int MaKH { get; set; }

        // Nullable vì khách vãng lai tại quầy có thể chưa có tài khoản đăng nhập
        public int? MaTK { get; set; }

        [ForeignKey(nameof(MaTK))]
        public virtual TaiKhoan? TaiKhoan { get; set; }

        [Required, MaxLength(100)]
        public string HoTen { get; set; } = string.Empty;

        [Required, StringLength(12)]
        public string CCCD { get; set; } = string.Empty;

        [Required, MaxLength(15)]
        public string SoDienThoai { get; set; } = string.Empty;

        [MaxLength(30)]
        public string GPLX { get; set; } = string.Empty;

        public DateTime HanGPLX { get; set; } = DateTime.Today.AddYears(5);

        [MaxLength(250)]
        public string DiaChi { get; set; } = string.Empty;

        [MaxLength(500)]
        public string GhiChu { get; set; } = string.Empty;

        // Navigation Properties
        public virtual ICollection<DonThue> DanhSachDonThue { get; set; } = new List<DonThue>();
    }
}
