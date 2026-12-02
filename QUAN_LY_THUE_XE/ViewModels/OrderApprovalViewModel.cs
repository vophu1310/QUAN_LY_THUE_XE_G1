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
    /// [Khung sạch Nhân viên]: Duyệt đơn đặt xe online của khách hàng.
    /// </summary>
    public class OrderApprovalViewModel : BaseViewModel
    {
        public string TieuDe => "Duyệt đơn đặt xe Online";
        public string MoTa => "Kiểm tra hồ sơ khách hàng, duyệt hoặc từ chối đơn trạng thái 'ChoDuyet', kích hoạt đếm ngược giữ chỗ 30 phút (Soft Lock) và xác nhận cọc.";

        public ObservableCollection<DonThue> DanhSachChoDuyet { get; } = new();

        public OrderApprovalViewModel()
        {
            try
            {
                using var context = new AppDbContext();
                var list = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.KhachHang)
                    .Include(d => d.Xe)
                    .Where(d => d.TrangThai == "ChoDuyet" || d.TrangThai == "ChoCoc")
                    .OrderByDescending(d => d.NgayTao)
                    .ToList();

                foreach (var item in list)
                    DanhSachChoDuyet.Add(item);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "OrderApprovalViewModel.Ctor");
            }
        }
    }
}
