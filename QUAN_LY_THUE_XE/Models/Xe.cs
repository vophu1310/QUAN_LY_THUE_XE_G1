using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace QUAN_LY_THUE_XE.Models
{
    public class Xe
    {
        [Key]
        public int MaXe { get; set; }

        [Required, MaxLength(20)]
        public string BienSo { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string TenXe { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string HangXe { get; set; } = string.Empty;

        // "Sedan", "SUV", "MPV"
        [Required, MaxLength(30)]
        public string PhanKhuc { get; set; } = "Sedan";

        public int NamSanXuat { get; set; }

        public int SoChoNgoi { get; set; }

        [MaxLength(30)]
        public string HopSo { get; set; } = "Tự động";

        [MaxLength(30)]
        public string LoaiNhienLieu { get; set; } = "Xăng";

        // Công suất động cơ (đơn vị HP)
        public int MaLuc { get; set; }

        [MaxLength(30)]
        public string DungTichDongCo { get; set; } = string.Empty;

        public int GioiHanKmNgay { get; set; } = 300;

        public decimal GiaThueNgay { get; set; }

        public int SoKmHienTai { get; set; }

        // "SanSang", "DangThue", "BaoTri", "NgungHoatDong"
        [Required, MaxLength(30)]
        public string TrangThaiVatLy { get; set; } = "SanSang";

        [MaxLength(500)]
        public string HinhAnh { get; set; } = string.Empty;

        // Navigation Properties
        public virtual ICollection<DonThue> DanhSachDonThue { get; set; } = new List<DonThue>();
    }
}
