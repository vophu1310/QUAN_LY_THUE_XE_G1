using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    public class AuthService
    {
        private readonly AppDbContext _context;

        public AuthService()
        {
            _context = new AppDbContext();
        }

        public AuthService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Kiểm tra đăng nhập bằng tài khoản và mật khẩu; trả về null nếu sai hoặc bị khóa.
        /// </summary>
        public TaiKhoan? KiemTraDangNhap(string tenDangNhap, string matKhau, out string thongBaoLoi)
        {
            thongBaoLoi = string.Empty;

            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(matKhau))
            {
                thongBaoLoi = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu!";
                return null;
            }

            try
            {
                string user = tenDangNhap.Trim();
                var taiKhoan = _context.TaiKhoans
                    .Include(t => t.KhachHang)
                    .FirstOrDefault(tk => tk.TenDangNhap == user && tk.MatKhau == matKhau);

                if (taiKhoan == null)
                {
                    thongBaoLoi = "Tên đăng nhập hoặc mật khẩu không chính xác!";
                    return null;
                }

                if (!taiKhoan.TrangThaiHoatDong)
                {
                    thongBaoLoi = "Tài khoản của bạn hiện đang bị khóa. Vui lòng liên hệ quản trị viên!";
                    return null;
                }

                return taiKhoan;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AuthService.KiemTraDangNhap");
                thongBaoLoi = "Không thể kết nối CSDL khi kiểm tra đăng nhập. Chi tiết đã ghi vào logs/error.log.";
                return null;
            }
        }

        /// <summary>
        /// Overload giữ tương thích ngược nếu cần gọi ngắn gọn.
        /// </summary>
        public TaiKhoan? KiemTraDangNhap(string tenDangNhap, string matKhau)
        {
            return KiemTraDangNhap(tenDangNhap, matKhau, out _);
        }

        public bool KiemTraTrungTenDangNhap(string tenDangNhap)
        {
            try
            {
                string user = tenDangNhap.Trim();
                return _context.TaiKhoans.Any(t => t.TenDangNhap == user);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AuthService.KiemTraTrungTenDangNhap");
                return false;
            }
        }

        public bool KiemTraTrungCCCD(string cccd)
        {
            try
            {
                string cccdClean = cccd.Trim();
                return _context.KhachHangs.Any(k => k.CCCD == cccdClean);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AuthService.KiemTraTrungCCCD");
                return false;
            }
        }

        /// <summary>
        /// Đăng ký tài khoản Khách hàng mới cùng hồ sơ KhachHang liên kết trong 1 giao dịch.
        /// </summary>
        public bool DangKyKhachHang(TaiKhoan taiKhoanMoi, KhachHang khachHangMoi, out string thongBao)
        {
            thongBao = string.Empty;

            try
            {
                if (_context.TaiKhoans.Any(t => t.TenDangNhap == taiKhoanMoi.TenDangNhap))
                {
                    thongBao = $"Tên đăng nhập '{taiKhoanMoi.TenDangNhap}' đã tồn tại!";
                    return false;
                }

                if (_context.KhachHangs.Any(k => k.CCCD == khachHangMoi.CCCD))
                {
                    thongBao = $"Số CCCD '{khachHangMoi.CCCD}' đã được đăng ký trong hệ thống!";
                    return false;
                }

                using var transaction = _context.Database.BeginTransaction();

                taiKhoanMoi.VaiTro = "KhachHang";
                taiKhoanMoi.TrangThaiHoatDong = true;
                taiKhoanMoi.NgayTao = DateTime.Now;

                _context.TaiKhoans.Add(taiKhoanMoi);
                _context.SaveChanges();

                khachHangMoi.MaTK = taiKhoanMoi.MaTK;
                _context.KhachHangs.Add(khachHangMoi);
                _context.SaveChanges();

                transaction.Commit();

                LogService.GhiNhatKy(
                    "DangKyTaiKhoan",
                    $"KhachHang #{khachHangMoi.MaKH}",
                    $"Đăng ký mới tài khoản '{taiKhoanMoi.TenDangNhap}' cho khách hàng {khachHangMoi.HoTen} (CCCD: {khachHangMoi.CCCD})");

                thongBao = "Đăng ký tài khoản khách hàng thành công!";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AuthService.DangKyKhachHang");
                thongBao = $"Lỗi khi lưu tài khoản vào CSDL: {ex.Message}";
                return false;
            }
        }
    }
}
