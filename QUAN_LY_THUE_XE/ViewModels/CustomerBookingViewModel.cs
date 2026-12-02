using System;
using System.Collections.ObjectModel;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch cho Huy]: Màn hình Khách hàng tìm/lọc xe, xem lịch rảnh & mã lực, và đặt xe.
    /// </summary>
    public class CustomerBookingViewModel : BaseViewModel
    {
        private readonly VehicleService _vehicleService = new();

        public string TieuDe => "Tìm kiếm & Đặt xe Tự lái";
        public string MoTa => "Phân công cho: Huy • Tìm/lọc xe theo phân khúc, xem lịch rảnh, thông số mã lực (HP) và gửi yêu cầu đặt xe giữ chỗ 30 phút.";

        public ObservableCollection<Xe> DanhSachXeSanSang { get; } = new();

        public CustomerBookingViewModel()
        {
            try
            {
                foreach (var xe in _vehicleService.LayXeSanSang())
                {
                    DanhSachXeSanSang.Add(xe);
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerBookingViewModel.Ctor");
            }
        }
    }
}
