using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch cho Hoàng]: Màn hình Hồ sơ cá nhân Khách hàng.
    /// </summary>
    public class CustomerProfileViewModel : BaseViewModel
    {
        public string TieuDe => "Hồ sơ cá nhân";
        public string MoTa => "Phân công cho: Hoàng • Xem và cập nhật thông tin CCCD, Số điện thoại, GPLX, Hạn GPLX và Địa chỉ của khách hàng đang đăng nhập.";

        public KhachHang? KhachHangHienTai => UserSession.CurrentKhachHang;
        public TaiKhoan? TaiKhoanHienTai => UserSession.CurrentTaiKhoan;
    }
}
