using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch cho Hoàng]: ViewModel Quản lý Khách hàng (CRUD khách, validation 2 lớp, lịch sử thuê).
    /// </summary>
    public class CustomerManageViewModel : BaseViewModel
    {
        private readonly CustomerService _customerService = new();

        public string TieuDe => "Quản lý Khách hàng";
        public string MoTa => "Phân công cho: Hoàng • Phát triển CRUD khách hàng qua AddCustomerDialog, tìm kiếm theo CCCD/SĐT, validation 2 lớp và xem lịch sử đơn thuê.";

        public ObservableCollection<KhachHang> DanhSachKhachHang { get; } = new();

        public ICommand LamMoiCommand { get; }

        public CustomerManageViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            LoadDuLieu();
        }

        public void LoadDuLieu()
        {
            try
            {
                DanhSachKhachHang.Clear();
                foreach (var kh in _customerService.LayTatCaKhachHang())
                {
                    DanhSachKhachHang.Add(kh);
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerManageViewModel.LoadDuLieu");
            }
        }
    }
}
