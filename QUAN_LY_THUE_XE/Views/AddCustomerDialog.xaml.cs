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
            // Validation lớp 1.1: Kiểm tra các trường bắt buộc không được để trống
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

            // Validation lớp 1.2: CCCD phải đúng 12 chữ số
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

            // Validation lớp 1.3: Số điện thoại phải đúng 10 chữ số và bắt đầu bằng '0'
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

            // Validation lớp 1.4: Số GPLX phải đúng 12 chữ số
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

            // Validation lớp 1.5: Hạn GPLX bắt buộc phải lớn hơn ngày hiện tại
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

            // Lưu tạm dữ liệu đã chuẩn hóa để hiển thị xác nhận trước (chưa ghi đè KhachHangMoi)
            string hoTen = tbHoTen.Text.Trim();
            DateTime hanGPLX = dpHanGPLX.SelectedDate.Value.Date;
            string diaChi = tbDiaChi.Text.Trim();
            string ghiChu = StripStatusTag(tbGhiChu.Text);
            string trangThaiHienThi = "Bình thường";

            // Khi đang sửa khách hàng: lấy tên trạng thái đang chọn và gắn tag vào đầu GhiChu
            if (_isEditMode && pnlTrangThai.Visibility == Visibility.Visible)
            {
                trangThaiHienThi = (cbTrangThai.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "Bình thường";
                ghiChu = ApplyStatusTag(ghiChu, cbTrangThai.SelectedIndex, hanGPLX);
            }

            // Validation lớp 2: Rà soát lại toàn bộ thông tin trước khi lưu DB
            string tomTat =
                $"Vui lòng rà soát lại thông tin khách hàng trước khi lưu:\n\n" +
                $"• Mã KH: {tbMaKH.Text}\n" +
                $"• Họ tên: {hoTen}\n" +
                $"• SĐT: {sdt}\n" +
                $"• CCCD: {cccd}\n" +
                $"• Số GPLX: {gplx}\n" +
                $"• Hạn GPLX: {hanGPLX:dd/MM/yyyy}\n" +
                $"• Địa chỉ: {(string.IsNullOrWhiteSpace(diaChi) ? "(Trống)" : diaChi)}\n" +
                $"• Trạng thái: {trangThaiHienThi}\n" +
                $"• Ghi chú: {(string.IsNullOrWhiteSpace(ghiChu) ? "(Trống)" : ghiChu)}";

            var confirm = MessageBox.Show(
                tomTat,
                _isEditMode ? "Xác nhận cập nhật khách hàng" : "Xác nhận thêm khách hàng",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            // Nếu người dùng chọn No: ghi log hủy và giữ nguyên dữ liệu cũ để chỉnh lại
            if (confirm != MessageBoxResult.Yes)
            {
                LogService.GhiNhatKy(
                    "HuyXacNhanKhachHang",
                    tbMaKH.Text,
                    $"Người dùng hủy xác nhận lưu thông tin khách hàng '{hoTen}'");
                return;
            }

            // Chỉ khi người dùng chọn Yes mới cập nhật vào KhachHangMoi và trả DialogResult = true
            KhachHangMoi.HoTen = hoTen;
            KhachHangMoi.SoDienThoai = sdt;
            KhachHangMoi.CCCD = cccd;
            KhachHangMoi.GPLX = gplx;
            KhachHangMoi.HanGPLX = hanGPLX;
            KhachHangMoi.DiaChi = diaChi;
            KhachHangMoi.GhiChu = ghiChu;

            LogService.GhiNhatKy(
                _isEditMode ? "XacNhanSuaKhachHang" : "XacNhanThemKhachHang",
                tbMaKH.Text,
                $"Người dùng xác nhận lưu khách hàng '{hoTen}' (CCCD: {cccd}, Trạng thái: {trangThaiHienThi})");

            DialogResult = true;
            Close();
        }

        // Bỏ tiền tố trạng thái (nếu có) ở đầu GhiChu để nhân viên sửa nội dung ghi chú sạch sẽ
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

        // Xác định chỉ số ComboBox trạng thái (0: Bình thường/An toàn, 1: Cảnh báo, 2: Blacklist) từ dữ liệu khách hàng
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

        // Gắn nhãn trạng thái vào đầu GhiChu để lưu xuống DB và đồng bộ với bộ lọc danh sách khách hàng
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
