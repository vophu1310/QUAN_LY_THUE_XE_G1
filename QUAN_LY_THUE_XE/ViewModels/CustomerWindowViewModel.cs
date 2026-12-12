using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Services;
using QUAN_LY_THUE_XE.Views;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class CustomerWindowViewModel : BaseViewModel
    {
        private BaseViewModel _currentViewModel = null!;
        public BaseViewModel CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        private string _activeTab = "Booking";
        public string ActiveTab
        {
            get => _activeTab;
            set => SetProperty(ref _activeTab, value);
        }

        public string TenKhachHang => UserSession.CurrentKhachHang?.HoTen
                                      ?? UserSession.CurrentTaiKhoan?.TenDangNhap
                                      ?? "Khách hàng";

        public ICommand NavigateBookingCommand { get; }
        public ICommand NavigateMyOrdersCommand { get; }
        public ICommand NavigateProfileCommand { get; }
        public ICommand DangXuatCommand { get; }

        public CustomerWindowViewModel()
        {
            NavigateBookingCommand = new RelayCommand(_ =>
            {
                ActiveTab = "Booking";
                CurrentViewModel = new CustomerBookingViewModel();
            });

            NavigateMyOrdersCommand = new RelayCommand(_ =>
            {
                ActiveTab = "MyOrders";
                CurrentViewModel = new MyOrdersViewModel();
            });

            NavigateProfileCommand = new RelayCommand(_ =>
            {
                ActiveTab = "Profile";
                CurrentViewModel = new CustomerProfileViewModel();
            });

            DangXuatCommand = new RelayCommand(ThucHienDangXuat);

            // Mặc định mở màn hình Tìm & Đặt xe
            CurrentViewModel = new CustomerBookingViewModel();
        }

        private void ThucHienDangXuat(object? parameter)
        {
            LogService.GhiNhatKy("DangXuat", "TaiKhoan", $"Khách hàng '{UserSession.CurrentTaiKhoan?.TenDangNhap}' đăng xuất");
            UserSession.DangXuat();

            var loginWin = new LoginWindow();
            loginWin.Show();

            if (parameter is Window currentWindow)
            {
                currentWindow.Close();
            }
        }
    }
}
