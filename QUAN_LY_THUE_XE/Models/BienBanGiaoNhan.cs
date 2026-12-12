using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QUAN_LY_THUE_XE.Models
{
    public class BienBanGiaoNhan
    {
        [Key]
        public int MaBB { get; set; }

        public int MaDon { get; set; }
        [ForeignKey(nameof(MaDon))]
        public virtual DonThue DonThue { get; set; } = null!;

        // "GiaoXe", "NhanXe"
        [Required, MaxLength(20)]
        public string LoaiBienBan { get; set; } = "GiaoXe";

        public DateTime ThoiGian { get; set; } = DateTime.Now;

        public int SoKm { get; set; }

        public int MucXangPhanTram { get; set; } = 100;

        [MaxLength(300)]
        public string TinhTrangNgoaiThat { get; set; } = string.Empty;

        [MaxLength(500)]
        public string GhiChu { get; set; } = string.Empty;

        public int? MaNhanVienThucHien { get; set; }
        [ForeignKey(nameof(MaNhanVienThucHien))]
        public virtual TaiKhoan? NhanVienThucHien { get; set; }
    }
}
