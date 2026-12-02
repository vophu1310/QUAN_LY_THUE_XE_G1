using System;
using System.IO;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    /// <summary>
    /// Dịch vụ ghi nhật ký hoạt động vào bảng NhatKyHeThong và ghi lỗi chi tiết ra file logs/error.log.
    /// </summary>
    public static class LogService
    {
        private static readonly object _fileLock = new();

        public static string LogFilePath => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs", "error.log");

        /// <summary>
        /// Ghi nhật ký thao tác nghiệp vụ vào bảng NhatKyHeThong (SQL Server).
        /// </summary>
        public static void GhiNhatKy(string hanhDong, string doiTuong, string chiTiet)
        {
            try
            {
                using var context = new AppDbContext();
                var log = new NhatKyHeThong
                {
                    ThoiGian = DateTime.Now,
                    TenDangNhap = UserSession.CurrentTaiKhoan?.TenDangNhap ?? "System",
                    VaiTro = UserSession.CurrentTaiKhoan?.VaiTro ?? "System",
                    HanhDong = hanhDong ?? string.Empty,
                    DoiTuong = doiTuong ?? string.Empty,
                    ChiTiet = chiTiet ?? string.Empty
                };

                context.NhatKyHeThongs.Add(log);
                context.SaveChanges();
            }
            catch (Exception ex)
            {
                GhiLoi(ex, $"LogService.GhiNhatKy({hanhDong}, {doiTuong})");
            }
        }

        /// <summary>
        /// Ghi thông tin ngoại lệ (Exception) vào file logs/error.log, đảm bảo không làm crash ứng dụng.
        /// </summary>
        public static void GhiLoi(Exception ex, string context)
        {
            try
            {
                string? folder = Path.GetDirectoryName(LogFilePath);
                if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }

                string noiDung =
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Context: {context}{Environment.NewLine}" +
                    $"User: {UserSession.CurrentTaiKhoan?.TenDangNhap ?? "Anonymous"} ({UserSession.CurrentTaiKhoan?.VaiTro ?? "None"}){Environment.NewLine}" +
                    $"Message: {ex.Message}{Environment.NewLine}" +
                    $"InnerException: {ex.InnerException?.Message}{Environment.NewLine}" +
                    $"StackTrace: {ex.StackTrace}{Environment.NewLine}" +
                    new string('-', 80) + Environment.NewLine;

                lock (_fileLock)
                {
                    File.AppendAllText(LogFilePath, noiDung);
                }
            }
            catch
            {
                // Tuyệt đối không ném ngoại lệ từ logger ra ngoài
            }
        }
    }
}
