using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using QUAN_LY_THUE_XE.Services;
using QUAN_LY_THUE_XE.ViewModels;

namespace QUAN_LY_THUE_XE.Views
{
    public partial class CustomerBookingView : UserControl
    {
        private DateTime _lastPopupClosedUtc = DateTime.MinValue;

        public CustomerBookingView()
        {
            InitializeComponent();
        }

        private void BtnThongBaoLoc_Click(object sender, RoutedEventArgs e)
        {
            if ((DateTime.UtcNow - _lastPopupClosedUtc).TotalMilliseconds < 220)
                return;

            if (DataContext is CustomerBookingViewModel vm)
            {
                if (!vm.IsPopupKetQuaOpen)
                {
                    popKetQuaLoc.HorizontalOffset = Math.Min(0, btnThongBaoLoc.ActualWidth - 397);
                }
                vm.IsPopupKetQuaOpen = !vm.IsPopupKetQuaOpen;
            }
            else
            {
                if (!popKetQuaLoc.IsOpen)
                {
                    popKetQuaLoc.HorizontalOffset = Math.Min(0, btnThongBaoLoc.ActualWidth - 397);
                }
                popKetQuaLoc.IsOpen = !popKetQuaLoc.IsOpen;
            }
        }

        private void BtnDongPopupKetQua_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is CustomerBookingViewModel vm)
            {
                vm.IsPopupKetQuaOpen = false;
            }
            else
            {
                popKetQuaLoc.IsOpen = false;
            }
        }

        private void PopKetQuaLoc_Closed(object? sender, EventArgs e)
        {
            _lastPopupClosedUtc = DateTime.UtcNow;
        }
    }

    public class BookingSegmentMatchConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            string? current = value as string;
            string? target = parameter as string;
            return string.Equals(current, target, StringComparison.OrdinalIgnoreCase) ? "Active" : "Inactive";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }

    public class BookingCapacityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return VehicleService.RutGonDungTichHienThi(value as string, null);
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
