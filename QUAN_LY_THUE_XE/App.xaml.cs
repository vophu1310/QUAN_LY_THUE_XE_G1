using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Chặn mọi ngoại lệ không kiểm soát trên UI thread & background thread để app không bị crash đột ngột
            DispatcherUnhandledException += App_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

            try
            {
                using var context = new AppDbContext();
                context.Database.EnsureCreated();
                DbInitializer.SeedData(context);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "App.OnStartup");
                MessageBox.Show(
                    $"Không thể khởi tạo hoặc kết nối tới cơ sở dữ liệu SQL Server LocalDB:\n{ex.Message}\n\n" +
                    "Vui lòng kiểm tra dịch vụ (localdb)\\mssqllocaldb và xem chi tiết trong file logs/error.log.",
                    "Lỗi kết nối Cơ sở dữ liệu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            LogService.GhiLoi(e.Exception, "DispatcherUnhandledException");
            MessageBox.Show(
                $"Đã xảy ra lỗi ngoài ý muốn: {e.Exception.Message}\nChi tiết đã được ghi nhận vào logs/error.log.",
                "Thông báo hệ thống",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            e.Handled = true;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                LogService.GhiLoi(ex, "AppDomain.UnhandledException");
            }
        }

        private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            LogService.GhiLoi(e.Exception, "TaskScheduler.UnobservedTaskException");
            e.SetObserved();
        }
    }
}
