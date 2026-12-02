using System;
using System.ComponentModel.DataAnnotations;

namespace QUAN_LY_THUE_XE.Models
{
    public class NhatKyHeThong
    {
        [Key]
        public int MaLog { get; set; }

        public DateTime ThoiGian { get; set; } = DateTime.Now;

        [Required, MaxLength(50)]
        public string TenDangNhap { get; set; } = string.Empty;

        [MaxLength(20)]
        public string VaiTro { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string HanhDong { get; set; } = string.Empty;

        [MaxLength(100)]
        public string DoiTuong { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string ChiTiet { get; set; } = string.Empty;
    }
}
