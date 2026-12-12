using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QUAN_LY_THUE_XE.Models
{
    public class PhuPhi
    {
        [Key]
        public int MaPP { get; set; }

        public int MaDon { get; set; }
        [ForeignKey(nameof(MaDon))]
        public virtual DonThue DonThue { get; set; } = null!;

        // "VuotKm", "ThieuXang", "VeSinh", "HuHong", "TreGio"
        [Required, MaxLength(30)]
        public string LoaiPhuPhi { get; set; } = string.Empty;

        public decimal SoTien { get; set; }

        [MaxLength(500)]
        public string MoTa { get; set; } = string.Empty;
    }
}
