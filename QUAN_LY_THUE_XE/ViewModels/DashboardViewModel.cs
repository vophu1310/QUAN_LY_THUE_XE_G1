using System;
using System.Linq;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch cho Huy]: Màn hình Tổng quan Dashboard KPI & Biểu đồ LiveCharts cho Admin.
    /// </summary>
    public class DashboardViewModel : BaseViewModel
    {
        public string TieuDe => "Tổng quan Hệ thống (KPI & Thống kê)";
        public string MoTa => "Phân công cho: Huy • Thiết kế các thẻ KPI tổng doanh thu, tỷ lệ lấp đầy đội xe và biểu đồ doanh thu với LiveCharts.";

        public int TongSoXe { get; private set; }
        public int TongKhachHang { get; private set; }
        public int TongDonThue { get; private set; }

        public DashboardViewModel()
        {
            try
            {
                using var context = new AppDbContext();
                TongSoXe = context.Xes.Count();
                TongKhachHang = context.KhachHangs.Count();
                TongDonThue = context.DonThues.Count();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "DashboardViewModel.Ctor");
            }
        }
    }
}
