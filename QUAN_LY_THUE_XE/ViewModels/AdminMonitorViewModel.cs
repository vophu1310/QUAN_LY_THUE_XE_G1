using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// Màn hình Giám sát Hợp đồng & Hóa đơn (chế độ chỉ đọc cho Admin).
    /// </summary>
    public class AdminMonitorViewModel : BaseViewModel
    {
        private List<DonThue> _tatCaHopDong = new();
        private List<HoaDon> _tatCaHoaDon = new();

        public string TieuDe => "Giám sát Hợp đồng & Hóa đơn";
        public string MoTa => "Chế độ chỉ đọc (Read-Only) dành cho Admin theo dõi toàn bộ hợp đồng, doanh thu hóa đơn và phụ phí phát sinh.";

        private int _tabDangChon;
        public int TabDangChon
        {
            get => _tabDangChon;
            set => SetProperty(ref _tabDangChon, value);
        }

        private string _tuKhoa = string.Empty;
        public string TuKhoa
        {
            get => _tuKhoa;
            set
            {
                if (SetProperty(ref _tuKhoa, value))
                    ApDungBoLoc();
            }
        }

        public string[] CacTrangThaiLoc { get; } = { "Tất cả", "ChoDuyet", "ChoCoc", "DaCoc", "DangThue", "HoanThanh", "DaHuy", "HetHan" };

        private string _trangThaiLoc = "Tất cả";
        public string TrangThaiLoc
        {
            get => _trangThaiLoc;
            set
            {
                if (SetProperty(ref _trangThaiLoc, value))
                    ApDungBoLoc();
            }
        }

        public ObservableCollection<DonThue> DanhSachHopDong { get; } = new();
        public ObservableCollection<HoaDon> DanhSachHoaDon { get; } = new();

        public int TongSoHopDong => _tatCaHopDong.Count;
        public int SoDonDangThue => _tatCaHopDong.Count(d => d.TrangThai == "DangThue");
        public int TongSoHoaDon => _tatCaHoaDon.Count;
        public decimal TongDoanhThuHoaDon => _tatCaHoaDon.Sum(h => h.TienThueThucTe + h.TongPhuPhi);

        public ICommand ChonTabCommand { get; }
        public ICommand LamMoiCommand { get; }

        public AdminMonitorViewModel()
        {
            ChonTabCommand = new RelayCommand(p =>
            {
                if (p != null && int.TryParse(p.ToString(), out int idx))
                    TabDangChon = idx;
            });
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());

            LoadDuLieu();
        }

        public void LoadDuLieu()
        {
            try
            {
                using var context = new AppDbContext();
                _tatCaHopDong = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.KhachHang)
                    .Include(d => d.Xe)
                    .OrderByDescending(d => d.NgayTao)
                    .ToList();

                _tatCaHoaDon = context.HoaDons
                    .AsNoTracking()
                    .Include(h => h.DonThue).ThenInclude(d => d.KhachHang)
                    .Include(h => h.DonThue).ThenInclude(d => d.Xe)
                    .OrderByDescending(h => h.NgayThanhToan)
                    .ToList();

                OnPropertyChanged(nameof(TongSoHopDong));
                OnPropertyChanged(nameof(SoDonDangThue));
                OnPropertyChanged(nameof(TongSoHoaDon));
                OnPropertyChanged(nameof(TongDoanhThuHoaDon));

                ApDungBoLoc();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AdminMonitorViewModel.LoadDuLieu");
            }
        }

        private void ApDungBoLoc()
        {
            string kw = (TuKhoa ?? string.Empty).Trim();

            var hdQuery = _tatCaHopDong.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(TrangThaiLoc) && TrangThaiLoc != "Tất cả")
            {
                hdQuery = hdQuery.Where(d => d.TrangThai == TrangThaiLoc);
            }
            if (!string.IsNullOrWhiteSpace(kw))
            {
                hdQuery = hdQuery.Where(d =>
                    d.MaDon.ToString().Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (d.KhachHang?.HoTen?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (d.Xe?.BienSo?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (d.Xe?.TenXe?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            DanhSachHopDong.Clear();
            foreach (var d in hdQuery)
                DanhSachHopDong.Add(d);

            var hoaDonQuery = _tatCaHoaDon.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(kw))
            {
                hoaDonQuery = hoaDonQuery.Where(h =>
                    h.MaHD.ToString().Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    h.MaDon.ToString().Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (h.DonThue?.KhachHang?.HoTen?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (h.DonThue?.Xe?.BienSo?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            DanhSachHoaDon.Clear();
            foreach (var h in hoaDonQuery)
                DanhSachHoaDon.Add(h);
        }
    }
}
