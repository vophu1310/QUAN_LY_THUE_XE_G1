using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// [Khung sạch Admin]: Xem Nhật ký hoạt động hệ thống (bảng NhatKyHeThong).
    /// </summary>
    public class AuditLogViewModel : BaseViewModel
    {
        public string TieuDe => "Nhật ký Hệ thống (Audit Log)";
        public string MoTa => "Theo dõi lịch sử đăng nhập, đăng xuất và các thao tác tạo/duyệt/sửa/xóa nghiệp vụ từ bảng NhatKyHeThong.";

        public ObservableCollection<NhatKyHeThong> DanhSachNhatKy { get; } = new();

        public AuditLogViewModel()
        {
            try
            {
                using var context = new AppDbContext();
                var logs = context.NhatKyHeThongs
                    .AsNoTracking()
                    .OrderByDescending(l => l.ThoiGian)
                    .Take(100)
                    .ToList();

                foreach (var log in logs)
                    DanhSachNhatKy.Add(log);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "AuditLogViewModel.Ctor");
            }
        }
    }
}
