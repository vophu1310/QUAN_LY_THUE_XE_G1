using System;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.Views
{
    public partial class CustomerBookingView : UserControl
    {
        public CustomerBookingView()
        {
            InitializeComponent();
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
