using System;
using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Services;
using QUAN_LY_THUE_XE.Views;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly AuthService _authService;
        private string _tenDangNhap = "";
        private string _matKhau = "";
        private string _thongBaoLoi = "";
        private string _loiTenDangNhap = "";
        private string _loiMatKhau = "";
        private bool _ghiNhoDangNhap;

        public string TenDangNhap
        {
            get => _tenDangNhap;
            set
            {
                _tenDangNhap = value;
                OnPropertyChanged();
                if (!string.IsNullOrWhiteSpace(_tenDangNhap)) LoiTenDangNhap = "";
            }
        }

        public string MatKhau
        {
            get => _matKhau;
            set
            {
                _matKhau = value;
                OnPropertyChanged();
                if (!string.IsNullOrWhiteSpace(_matKhau)) LoiMatKhau = "";
            }
        }

        public string LoiTenDangNhap
        {
            get => _loiTenDangNhap;
            set { _loiTenDangNhap = value; OnPropertyChanged(); }
        }

        public string LoiMatKhau
        {
            get => _loiMatKhau;
            set { _loiMatKhau = value; OnPropertyChanged(); }
        }

        public string ThongBaoLoi
        {
            get => _thongBaoLoi;
            set { _thongBaoLoi = value; OnPropertyChanged(); }
        }

        public bool GhiNhoDangNhap
        {
            get => _ghiNhoDangNhap;
            set { _ghiNhoDangNhap = value; OnPropertyChanged(); }
        }

        public ICommand DangNhapCommand { get; }
        public ICommand MoDangKyCommand { get; }

        public LoginViewModel()
        {
            _authService = new AuthService(new AppDbContext());
            DangNhapCommand = new RelayCommand(ThucHienDangNhap);
            MoDangKyCommand = new RelayCommand(MoManHinhDangKy);
        }

        private void MoManHinhDangKy(object? parameter)
        {
            try
            {
                var regWindow = new RegisterWindow();
                if (parameter is Window ownerWindow)
                {
                    regWindow.Owner = ownerWindow;
                }
                regWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "LoginViewModel.MoManHinhDangKy");
                MessageBox.Show("Không thể mở màn hình đăng ký.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ThucHienDangNhap(object? parameter)
        {
            LoiTenDangNhap = "";
            LoiMatKhau = "";
            ThongBaoLoi = "";

            bool coLoi = false;

            if (string.IsNullOrWhiteSpace(TenDangNhap))
            {
                LoiTenDangNhap = "Vui lòng nhập tên đăng nhập!";
                coLoi = true;
            }

            if (string.IsNullOrWhiteSpace(MatKhau))
            {
                LoiMatKhau = "Vui lòng nhập mật khẩu!";
                coLoi = true;
            }
            else if (MatKhau.Length < 6)
            {
                LoiMatKhau = "Mật khẩu phải có ít nhất 6 ký tự!";
                coLoi = true;
            }

            if (coLoi) return;

            try
            {
                using var context = new AppDbContext();
                var auth = new AuthService(context);
                var taiKhoan = auth.KiemTraDangNhap(TenDangNhap, MatKhau, out string thongBao);

                if (taiKhoan != null)
                {
                    UserSession.CurrentTaiKhoan = taiKhoan;
                    UserSession.CurrentKhachHang = taiKhoan.KhachHang;

                    LogService.GhiNhatKy(
                        "DangNhap",
                        "TaiKhoan",
                        $"Tài khoản '{taiKhoan.TenDangNhap}' đăng nhập thành công (Vai trò: {taiKhoan.VaiTro})");

                    Window nextWindow = UserSession.IsKhachHang
                        ? new CustomerWindow()
                        : new MainWindow();
                    Application.Current.MainWindow = nextWindow;

                    nextWindow.Show();

                    if (parameter is Window currentWindow)
                    {
                        currentWindow.Close();
                    }
                }
                else
                {
                    ThongBaoLoi = thongBao;
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "LoginViewModel.ThucHienDangNhap");
                ThongBaoLoi = "Có lỗi khi kết nối CSDL. Vui lòng kiểm tra logs/error.log.";
            }
        }
    }
}
