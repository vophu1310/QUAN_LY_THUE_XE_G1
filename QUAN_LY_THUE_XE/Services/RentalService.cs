using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    /// <summary>
    /// Lớp dịch vụ phụ trách giao tiếp với CSDL SQL Server về nghiệp vụ Thuê & Trả xe tại quầy.
    /// </summary>
    public class RentalService
    {
        private readonly AppDbContext _context;

        public RentalService(AppDbContext context)
        {
            _context = context;
        }

        // 1. Lấy danh sách tất cả Khách hàng để đổ vào ComboBox chọn người thuê
        public List<KhachHang> LayDanhSachKhachHang()
        {
            try
            {
                return _context.KhachHangs
                               .AsNoTracking()
                               .OrderBy(k => k.HoTen)
                               .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachKhachHang");
                return new List<KhachHang>();
            }
        }

        // 2. Chỉ lọc lấy những chiếc xe đang "SanSang" để cho thuê
        public List<Xe> LayDanhSachXeSanSang()
        {
            try
            {
                return _context.Xes
                               .AsNoTracking()
                               .Where(x => x.TrangThaiVatLy == "SanSang")
                               .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachXeSanSang");
                return new List<Xe>();
            }
        }

        // 3. Lấy danh sách các hợp đồng thuê xe đang có trong CSDL
        public List<DonThue> LayDanhSachDonThue()
        {
            try
            {
                return _context.DonThues
                               .AsNoTracking()
                               .Include(d => d.Xe)
                               .Include(d => d.KhachHang)
                               .OrderByDescending(d => d.NgayTao)
                               .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachDonThue");
                return new List<DonThue>();
            }
        }

        // 4. NGHIỆP VỤ CỐT LÕI: Tạo hợp đồng thuê xe mới
        public bool TaoDonThue(int maKH, int maXe, DateTime ngayBatDau, DateTime ngayKetThuc, decimal tongTienThue, decimal tienVAT, decimal tienCocGiuCho)
        {
            try
            {
                var xe = _context.Xes.Find(maXe);
                if (xe == null || xe.TrangThaiVatLy != "SanSang")
                {
                    return false;
                }

                var donThue = new DonThue
                {
                    MaKH = maKH,
                    MaXe = maXe,
                    NgayTao = DateTime.Now,
                    NgayBatDau = ngayBatDau,
                    NgayKetThuc = ngayKetThuc,
                    TienThueDuKien = tongTienThue + tienVAT,
                    TienVAT = tienVAT,
                    TienCocGiuCho = tienCocGiuCho,
                    TienCocNhanXe = 15000000m,
                    TrangThai = "DangThue",
                    MaNhanVienDuyet = UserSession.CurrentTaiKhoan?.MaTK
                };
                _context.DonThues.Add(donThue);

                // Tự động đổi trạng thái chiếc xe sang "DangThue"
                xe.TrangThaiVatLy = "DangThue";

                _context.SaveChanges();
                LogService.GhiNhatKy("TaoHopDong", $"DonThue #{donThue.MaDon}", $"Tạo hợp đồng thuê xe {xe.BienSo} cho MaKH={maKH}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.TaoDonThue");
                return false;
            }
        }

        // 5. NGHIỆP VỤ TRẢ XE: Đổi xe về lại "SanSang"
        public bool XacNhanTraXe(int maDonThue)
        {
            try
            {
                var donThue = _context.DonThues.Find(maDonThue);
                if (donThue == null) return false;

                donThue.TrangThai = "HoanThanh";

                var xe = _context.Xes.Find(donThue.MaXe);
                if (xe != null)
                {
                    xe.TrangThaiVatLy = "SanSang";
                }

                _context.SaveChanges();
                LogService.GhiNhatKy("TraXe", $"DonThue #{donThue.MaDon}", $"Hoàn thành hợp đồng #{donThue.MaDon}, xe MaXe={donThue.MaXe} trở về SanSang");
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.XacNhanTraXe");
                return false;
            }
        }
    }
}
