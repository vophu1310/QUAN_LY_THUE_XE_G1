using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace QUAN_LY_THUE_XE.Helpers
{
    public class StatusToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string? status = value?.ToString();

            return status switch
            {
                "SanSang" or "Sẵn sàng" or "HoanThanh" or "Đã hoàn thành" => new SolidColorBrush(Colors.ForestGreen),
                "ChoDuyet" or "ChoCoc" or "Chờ duyệt" => new SolidColorBrush(Colors.Goldenrod),
                "DaCoc" or "Đã đặt" or "Đang được đặt" => new SolidColorBrush(Colors.DodgerBlue),
                "DangThue" or "Đang thuê" or "Đang cho thuê" => new SolidColorBrush(Colors.DarkOrange),
                "BaoTri" or "Đang bảo dưỡng" or "DaHuy" or "HetHan" => new SolidColorBrush(Colors.Crimson),
                "NgungHoatDong" or "Ngưng hoạt động" => new SolidColorBrush(Colors.DimGray),
                _ => new SolidColorBrush(Colors.Gray)
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
