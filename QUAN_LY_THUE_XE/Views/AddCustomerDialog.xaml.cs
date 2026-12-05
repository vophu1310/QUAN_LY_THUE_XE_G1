using System;
using System.Linq;
using System.Windows;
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
        public KhachHang KhachHangMoi { get; private set; }

        public AddCustomerDialog(KhachHang khachHangMoi, bool isEditMode = false)
        {
            InitializeComponent();
            KhachHangMoi = khachHangMoi;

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
                tbGhiChu.Text = khachHangMoi.GhiChu;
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

            KhachHangMoi.HoTen = tbHoTen.Text.Trim();
            KhachHangMoi.SoDienThoai = sdt;
            KhachHangMoi.CCCD = cccd;
            KhachHangMoi.GPLX = gplx;
            KhachHangMoi.HanGPLX = dpHanGPLX.SelectedDate ?? DateTime.Today.AddYears(5);
            KhachHangMoi.DiaChi = tbDiaChi.Text.Trim();
            KhachHangMoi.GhiChu = tbGhiChu.Text.Trim();

            DialogResult = true;
            Close();
        }

        private void BtnHuy_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
