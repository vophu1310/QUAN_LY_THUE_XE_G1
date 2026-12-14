using System;
using System.Globalization;
using System.Windows.Data;

namespace QUAN_LY_THUE_XE.Helpers
{
    /// <summary>
    /// Chuyển đổi các mã trạng thái, vai trò, loại phụ phí, phương thức thanh toán và hành động lưu trong CSDL (không dấu)
    /// sang tiếng Việt có dấu để hiển thị thân thiện trên giao diện WPF mà không ảnh hưởng dữ liệu DB.
    /// </summary>
    public class VietnameseDisplayConverter : IValueConverter
    {
        public static string ToVietnamese(string? code)
        {
            if (string.IsNullOrWhiteSpace(code)) return string.Empty;

            return code.Trim() switch
            {
                // Trạng thái đơn thuê
                "ChoDuyet" => "Chờ duyệt",
                "ChoCoc" => "Chờ cọc",
                "DaCoc" => "Đã cọc",
                "DangThue" => "Đang thuê",
                "HoanThanh" => "Hoàn thành",
                "DaHuy" => "Đã hủy",
                "HetHan" => "Hết hạn",

                // Trạng thái xe
                "SanSang" => "Sẵn sàng",
                "BaoTri" => "Bảo trì",
                "NgungHoatDong" => "Ngưng hoạt động",

                // Loại biên bản
                "GiaoXe" => "Giao xe",
                "NhanXe" => "Nhận xe",

                // Loại phụ phí
                "VuotKm" => "Vượt Km",
                "ThieuXang" => "Thiếu xăng",
                "VeSinh" => "Vệ sinh",
                "HuHong" => "Hư hỏng",
                "TreGio" => "Trễ giờ",

                // Phương thức thanh toán
                "ChuyenKhoan" => "Chuyển khoản",
                "TienMat" => "Tiền mặt",
                "QuetThe" => "Quẹt thẻ",

                // Vai trò
                "Admin" => "Quản trị viên",
                "NhanVien" => "Nhân viên",
                "KhachHang" => "Khách hàng",
                "System" => "Hệ thống",

                // Hành động nhật ký hệ thống
                "DangNhap" => "Đăng nhập",
                "DangXuat" => "Đăng xuất",
                "DangKyTaiKhoan" => "Đăng ký tài khoản",
                "TaoHopDong" => "Tạo hợp đồng",
                "DatXeOnline" => "Đặt xe online",
                "DuyetDon" => "Duyệt đơn",
                "TuChoiDon" => "Từ chối đơn",
                "XacNhanCoc" => "Xác nhận cọc",
                "NhanXeQuyetToan" => "Nhận xe & Quyết toán",
                "TraXe" => "Trả xe",
                "GiaiPhongDonQuaHan" => "Giải phóng đơn quá hạn",
                "ThemKhachHang" => "Thêm khách hàng",
                "CapNhatKhachHang" => "Cập nhật khách hàng",
                "XoaKhachHang" => "Xóa khách hàng",
                "ThemXe" => "Thêm xe",
                "CapNhatXe" => "Cập nhật xe",
                "DoiTrangThaiXe" => "Đổi trạng thái xe",

                _ => code
            };
        }

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return ToVietnamese(value?.ToString());
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
