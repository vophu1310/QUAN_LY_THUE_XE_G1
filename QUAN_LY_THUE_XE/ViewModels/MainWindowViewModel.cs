using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Services;
using QUAN_LY_THUE_XE.Views;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        private BaseViewModel _currentViewModel = null!;
        public BaseViewModel CurrentViewModel
        {
            get => _currentViewModel;
            set => SetProperty(ref _currentViewModel, value);
        }

        private string _activeMenu = "Rental";
        public string ActiveMenu
        {
            get => _activeMenu;
            set => SetProperty(ref _activeMenu, value);
        }

        // Phân quyền hiển thị Sidebar
        public bool IsAdminView => UserSession.IsAdmin;
        public bool IsStaffView => !UserSession.IsAdmin;

        public string TenNguoiDung => UserSession.CurrentTaiKhoan?.TenDangNhap ?? "nhanvien";
        public string VaiTroHienThi => UserSession.IsAdmin ? "Quản trị viên (Admin)" : "Nhân viên vận hành";

        // Commands cụm Nhân viên
        public ICommand NavRentalCommand { get; }
        public ICommand NavOrderApprovalCommand { get; }
        public ICommand NavHandoverCommand { get; }
        public ICommand NavVehicleCommand { get; }
        public ICommand NavCustomerManageCommand { get; }

        // Commands cụm Admin
        public ICommand NavDashboardCommand { get; }
        public ICommand NavAdminMonitorCommand { get; }
        public ICommand NavAuditLogCommand { get; }

        // Đăng xuất
        public ICommand DangXuatCommand { get; }

        public MainWindowViewModel()
        {
            // Cụm Nhân viên
            NavRentalCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "Rental";
                CurrentViewModel = new RentalViewModel();
            });
            NavOrderApprovalCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "OrderApproval";
                CurrentViewModel = new OrderApprovalViewModel();
            });
            NavHandoverCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "Handover";
                CurrentViewModel = new HandoverViewModel();
            });
            NavVehicleCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "Vehicle";
                CurrentViewModel = new VehicleViewModel();
            });
            NavCustomerManageCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "CustomerManage";
                CurrentViewModel = new CustomerManageViewModel();
            });

            // Cụm Admin
            NavDashboardCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "Dashboard";
                CurrentViewModel = new DashboardViewModel();
            });
            NavAdminMonitorCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "AdminMonitor";
                CurrentViewModel = new AdminMonitorViewModel();
            });
            NavAuditLogCommand = new RelayCommand(_ =>
            {
                ActiveMenu = "AuditLog";
                CurrentViewModel = new AuditLogViewModel();
            });

            DangXuatCommand = new RelayCommand(ThucHienDangXuat);

            // Chọn màn hình mặc định theo vai trò
            if (IsAdminView)
            {
                ActiveMenu = "Dashboard";
                CurrentViewModel = new DashboardViewModel();
            }
            else
            {
                ActiveMenu = "Rental";
                CurrentViewModel = new RentalViewModel();
            }
        }

        private void ThucHienDangXuat(object? parameter)
        {
            LogService.GhiNhatKy("DangXuat", "TaiKhoan", $"Tài khoản '{UserSession.CurrentTaiKhoan?.TenDangNhap}' đăng xuất");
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
