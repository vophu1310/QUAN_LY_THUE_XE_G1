using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    /// <summary>
    /// Tầng Service EF Core cho Module Quản lý Đội xe (bảng Xes).
    /// [Khung sạch dành cho bạn Huy phát triển CRUD xe, bảo trì và quy tắc nghiệp vụ BR-01].
    /// </summary>
    public class VehicleService
    {
        public const string TrangThaiSanSang = "SanSang";
        public const string TrangThaiDangThue = "DangThue";
        public const string TrangThaiBaoTri = "BaoTri";
        public const string TrangThaiNgungHoatDong = "NgungHoatDong";

        public List<Xe> LayTatCaXe()
        {
            try
            {
                using var context = new AppDbContext();
                return context.Xes
                    .AsNoTracking()
                    .OrderByDescending(x => x.MaXe)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.LayTatCaXe");
                return new List<Xe>();
            }
        }

        public List<Xe> LayXeSanSang()
        {
            try
            {
                using var context = new AppDbContext();
                return context.Xes
                    .AsNoTracking()
                    .Where(x => x.TrangThaiVatLy == TrangThaiSanSang)
                    .OrderBy(x => x.TenXe)
                    .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.LayXeSanSang");
                return new List<Xe>();
            }
        }

        public bool ThemXe(Xe xe, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                if (context.Xes.Any(x => x.BienSo == xe.BienSo.Trim()))
                {
                    thongBao = $"Biển số '{xe.BienSo}' đã tồn tại.";
                    return false;
                }

                context.Xes.Add(xe);
                context.SaveChanges();
                LogService.GhiNhatKy("ThemXe", $"Xe #{xe.MaXe}", $"Thêm xe {xe.TenXe} ({xe.BienSo})");
                thongBao = "Thêm phương tiện thành công.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.ThemXe");
                thongBao = $"Lỗi thêm xe: {ex.Message}";
                return false;
            }
        }

        public bool CapNhatXe(Xe xe, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                var existing = context.Xes.FirstOrDefault(x => x.MaXe == xe.MaXe);
                if (existing == null)
                {
                    thongBao = "Không tìm thấy xe.";
                    return false;
                }

                existing.BienSo = xe.BienSo.Trim();
                existing.TenXe = xe.TenXe.Trim();
                existing.HangXe = xe.HangXe.Trim();
                existing.PhanKhuc = xe.PhanKhuc;
                existing.NamSanXuat = xe.NamSanXuat;
                existing.SoChoNgoi = xe.SoChoNgoi;
                existing.HopSo = xe.HopSo;
                existing.LoaiNhienLieu = xe.LoaiNhienLieu;
                existing.MaLuc = xe.MaLuc;
                existing.DungTichDongCo = xe.DungTichDongCo;
                existing.GioiHanKmNgay = xe.GioiHanKmNgay;
                existing.GiaThueNgay = xe.GiaThueNgay;
                existing.SoKmHienTai = xe.SoKmHienTai;
                existing.TrangThaiVatLy = xe.TrangThaiVatLy;
                existing.HinhAnh = xe.HinhAnh;

                context.SaveChanges();
                LogService.GhiNhatKy("CapNhatXe", $"Xe #{existing.MaXe}", $"Cập nhật xe {existing.TenXe} ({existing.BienSo})");
                thongBao = "Cập nhật phương tiện thành công.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.CapNhatXe");
                thongBao = $"Lỗi cập nhật xe: {ex.Message}";
                return false;
            }
        }

        public bool XoaMemXe(int maXe, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                var xe = context.Xes.FirstOrDefault(x => x.MaXe == maXe);
                if (xe == null)
                {
                    thongBao = "Không tìm thấy xe.";
                    return false;
                }

                if (xe.TrangThaiVatLy == TrangThaiDangThue)
                {
                    thongBao = "Vi phạm BR-01: Không thể ngưng hoạt động xe đang được thuê.";
                    return false;
                }

                xe.TrangThaiVatLy = xe.TrangThaiVatLy == TrangThaiNgungHoatDong
                    ? TrangThaiSanSang
                    : TrangThaiNgungHoatDong;

                context.SaveChanges();
                LogService.GhiNhatKy("DoiTrangThaiXe", $"Xe #{maXe}", $"Đổi trạng thái xe {xe.BienSo} -> {xe.TrangThaiVatLy}");
                thongBao = $"Đã cập nhật trạng thái xe thành {xe.TrangThaiVatLy}.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.XoaMemXe");
                thongBao = $"Lỗi thao tác xe: {ex.Message}";
                return false;
            }
        }
    }
}
