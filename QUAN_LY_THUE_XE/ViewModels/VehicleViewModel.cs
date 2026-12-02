using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch cho Huy]: ViewModel Quản lý Đội xe (CRUD xe, bảo trì, BR-01).
    /// </summary>
    public class VehicleViewModel : BaseViewModel
    {
        private readonly VehicleService _vehicleService = new();

        public string TieuDe => "Quản lý Phương tiện (Đội xe)";
        public string MoTa => "Phân công cho: Huy • Phát triển CRUD xe (thông số mã lực HP, dung tích, giới hạn km/ngày), chuyển bảo trì và ngưng hoạt động theo quy tắc BR-01.";

        public ObservableCollection<Xe> DanhSachXe { get; } = new();

        public ICommand LamMoiCommand { get; }

        public VehicleViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            LoadDuLieu();
        }

        public void LoadDuLieu()
        {
            try
            {
                DanhSachXe.Clear();
                foreach (var xe in _vehicleService.LayTatCaXe())
                {
                    DanhSachXe.Add(xe);
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.LoadDuLieu");
            }
        }
    }
}
