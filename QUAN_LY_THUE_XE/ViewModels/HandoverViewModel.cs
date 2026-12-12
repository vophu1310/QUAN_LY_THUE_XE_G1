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
    /// [Khung sạch Nhân viên]: Biên bản Giao / Nhận xe & Quyết toán cuối.
    /// </summary>
    public class HandoverViewModel : BaseViewModel
    {
        public string TieuDe => "Biên bản Giao / Nhận xe & Quyết toán";
        public string MoTa => "Thu tiền cọc nhận xe (15.000.000đ), ghi chỉ số ODO & mức xăng (%), kiểm tra ngoại thất, tính phụ phí (Vượt Km/Thiếu xăng/Vệ sinh/Hư hỏng/Trễ giờ), xuất hóa đơn & PDF.";

        public ObservableCollection<BienBanGiaoNhan> DanhSachBienBan { get; } = new();

        public HandoverViewModel()
        {
            try
            {
                using var context = new AppDbContext();
                var list = context.BienBanGiaoNhans
                    .AsNoTracking()
                    .Include(b => b.DonThue)
                    .OrderByDescending(b => b.ThoiGian)
                    .ToList();

                foreach (var item in list)
                    DanhSachBienBan.Add(item);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "HandoverViewModel.Ctor");
            }
        }
    }
}
