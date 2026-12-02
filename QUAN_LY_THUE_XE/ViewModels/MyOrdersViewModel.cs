using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch cho Hoàng]: Màn hình Đơn của tôi (thanh toán VietQR cọc giữ chỗ 30%, hủy đơn hoàn 70%).
    /// </summary>
    public class MyOrdersViewModel : BaseViewModel
    {
        public string TieuDe => "Đơn đặt xe của tôi";
        public string MoTa => "Phân công cho: Hoàng • Theo dõi trạng thái đơn thuê, thanh toán VietQR cọc giữ chỗ 30% trong 30 phút (Soft Lock) và yêu cầu hủy đơn hoàn 70%.";

        public ObservableCollection<DonThue> DanhSachDonCuaToi { get; } = new();

        public MyOrdersViewModel()
        {
            try
            {
                if (UserSession.CurrentKhachHang == null) return;
                using var context = new AppDbContext();
                var list = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.Xe)
                    .Where(d => d.MaKH == UserSession.CurrentKhachHang.MaKH)
                    .OrderByDescending(d => d.NgayTao)
                    .ToList();

                foreach (var item in list)
                    DanhSachDonCuaToi.Add(item);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "MyOrdersViewModel.Ctor");
            }
        }
    }
}
