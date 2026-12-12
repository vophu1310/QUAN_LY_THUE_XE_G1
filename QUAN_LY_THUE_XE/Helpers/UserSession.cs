using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Helpers
{
    /// <summary>
    /// Quản lý phiên đăng nhập hiện tại của người dùng trong toàn bộ ứng dụng.
    /// </summary>
    public static class UserSession
    {
        public static TaiKhoan? CurrentTaiKhoan { get; set; }
        public static KhachHang? CurrentKhachHang { get; set; }

        public static bool IsAuthenticated => CurrentTaiKhoan != null;
        public static bool IsAdmin => string.Equals(CurrentTaiKhoan?.VaiTro, "Admin", System.StringComparison.OrdinalIgnoreCase);
        public static bool IsNhanVien => string.Equals(CurrentTaiKhoan?.VaiTro, "NhanVien", System.StringComparison.OrdinalIgnoreCase);
        public static bool IsKhachHang => string.Equals(CurrentTaiKhoan?.VaiTro, "KhachHang", System.StringComparison.OrdinalIgnoreCase);

        public static string TenHienThi => CurrentKhachHang?.HoTen
                                        ?? CurrentTaiKhoan?.TenDangNhap
                                        ?? "Khách";

        public static void DangXuat()
        {
            CurrentTaiKhoan = null;
            CurrentKhachHang = null;
        }
    }
}
