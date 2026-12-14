using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<TaiKhoan> TaiKhoans { get; set; }
        public DbSet<KhachHang> KhachHangs { get; set; }
        public DbSet<Xe> Xes { get; set; }
        public DbSet<DonThue> DonThues { get; set; }
        public DbSet<BienBanGiaoNhan> BienBanGiaoNhans { get; set; }
        public DbSet<PhuPhi> PhuPhis { get; set; }
        public DbSet<HoaDon> HoaDons { get; set; }
        public DbSet<NhatKyHeThong> NhatKyHeThongs { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) // 
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer(
                    @"Server=(localdb)\mssqllocaldb;Database=QuanLyThueXe_G1_DB;Trusted_Connection=True;TrustServerCertificate=True;");
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Ràng buộc Unique
            modelBuilder.Entity<TaiKhoan>()
                .HasIndex(t => t.TenDangNhap)
                .IsUnique();

            modelBuilder.Entity<KhachHang>()
                .HasIndex(k => k.CCCD)
                .IsUnique();

            modelBuilder.Entity<Xe>()
                .HasIndex(x => x.BienSo)
                .IsUnique();

            // Cấu hình quan hệ 1-1 / 1-0..1 giữa TaiKhoan và KhachHang
            modelBuilder.Entity<KhachHang>()
                .HasOne(k => k.TaiKhoan)
                .WithOne(t => t.KhachHang)
                .HasForeignKey<KhachHang>(k => k.MaTK)
                .OnDelete(DeleteBehavior.SetNull);

            // Tránh multiple cascade paths trong SQL Server
            modelBuilder.Entity<DonThue>()
                .HasOne(d => d.KhachHang)
                .WithMany(k => k.DanhSachDonThue)
                .HasForeignKey(d => d.MaKH)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DonThue>()
                .HasOne(d => d.Xe)
                .WithMany(x => x.DanhSachDonThue)
                .HasForeignKey(d => d.MaXe)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<DonThue>()
                .HasOne(d => d.NhanVienDuyet)
                .WithMany(t => t.DonThuesDaDuyet)
                .HasForeignKey(d => d.MaNhanVienDuyet)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<BienBanGiaoNhan>()
                .HasOne(b => b.DonThue)
                .WithMany(d => d.DanhSachBienBan)
                .HasForeignKey(b => b.MaDon)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<BienBanGiaoNhan>()
                .HasOne(b => b.NhanVienThucHien)
                .WithMany(t => t.BienBansThucHien)
                .HasForeignKey(b => b.MaNhanVienThucHien)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PhuPhi>()
                .HasOne(p => p.DonThue)
                .WithMany(d => d.DanhSachPhuPhi)
                .HasForeignKey(p => p.MaDon)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<HoaDon>()
                .HasOne(h => h.DonThue)
                .WithOne(d => d.HoaDon)
                .HasForeignKey<HoaDon>(h => h.MaDon)
                .OnDelete(DeleteBehavior.Cascade);

            // Định nghĩa kiểu tiền tệ decimal(18,2)
            modelBuilder.Entity<Xe>().Property(x => x.GiaThueNgay).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<DonThue>().Property(d => d.TienThueDuKien).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<DonThue>().Property(d => d.TienVAT).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<DonThue>().Property(d => d.TienCocGiuCho).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<DonThue>().Property(d => d.TienCocNhanXe).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<PhuPhi>().Property(p => p.SoTien).HasColumnType("decimal(18,2)");

            modelBuilder.Entity<HoaDon>().Property(h => h.TienThueThucTe).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<HoaDon>().Property(h => h.TongPhuPhi).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<HoaDon>().Property(h => h.TienCocGiuChoDaTru).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<HoaDon>().Property(h => h.SoTienThanhToanCuoi).HasColumnType("decimal(18,2)");
            modelBuilder.Entity<HoaDon>().Property(h => h.TienCocNhanXeHoanLai).HasColumnType("decimal(18,2)");
        }
    }
}
