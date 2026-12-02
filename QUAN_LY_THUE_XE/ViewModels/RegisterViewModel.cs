using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly AuthService _authService;

        private string _tenDangNhap = string.Empty;
        public string TenDangNhap
        {
            get => _tenDangNhap;
            set { if (SetProperty(ref _tenDangNhap, value)) ThongBaoLoi = string.Empty; }
        }

        private string _matKhau = string.Empty;
        public string MatKhau
        {
            get => _matKhau;
            set { if (SetProperty(ref _matKhau, value)) ThongBaoLoi = string.Empty; }
        }

        private string _xacNhanMatKhau = string.Empty;
        public string XacNhanMatKhau
        {
            get => _xacNhanMatKhau;
            set { if (SetProperty(ref _xacNhanMatKhau, value)) ThongBaoLoi = string.Empty; }
        }

        private string _hoTen = string.Empty;
        public string HoTen
        {
            get => _hoTen;
            set { if (SetProperty(ref _hoTen, value)) ThongBaoLoi = string.Empty; }
        }

        private string _cccd = string.Empty;
        public string CCCD
        {
            get => _cccd;
            set { if (SetProperty(ref _cccd, value)) ThongBaoLoi = string.Empty; }
        }

        private string _soDienThoai = string.Empty;
        public string SoDienThoai
        {
            get => _soDienThoai;
            set { if (SetProperty(ref _soDienThoai, value)) ThongBaoLoi = string.Empty; }
        }

        private string _gplx = string.Empty;
        public string GPLX
        {
            get => _gplx;
            set { if (SetProperty(ref _gplx, value)) ThongBaoLoi = string.Empty; }
        }

        private DateTime _hanGPLX = DateTime.Today.AddYears(5);
        public DateTime HanGPLX
        {
            get => _hanGPLX;
            set { if (SetProperty(ref _hanGPLX, value)) ThongBaoLoi = string.Empty; }
        }

        private string _diaChi = string.Empty;
        public string DiaChi
        {
            get => _diaChi;
            set { if (SetProperty(ref _diaChi, value)) ThongBaoLoi = string.Empty; }
        }

        private string _thongBaoLoi = string.Empty;
        public string ThongBaoLoi
        {
            get => _thongBaoLoi;
            set => SetProperty(ref _thongBaoLoi, value);
        }

        public ICommand DangKyCommand { get; }
        public ICommand QuayLaiDangNhapCommand { get; }

        public RegisterViewModel()
        {
            _authService = new AuthService();
            DangKyCommand = new RelayCommand(ThucHienDangKy);
            QuayLaiDangNhapCommand = new RelayCommand(QuayLaiDangNhap);
        }

        private void ThucHienDangKy(object? parameter)
        {
            ThongBaoLoi = string.Empty;

            string user = TenDangNhap.Trim();
            string hoTen = HoTen.Trim();
            string cccd = CCCD.Trim();
            string sdt = SoDienThoai.Trim();
            string gplx = GPLX.Trim();
            string diaChi = DiaChi.Trim();

            // 1. Validation các trường bắt buộc
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(MatKhau) ||
                string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(cccd) ||
                string.IsNullOrWhiteSpace(sdt))
            {
                ThongBaoLoi = "Vui lòng nhập đầy đủ Tên đăng nhập, Mật khẩu, Họ tên, CCCD và Số điện thoại.";
                return;
            }

            if (user.Length < 4 || user.Contains(' '))
            {
                ThongBaoLoi = "Tên đăng nhập phải từ 4 ký tự trở lên và không chứa khoảng trắng.";
                return;
            }

            if (MatKhau.Length < 6)
            {
                ThongBaoLoi = "Mật khẩu phải có ít nhất 6 ký tự.";
                return;
            }

            if (MatKhau != XacNhanMatKhau)
            {
                ThongBaoLoi = "Mật khẩu xác nhận không khớp.";
                return;
            }

            // 2. Validation CCCD đủ 12 số & SĐT đủ 10 số bắt đầu bằng 0
            if (cccd.Length != 12 || !cccd.All(char.IsDigit))
            {
                ThongBaoLoi = "CCCD phải gồm đúng 12 chữ số.";
                return;
            }

            if (sdt.Length != 10 || !sdt.All(char.IsDigit) || sdt[0] != '0')
            {
                ThongBaoLoi = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.";
                return;
            }

            if (HanGPLX.Date <= DateTime.Today)
            {
                ThongBaoLoi = "Hạn GPLX phải lớn hơn ngày hiện tại.";
                return;
            }

            // 3. Kiểm tra trùng TenDangNhap và CCCD trước khi xác nhận
            if (_authService.KiemTraTrungTenDangNhap(user))
            {
                ThongBaoLoi = $"Tên đăng nhập '{user}' đã được sử dụng. Vui lòng chọn tên khác.";
                return;
            }

            if (_authService.KiemTraTrungCCCD(cccd))
            {
                ThongBaoLoi = $"Số CCCD '{cccd}' đã tồn tại trong hệ thống.";
                return;
            }

            // 4. Hộp thoại rà soát lại thông tin lần cuối trước khi ghi DB
            var xacNhan = MessageBox.Show(
                "Vui lòng rà soát lại thông tin đăng ký lần cuối:\n\n" +
                $"• Tên đăng nhập: {user}\n" +
                $"• Họ và tên: {hoTen}\n" +
                $"• Số CCCD: {cccd}\n" +
                $"• Số điện thoại: {sdt}\n" +
                $"• Số GPLX: {(string.IsNullOrEmpty(gplx) ? "(Chưa nhập)" : gplx)} (Hạn: {HanGPLX:dd/MM/yyyy})\n" +
                $"• Địa chỉ: {(string.IsNullOrEmpty(diaChi) ? "(Chưa nhập)" : diaChi)}\n\n" +
                "Bạn xác nhận thông tin trên là chính xác để tạo tài khoản?",
                "Xác nhận đăng ký tài khoản",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (xacNhan != MessageBoxResult.Yes) return;

            var taiKhoanMoi = new TaiKhoan
            {
                TenDangNhap = user,
                MatKhau = MatKhau,
                VaiTro = "KhachHang",
                TrangThaiHoatDong = true,
                NgayTao = DateTime.Now
            };

            var khachMoi = new KhachHang
            {
                HoTen = hoTen,
                CCCD = cccd,
                SoDienThoai = sdt,
                GPLX = gplx,
                HanGPLX = HanGPLX.Date,
                DiaChi = diaChi,
                GhiChu = "Khách hàng đăng ký trực tuyến"
            };

            if (_authService.DangKyKhachHang(taiKhoanMoi, khachMoi, out string thongBao))
            {
                MessageBox.Show(
                    $"{thongBao}\nBạn có thể dùng tài khoản '{user}' để đăng nhập ngay.",
                    "Đăng ký thành công",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                if (parameter is Window currentWindow)
                {
                    currentWindow.DialogResult = true;
                    currentWindow.Close();
                }
            }
            else
            {
                ThongBaoLoi = thongBao;
            }
        }

        private void QuayLaiDangNhap(object? parameter)
        {
            if (parameter is Window currentWindow)
            {
                currentWindow.Close();
            }
        }
    }
}
