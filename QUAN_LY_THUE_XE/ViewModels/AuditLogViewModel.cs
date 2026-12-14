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
    /// Màn hình Xem Nhật ký hoạt động hệ thống (bảng NhatKyHeThong) cho Admin.
    /// </summary>
    public class AuditLogViewModel : BaseViewModel
    {
        private List<NhatKyHeThong> _tatCaNhatKy = new();

        public string TieuDe => "Nhật ký Hệ thống (Audit Log)";
        public string MoTa => "Theo dõi toàn bộ lịch sử đăng nhập, đăng xuất và các thao tác tạo/duyệt/giao/nhận xe từ bảng NhatKyHeThong.";

        public ObservableCollection<NhatKyHeThong> DanhSachNhatKy { get; } = new();

        public string[] CacVaiTroLoc { get; } = { "Tất cả", "Admin", "NhanVien", "KhachHang", "System" };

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

        private string _vaiTroLoc = "Tất cả";
        public string VaiTroLoc
        {
            get => _vaiTroLoc;
            set
            {
                if (SetProperty(ref _vaiTroLoc, value))
                    ApDungBoLoc();
            }
        }

        public ICommand LamMoiCommand { get; }

        public AuditLogViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            LoadDuLieu();
        }

        public void LoadDuLieu()
        {
            try
            {
                using var context = new AppDbContext();
                _tatCaNhatKy = context.NhatKyHeThongs
                    .AsNoTracking()
                    .OrderByDescending(l => l.ThoiGian)
                    .Take(300)
                    .ToList();

                ApDungBoLoc();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AuditLogViewModel.LoadDuLieu");
            }
        }

        private void ApDungBoLoc()
        {
            string kw = (TuKhoa ?? string.Empty).Trim();
            var query = _tatCaNhatKy.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(VaiTroLoc) && VaiTroLoc != "Tất cả")
            {
                query = query.Where(l => string.Equals(l.VaiTro, VaiTroLoc, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(kw))
            {
                query = query.Where(l =>
                    (l.TenDangNhap?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (l.HanhDong?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (l.DoiTuong?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (l.ChiTiet?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false));
            }

            DanhSachNhatKy.Clear();
            foreach (var log in query)
                DanhSachNhatKy.Add(log);
        }
    }
}
