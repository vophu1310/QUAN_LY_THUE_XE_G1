using System;
using System.Linq;
using System.Windows;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.Views
{
    /// <summary>
    /// Popup Thêm mới & Chỉnh sửa thông tin khách hàng.
    /// [Khung sạch dùng chung cho RentalViewModel và CustomerManageViewModel của bạn Hoàng].
    /// </summary>
    public partial class AddCustomerDialog : Window
    {
        private static readonly string[] StatusTags = { "[An toàn]", "[Cảnh báo]", "[Blacklist]" };
        private readonly bool _isEditMode;

        public KhachHang KhachHangMoi { get; private set; }

        public AddCustomerDialog(KhachHang khachHangMoi, bool isEditMode = false)
        {
            InitializeComponent();
            KhachHangMoi = khachHangMoi;
            _isEditMode = isEditMode;

            int maKhHienThi = khachHangMoi.MaKH > 0
                ? khachHangMoi.MaKH
                : new CustomerService().LayMaKhachHangTiepTheo();
            tbMaKH.Text = $"KH{maKhHienThi:D3}";
            dpHanGPLX.SelectedDate = khachHangMoi.HanGPLX > DateTime.MinValue
                ? khachHangMoi.HanGPLX
                : DateTime.Today.AddYears(5);

            if (isEditMode)
            {
                Title = "Chỉnh sửa khách hàng";
                txtTieuDe.Text = "Chỉnh sửa khách hàng";
                txtMoTa.Text = "Cập nhật thông tin khách hàng đã chọn";
                btnLuu.Content = "✓ Lưu thay đổi";

                tbHoTen.Text = khachHangMoi.HoTen;
                tbSoDienThoai.Text = khachHangMoi.SoDienThoai;
                tbCCCD.Text = khachHangMoi.CCCD;
                tbGPLX.Text = khachHangMoi.GPLX;
                tbDiaChi.Text = khachHangMoi.DiaChi;
                tbGhiChu.Text = StripStatusTag(khachHangMoi.GhiChu);

                if (!UserSession.IsKhachHang)
                {
                    pnlTrangThai.Visibility = Visibility.Visible;
                    cbTrangThai.SelectedIndex = DetectStatusIndex(khachHangMoi);
                }
            }
            else
            {
                Title = "Thêm khách hàng mới";
                txtTieuDe.Text = "Thêm khách hàng mới";
                txtMoTa.Text = "Nhập thông tin khách hàng để lưu vào hệ thống";
                btnLuu.Content = "+ Thêm khách hàng";
            }
        }

        private void BtnLuu_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tbHoTen.Text)
                || string.IsNullOrWhiteSpace(tbSoDienThoai.Text)
                || string.IsNullOrWhiteSpace(tbCCCD.Text)
                || string.IsNullOrWhiteSpace(tbGPLX.Text))
            {
                MessageBox.Show(
                    "Vui lòng nhập đầy đủ Họ tên, Số điện thoại, CCCD và Số GPLX.",
                    "Thiếu thông tin bắt buộc",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string cccd = tbCCCD.Text.Trim();
            if (cccd.Length != 12 || !cccd.All(char.IsDigit))
            {
                MessageBox.Show(
                    "CCCD phải gồm đúng 12 chữ số.",
                    "CCCD không hợp lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string sdt = tbSoDienThoai.Text.Trim();
            if (sdt.Length != 10 || !sdt.All(char.IsDigit) || sdt[0] != '0')
            {
                MessageBox.Show(
                    "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0.",
                    "SĐT không hợp lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            string gplx = tbGPLX.Text.Trim();
            if (gplx.Length != 12 || !gplx.All(char.IsDigit))
            {
                MessageBox.Show(
                    "Số GPLX phải gồm đúng 12 chữ số.",
                    "Số GPLX không hợp lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (dpHanGPLX.SelectedDate == null || dpHanGPLX.SelectedDate.Value.Date <= DateTime.Today)
            {
                LogService.GhiNhatKy(
                    "ValidateKhachHang",
                    tbMaKH.Text,
                    $"Hạn GPLX không hợp lệ: {dpHanGPLX.SelectedDate?.ToString("dd/MM/yyyy") ?? "trống"}");
                MessageBox.Show(
                    "Hạn GPLX phải lớn hơn ngày hiện tại.",
                    "Hạn GPLX không hợp lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            KhachHangMoi.HoTen = tbHoTen.Text.Trim();
            KhachHangMoi.SoDienThoai = sdt;
            KhachHangMoi.CCCD = cccd;
            KhachHangMoi.GPLX = gplx;
            KhachHangMoi.HanGPLX = dpHanGPLX.SelectedDate.Value.Date;
            KhachHangMoi.DiaChi = tbDiaChi.Text.Trim();

            string ghiChu = StripStatusTag(tbGhiChu.Text);
            if (_isEditMode && pnlTrangThai.Visibility == Visibility.Visible)
            {
                ghiChu = ApplyStatusTag(ghiChu, cbTrangThai.SelectedIndex, KhachHangMoi.HanGPLX);
            }
            KhachHangMoi.GhiChu = ghiChu;

            DialogResult = true;
            Close();
        }

        private static string StripStatusTag(string? ghiChu)
        {
            string text = (ghiChu ?? string.Empty).Trim();
            foreach (var tag in StatusTags)
            {
                if (text.StartsWith(tag, StringComparison.OrdinalIgnoreCase))
                {
                    return text.Substring(tag.Length).Trim();
                }
            }
            return text;
        }

        private static int DetectStatusIndex(KhachHang kh)
        {
            string note = (kh.GhiChu ?? string.Empty).Trim();
            if (note.StartsWith("[An toàn]", StringComparison.OrdinalIgnoreCase))
                return 0;
            if (note.StartsWith("[Cảnh báo]", StringComparison.OrdinalIgnoreCase))
                return 1;
            if (note.StartsWith("[Blacklist]", StringComparison.OrdinalIgnoreCase))
                return 2;

            if (note.Contains("blacklist", StringComparison.OrdinalIgnoreCase) ||
                note.Contains("cấm", StringComparison.OrdinalIgnoreCase))
                return 2;

            if (kh.HanGPLX.Date < DateTime.Today ||
                note.Contains("cảnh báo", StringComparison.OrdinalIgnoreCase) ||
                note.Contains("nợ xấu", StringComparison.OrdinalIgnoreCase) ||
                note.Contains("vi phạm", StringComparison.OrdinalIgnoreCase))
                return 1;

            return 0;
        }

        private static string ApplyStatusTag(string ghiChu, int statusIndex, DateTime hanGPLX)
        {
            switch (statusIndex)
            {
                case 2:
                    return string.IsNullOrEmpty(ghiChu) ? "[Blacklist]" : $"[Blacklist] {ghiChu}";
                case 1:
                    return string.IsNullOrEmpty(ghiChu) ? "[Cảnh báo]" : $"[Cảnh báo] {ghiChu}";
                default:
                    bool hasStatusKeyword =
                        hanGPLX.Date < DateTime.Today ||
                        ghiChu.Contains("blacklist", StringComparison.OrdinalIgnoreCase) ||
                        ghiChu.Contains("cấm", StringComparison.OrdinalIgnoreCase) ||
                        ghiChu.Contains("cảnh báo", StringComparison.OrdinalIgnoreCase) ||
                        ghiChu.Contains("nợ xấu", StringComparison.OrdinalIgnoreCase) ||
                        ghiChu.Contains("vi phạm", StringComparison.OrdinalIgnoreCase);

                    if (!hasStatusKeyword)
                        return ghiChu;

                    return string.IsNullOrEmpty(ghiChu) ? "[An toàn]" : $"[An toàn] {ghiChu}";
            }
        }

        private void BtnHuy_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
