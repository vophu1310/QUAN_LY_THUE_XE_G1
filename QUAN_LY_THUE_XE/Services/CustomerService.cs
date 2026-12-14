using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    /// <summary>
    /// Tầng Service EF Core cho Module Quản lý Khách hàng (bảng KhachHangs).
    /// [Khung sạch dành cho bạn Hoàng phát triển CRUD, validation 2 lớp và lịch sử thuê].
    /// </summary>
    public class CustomerService
    {
        public int LayMaKhachHangTiepTheo()
        {
            try
            {
                using var context = new AppDbContext();
                int maxId = context.KhachHangs.Any() ? context.KhachHangs.Max(k => k.MaKH) : 0;
                return maxId + 1;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.LayMaKhachHangTiepTheo");
                return 1;
            }
        }
        public List<KhachHang> LayTatCaKhachHang()
        {
            try
            {
                using var context = new AppDbContext();
                return context.KhachHangs
                    .AsNoTracking()
                    .OrderBy(k => k.HoTen)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.LayTatCaKhachHang");
                return new List<KhachHang>();
            }
        }

        public List<KhachHang> TimKiemKhachHang(string tuKhoa)
        {
            try
            {
                using var context = new AppDbContext();
                if (string.IsNullOrWhiteSpace(tuKhoa))
                    return LayTatCaKhachHang();

                string kw = tuKhoa.Trim();
                return context.KhachHangs
                    .AsNoTracking()
                    .Where(k => k.HoTen.Contains(kw)
                             || k.CCCD.Contains(kw)
                             || k.SoDienThoai.Contains(kw))
                    .OrderBy(k => k.HoTen)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.TimKiemKhachHang");
                return new List<KhachHang>();
            }
        }


        // Hàm kiểm tra hợp lệ dữ liệu khách hàng ở tầng Service (chặn dữ liệu lỗi trước khi ghi DB)
        private static bool ValidateKhachHang(KhachHang? kh, out string thongBao)
        {
            thongBao = string.Empty;

            if (kh == null)
            {
                thongBao = "Thông tin khách hàng không hợp lệ.";
                return false;
            }

            string hoTen = (kh.HoTen ?? string.Empty).Trim();
            string cccd = (kh.CCCD ?? string.Empty).Trim();
            string sdt = (kh.SoDienThoai ?? string.Empty).Trim();
            string gplx = (kh.GPLX ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(hoTen)
                || string.IsNullOrWhiteSpace(cccd)
                || string.IsNullOrWhiteSpace(sdt)
                || string.IsNullOrWhiteSpace(gplx))
            {
                thongBao = "Vui lòng nhập đầy đủ Họ tên, Số điện thoại, CCCD và Số GPLX.";
                return false;
            }

            if (cccd.Length != 12 || !cccd.All(char.IsDigit))
            {
                thongBao = "Số CCCD phải gồm đúng 12 chữ số.";
                return false;
            }

            if (sdt.Length != 10 || !sdt.All(char.IsDigit) || sdt[0] != '0')
            {
                thongBao = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.";
                return false;
            }

            if (kh.HanGPLX.Date <= DateTime.Today)
            {
                thongBao = "Hạn GPLX phải lớn hơn ngày hiện tại.";
                return false;
            }

            return true;
        }

        public bool ThemKhachHang(KhachHang kh, out string thongBao)
        {
            thongBao = string.Empty;

            // Kiểm tra định dạng và hạn GPLX trước khi mở kết nối DB
            if (!ValidateKhachHang(kh, out thongBao))
                return false;

            try
            {
                using var context = new AppDbContext();
                string cccdMoi = kh.CCCD.Trim();

                // Kiểm tra trùng CCCD với bất kỳ khách hàng nào đã có trong DB
                if (context.KhachHangs.Any(k => k.CCCD == cccdMoi))
                {
                    thongBao = $"Số CCCD '{cccdMoi}' đã tồn tại trong hệ thống.";
                    return false;
                }

                kh.CCCD = cccdMoi;
                kh.HoTen = kh.HoTen.Trim();
                kh.SoDienThoai = kh.SoDienThoai.Trim();
                kh.GPLX = (kh.GPLX ?? string.Empty).Trim();
                kh.DiaChi = (kh.DiaChi ?? string.Empty).Trim();
                kh.GhiChu = (kh.GhiChu ?? string.Empty).Trim();

                context.KhachHangs.Add(kh);
                context.SaveChanges();

                LogService.GhiNhatKy("ThemKhachHang", $"KhachHang #{kh.MaKH}", $"Thêm khách hàng {kh.HoTen} (CCCD: {kh.CCCD})");
                thongBao = $"Đã thêm khách hàng {kh.HoTen} thành công.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.ThemKhachHang");
                thongBao = $"Lỗi khi thêm khách hàng: {ex.Message}";
                return false;
            }
        }

        public bool CapNhatKhachHang(KhachHang kh, out string thongBao)
        {
            thongBao = string.Empty;

            // Kiểm tra định dạng và hạn GPLX trước khi mở kết nối DB
            if (!ValidateKhachHang(kh, out thongBao))
                return false;

            try
            {
                using var context = new AppDbContext();
                var existing = context.KhachHangs.FirstOrDefault(k => k.MaKH == kh.MaKH);
                if (existing == null)
                {
                    thongBao = "Không tìm thấy khách hàng cần cập nhật.";
                    return false;
                }

                string cccdMoi = kh.CCCD.Trim();
                // Kiểm tra trùng CCCD với khách hàng khác trong DB
                if (context.KhachHangs.Any(k => k.CCCD == cccdMoi && k.MaKH != kh.MaKH))
                {
                    thongBao = $"Số CCCD '{cccdMoi}' đã thuộc về khách hàng khác.";
                    return false;
                }

                existing.HoTen = kh.HoTen.Trim();
                existing.CCCD = cccdMoi;
                existing.SoDienThoai = kh.SoDienThoai.Trim();
                existing.GPLX = (kh.GPLX ?? string.Empty).Trim();
                existing.HanGPLX = kh.HanGPLX;
                existing.DiaChi = (kh.DiaChi ?? string.Empty).Trim();
                existing.GhiChu = (kh.GhiChu ?? string.Empty).Trim();

                context.SaveChanges();
                LogService.GhiNhatKy("CapNhatKhachHang", $"KhachHang #{existing.MaKH}", $"Cập nhật hồ sơ khách hàng {existing.HoTen}");
                thongBao = $"Đã cập nhật thông tin khách hàng {existing.HoTen}.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.CapNhatKhachHang");
                thongBao = $"Lỗi khi cập nhật khách hàng: {ex.Message}";
                return false;
            }
        }

        public bool XoaKhachHang(int maKH, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                var existing = context.KhachHangs.FirstOrDefault(k => k.MaKH == maKH);
                if (existing == null)
                {
                    thongBao = "Không tìm thấy khách hàng.";
                    return false;
                }

                if (context.DonThues.Any(d => d.MaKH == maKH))
                {
                    thongBao = "Không thể xóa khách hàng đã có lịch sử hợp đồng thuê xe.";
                    return false;
                }

                context.KhachHangs.Remove(existing);
                context.SaveChanges();
                LogService.GhiNhatKy("XoaKhachHang", $"KhachHang #{maKH}", $"Đã xóa khách hàng {existing.HoTen}");
                thongBao = $"Đã xóa khách hàng {existing.HoTen}.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.XoaKhachHang");
                thongBao = $"Lỗi khi xóa khách hàng: {ex.Message}";
                return false;
            }
        }

        public List<DonThue> LayLichSuThueTheoKhachHang(int maKH)
        {
            try
            {
                using var context = new AppDbContext();
                return context.DonThues
                    .AsNoTracking()
                    .Include(d => d.Xe)
                    .Where(d => d.MaKH == maKH)
                    .OrderByDescending(d => d.NgayTao)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerService.LayLichSuThueTheoKhachHang");
                return new List<DonThue>();
            }
        }
    }
}
