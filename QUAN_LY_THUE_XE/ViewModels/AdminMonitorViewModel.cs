using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch Admin]: Chỉ xem tổng quan Hợp đồng & Hóa đơn thanh toán.
    /// </summary>
    public class AdminMonitorViewModel : BaseViewModel
    {
        public string TieuDe => "Giám sát Hợp đồng & Hóa đơn";
        public string MoTa => "Chế độ chỉ đọc (Read-Only) dành cho Admin để theo dõi toàn bộ hợp đồng thuê xe và hóa đơn quyết toán trên hệ thống.";

        public ObservableCollection<DonThue> DanhSachHopDong { get; } = new();
        public ObservableCollection<HoaDon> DanhSachHoaDon { get; } = new();

        public AdminMonitorViewModel()
        {
            try
            {
                using var context = new AppDbContext();
                var dts = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.KhachHang)
                    .Include(d => d.Xe)
                    .OrderByDescending(d => d.NgayTao)
                    .ToList();
                foreach (var d in dts) DanhSachHopDong.Add(d);

                var hds = context.HoaDons
                    .AsNoTracking()
                    .OrderByDescending(h => h.NgayThanhToan)
                    .ToList();
                foreach (var h in hds) DanhSachHoaDon.Add(h);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AdminMonitorViewModel.Ctor");
            }
        }
    }
}
