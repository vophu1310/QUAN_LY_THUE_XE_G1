using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.Views
{
    /// <summary>
    /// Attached property cung cấp chữ mờ gợi ý ("Ví dụ: ...") bên trong TextBox khi ô đang trống.
    /// </summary>
    public static class InputPlaceholder
    {
        public static readonly DependencyProperty TextProperty =
            DependencyProperty.RegisterAttached(
                "Text",
                typeof(string),
                typeof(InputPlaceholder),
                new PropertyMetadata(string.Empty));

        public static string GetText(DependencyObject obj) => (string)obj.GetValue(TextProperty);
        public static void SetText(DependencyObject obj, string value) => obj.SetValue(TextProperty, value);
    }

    public enum VehicleDialogMode
    {
        Add,
        Edit,
        Detail
    }

    public partial class VehicleDialog : Window
    {
        private static readonly Regex RegexSoNguyen = new(@"^\d+$", RegexOptions.Compiled);
        private static readonly Regex RegexSoCoPhanCach = new(@"^(?:\d+|\d{1,3}(?:[.,]\d{3})+)$", RegexOptions.Compiled);

        private static readonly Brush NormalBorderBrush = new SolidColorBrush(Color.FromRgb(203, 213, 225));
        private static readonly Brush ErrorBorderBrush = new SolidColorBrush(Color.FromRgb(220, 38, 38));
        private static readonly Brush ErrorBgBrush = new SolidColorBrush(Color.FromRgb(254, 242, 242));

        private readonly VehicleDialogMode _mode;
        private readonly Xe? _xeGoc;
        private readonly string? _lichRanhText;
        private readonly VehicleService _vehicleService = new();
        private bool _dangKhoiTao = true;
        private string? _lastPreviewPath;

        public Xe? KetQuaXe { get; private set; }
        public bool YeuCauChuyenSangSua { get; private set; }

        public VehicleDialog(Xe? xe, string? lichRanhText, VehicleDialogMode mode)
        {
            InitializeComponent();
            _xeGoc = xe;
            _lichRanhText = lichRanhText;
            _mode = mode;

            KhoiTaoGiaoDien();
            _dangKhoiTao = false;
        }

        private void KhoiTaoGiaoDien()
        {
            if (_mode == VehicleDialogMode.Add)
            {
                Title = "Thêm phương tiện mới";
                txtTieuDe.Text = "Thêm phương tiện mới";
                txtMoTa.Text = "Nhập thông số kỹ thuật (biển số, phân khúc, mã lực HP, giới hạn km/ngày) và giá thuê";
                btnLuu.Content = "✓ Lưu xe mới";

                cbPhanKhuc.SelectedIndex = 0;
                cbHopSo.Text = "Tự động";
                cbNhienLieu.SelectedIndex = 0;
                cbTrangThai.SelectedIndex = 0;
                CapNhatNhanDungTichTheoNhienLieu();
                return;
            }

            if (_xeGoc == null) return;

            tbBienSo.Text = _xeGoc.BienSo;
            cbHangXe.Text = _xeGoc.HangXe;
            ChonComboBoxTheoNoiDung(cbPhanKhuc, _xeGoc.PhanKhuc);
            tbTenXe.Text = _xeGoc.TenXe;
            tbNamSanXuat.Text = _xeGoc.NamSanXuat.ToString();
            tbSoChoNgoi.Text = _xeGoc.SoChoNgoi.ToString();
            tbSoKm.Text = _xeGoc.SoKmHienTai.ToString();
            tbMaLuc.Text = _xeGoc.MaLuc.ToString();
            tbDungTich.Text = VehicleService.RutGonDungTichHienThi(_xeGoc.DungTichDongCo, _xeGoc.LoaiNhienLieu);
            tbGioiHanKm.Text = _xeGoc.GioiHanKmNgay.ToString();
            cbHopSo.Text = _xeGoc.HopSo ?? "Tự động";
            ChonComboBoxTheoNoiDung(cbNhienLieu, _xeGoc.LoaiNhienLieu);
            CapNhatNhanDungTichTheoNhienLieu();
            tbGiaThueNgay.Text = _xeGoc.GiaThueNgay.ToString("0", CultureInfo.InvariantCulture);
            tbHinhAnh.Text = _xeGoc.HinhAnh ?? string.Empty;

            ChonTrangThaiTheoMa(_xeGoc.TrangThaiVatLy);
            _ = CapNhatAnhXemTruocAsync(_xeGoc.HinhAnh);

            if (!string.IsNullOrWhiteSpace(_lichRanhText))
            {
                pnlLichRanh.Visibility = Visibility.Visible;
                txtLichRanhChiTiet.Text = _lichRanhText;
            }

            if (_mode == VehicleDialogMode.Edit)
            {
                Title = $"Chỉnh sửa xe - {_xeGoc.BienSo}";
                txtTieuDe.Text = "Chỉnh sửa thông tin phương tiện";
                txtMoTa.Text = $"Cập nhật thông số kỹ thuật cho xe {_xeGoc.TenXe} ({_xeGoc.BienSo})";
                btnLuu.Content = "✓ Lưu thay đổi";

                if (_xeGoc.TrangThaiVatLy == VehicleService.TrangThaiDangThue)
                {
                    cbTrangThai.IsEnabled = false;
                    txtTrangThaiNote.Visibility = Visibility.Visible;
                }
            }
            else if (_mode == VehicleDialogMode.Detail)
            {
                Title = $"Chi tiết xe - {_xeGoc.BienSo}";
                txtTieuDe.Text = _xeGoc.TenXe;
                txtMoTa.Text = $"Mã xe: XE{_xeGoc.MaXe:D3} · Biển số: {_xeGoc.BienSo} · Phân khúc: {_xeGoc.PhanKhuc} · {VehicleService.LayTenTrangThaiHienThi(_xeGoc.TrangThaiVatLy)}";

                tbBienSo.IsReadOnly = true;
                cbHangXe.IsEnabled = false;
                cbPhanKhuc.IsEnabled = false;
                tbTenXe.IsReadOnly = true;
                tbNamSanXuat.IsReadOnly = true;
                tbSoChoNgoi.IsReadOnly = true;
                tbSoKm.IsReadOnly = true;
                tbMaLuc.IsReadOnly = true;
                tbDungTich.IsReadOnly = true;
                tbGioiHanKm.IsReadOnly = true;
                cbHopSo.IsEnabled = false;
                cbNhienLieu.IsEnabled = false;
                tbGiaThueNgay.IsReadOnly = true;
                cbTrangThai.IsEnabled = false;
                tbHinhAnh.IsReadOnly = true;
                btnChonAnh.Visibility = Visibility.Collapsed;

                btnHuy.Content = "Đóng";
                btnLuu.Content = "✎ Chỉnh sửa xe";
            }
        }

        // ============================================================
        // HỖ TRỢ HIỂN THỊ LỖI VIỀN ĐỎ & DÒNG HƯỚNG DẪN NGAY DƯỚI Ô
        // ============================================================

        private static void DatLoiO(TextBox tb, TextBlock errText, string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                tb.Tag = null;
                errText.Text = string.Empty;
                errText.Visibility = Visibility.Collapsed;
            }
            else
            {
                tb.Tag = "Error";
                errText.Text = message;
                errText.Visibility = Visibility.Visible;
            }
        }

        private void DatLoiHangXe(string? message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                bdHangXe.BorderBrush = NormalBorderBrush;
                bdHangXe.BorderThickness = new Thickness(1);
                bdHangXe.Background = Brushes.White;
                errHangXe.Text = string.Empty;
                errHangXe.Visibility = Visibility.Collapsed;
            }
            else
            {
                bdHangXe.BorderBrush = ErrorBorderBrush;
                bdHangXe.BorderThickness = new Thickness(1.5);
                bdHangXe.Background = ErrorBgBrush;
                errHangXe.Text = message;
                errHangXe.Visibility = Visibility.Visible;
            }
        }

        // ============================================================
        // CÁC HÀM VALIDATE RIÊNG TỪNG Ô
        // - Khi rời ô (LostFocus): nếu ô đang trống (chưa nhập gì) -> để bình thường, không báo lỗi.
        // - Chỉ báo lỗi khi người dùng đã nhập thiếu / sai rồi rời ô, hoặc khi bấm Lưu.
        // ============================================================

        private bool ValidateBienSo(bool checkDuplicate = true, bool batBuocNhap = false)
        {
            string raw = (tbBienSo.Text ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbBienSo, errBienSo, null);
                    return true;
                }

                DatLoiO(tbBienSo, errBienSo, "Nhập sai định dạng, vui lòng nhập lại, ví dụ: 71AH-036.11.");
                return false;
            }

            if (!VehicleService.BienSoHopLe(raw))
            {
                DatLoiO(tbBienSo, errBienSo, "Nhập sai định dạng, vui lòng nhập lại, ví dụ: 71AH-036.11.");
                return false;
            }

            if (checkDuplicate && _vehicleService.KiemTraTrungBienSo(raw, _xeGoc?.MaXe))
            {
                DatLoiO(tbBienSo, errBienSo, $"Biển số '{raw}' đã tồn tại, vui lòng nhập lại.");
                return false;
            }

            DatLoiO(tbBienSo, errBienSo, null);
            return true;
        }

        private bool ValidateHangXe(bool batBuocNhap = false)
        {
            string raw = (cbHangXe.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiHangXe(null);
                    return true;
                }

                DatLoiHangXe("Nhập sai định dạng, vui lòng nhập lại, ví dụ: Toyota.");
                return false;
            }

            if (raw.Length < 2)
            {
                DatLoiHangXe("Nhập sai định dạng, vui lòng nhập lại, ví dụ: Toyota.");
                return false;
            }

            DatLoiHangXe(null);
            return true;
        }

        private bool ValidateTenXe(bool batBuocNhap = false)
        {
            string ten = (tbTenXe.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(ten))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbTenXe, errTenXe, null);
                    return true;
                }

                DatLoiO(tbTenXe, errTenXe, "Nhập sai định dạng, vui lòng nhập lại, ví dụ: Toyota Vios 1.5G.");
                return false;
            }

            if (ten.Length < 2)
            {
                DatLoiO(tbTenXe, errTenXe, "Nhập sai định dạng, vui lòng nhập lại, ví dụ: Toyota Vios 1.5G.");
                return false;
            }

            DatLoiO(tbTenXe, errTenXe, null);
            return true;
        }

        private bool ValidateNamSanXuat(out int namSanXuat, bool batBuocNhap = false)
        {
            namSanXuat = 0;
            int maxYear = DateTime.Now.Year + 1;
            string raw = (tbNamSanXuat.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbNamSanXuat, errNamSanXuat, null);
                    return true;
                }

                DatLoiO(tbNamSanXuat, errNamSanXuat, $"Năm sản xuất phải lớn hơn 0 (từ 1990 đến {maxYear}), vui lòng nhập lại, ví dụ: 2024.");
                return false;
            }

            if (raw.Contains('-'))
            {
                DatLoiO(tbNamSanXuat, errNamSanXuat, "Năm sản xuất không được là số âm, vui lòng nhập lại, ví dụ: 2024.");
                return false;
            }

            if (!RegexSoNguyen.IsMatch(raw) || !int.TryParse(raw, out namSanXuat) || namSanXuat < 1990 || namSanXuat > maxYear)
            {
                DatLoiO(tbNamSanXuat, errNamSanXuat, $"Năm sản xuất phải lớn hơn 0 (từ 1990 đến {maxYear}), vui lòng nhập lại, ví dụ: 2024.");
                return false;
            }

            DatLoiO(tbNamSanXuat, errNamSanXuat, null);
            return true;
        }

        private bool ValidateSoChoNgoi(out int soChoNgoi, bool batBuocNhap = false)
        {
            soChoNgoi = 0;
            string raw = (tbSoChoNgoi.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbSoChoNgoi, errSoChoNgoi, null);
                    return true;
                }

                DatLoiO(tbSoChoNgoi, errSoChoNgoi, "Số chỗ ngồi phải lớn hơn 0 (từ 2 đến 50 chỗ), vui lòng nhập lại, ví dụ: 5.");
                return false;
            }

            if (raw.Contains('-'))
            {
                DatLoiO(tbSoChoNgoi, errSoChoNgoi, "Số chỗ ngồi không được là số âm, vui lòng nhập lại, ví dụ: 5.");
                return false;
            }

            if (!RegexSoNguyen.IsMatch(raw) || !int.TryParse(raw, out soChoNgoi) || soChoNgoi < 2 || soChoNgoi > 50)
            {
                DatLoiO(tbSoChoNgoi, errSoChoNgoi, "Số chỗ ngồi phải lớn hơn 0 (từ 2 đến 50 chỗ), vui lòng nhập lại, ví dụ: 5.");
                return false;
            }

            DatLoiO(tbSoChoNgoi, errSoChoNgoi, null);
            return true;
        }

        private bool ValidateSoKm(out int soKm)
        {
            soKm = 0;
            string raw = (tbSoKm.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw))
            {
                DatLoiO(tbSoKm, errSoKm, null);
                return true;
            }

            if (raw.Contains('-'))
            {
                DatLoiO(tbSoKm, errSoKm, "Số km không được là số âm, vui lòng nhập lại, ví dụ: 15000.");
                return false;
            }

            if (!RegexSoCoPhanCach.IsMatch(raw))
            {
                DatLoiO(tbSoKm, errSoKm, "Số km phải là số không âm, vui lòng nhập lại, ví dụ: 15000.");
                return false;
            }

            string clean = raw.Replace(",", "").Replace(".", "");
            if (!int.TryParse(clean, out soKm) || soKm < 0)
            {
                DatLoiO(tbSoKm, errSoKm, "Số km không được là số âm, vui lòng nhập lại, ví dụ: 15000.");
                return false;
            }

            DatLoiO(tbSoKm, errSoKm, null);
            return true;
        }

        private bool ValidateMaLuc(out int maLuc, bool batBuocNhap = false)
        {
            maLuc = 0;
            string raw = (tbMaLuc.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbMaLuc, errMaLuc, null);
                    return true;
                }

                DatLoiO(tbMaLuc, errMaLuc, "Mã lực phải lớn hơn 0 (từ 30 đến 2000 HP), vui lòng nhập lại, ví dụ: 156.");
                return false;
            }

            if (raw.Contains('-'))
            {
                DatLoiO(tbMaLuc, errMaLuc, "Mã lực không được là số âm, vui lòng nhập lại, ví dụ: 156.");
                return false;
            }

            if (!RegexSoNguyen.IsMatch(raw) || !int.TryParse(raw, out maLuc) || maLuc < 30 || maLuc > 2000)
            {
                DatLoiO(tbMaLuc, errMaLuc, "Mã lực phải lớn hơn 0 (từ 30 đến 2000 HP), vui lòng nhập lại, ví dụ: 156.");
                return false;
            }

            DatLoiO(tbMaLuc, errMaLuc, null);
            return true;
        }

        private string LayLoaiNhienLieuDangChon()
        {
            return (cbNhienLieu.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Xăng";
        }

        private void CapNhatNhanDungTichTheoNhienLieu()
        {
            bool laDien = VehicleService.LaXeDien(LayLoaiNhienLieuDangChon());
            lblDungTich.Text = laDien ? "Dung tích pin (kWh)" : "Dung tích động cơ (L)";
            InputPlaceholder.SetText(tbDungTich, laDien ? "Ví dụ: 59.6 kWh" : "Ví dụ: 1.5L");
            tbDungTich.ToolTip = laDien
                ? "Chỉ nhập số kWh của pin (Ví dụ: 59.6 kWh)"
                : "Chỉ nhập số lít động cơ (Ví dụ: 1.5L)";
        }

        private bool ValidateDungTich(out string dungTichChuan, bool tuDongDinhDang = false)
        {
            dungTichChuan = string.Empty;
            if (string.IsNullOrWhiteSpace(tbDungTich.Text))
            {
                DatLoiO(tbDungTich, errDungTich, null);
                return true;
            }

            string loaiNhienLieu = LayLoaiNhienLieuDangChon();
            if (!VehicleService.ThuChuanHoaDungTich(tbDungTich.Text, loaiNhienLieu, out dungTichChuan, out string loi))
            {
                DatLoiO(tbDungTich, errDungTich, loi);
                return false;
            }

            if (tuDongDinhDang && !string.IsNullOrEmpty(dungTichChuan) && tbDungTich.Text != dungTichChuan)
            {
                tbDungTich.Text = dungTichChuan;
            }

            DatLoiO(tbDungTich, errDungTich, null);
            return true;
        }

        private bool ValidateGioiHanKm(out int gioiHanKm, bool batBuocNhap = false)
        {
            gioiHanKm = 0;
            string raw = (tbGioiHanKm.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbGioiHanKm, errGioiHanKm, null);
                    return true;
                }

                DatLoiO(tbGioiHanKm, errGioiHanKm, "Giới hạn km/ngày phải lớn hơn 0 (từ 50 đến 2000 km), vui lòng nhập lại, ví dụ: 300.");
                return false;
            }

            if (raw.Contains('-'))
            {
                DatLoiO(tbGioiHanKm, errGioiHanKm, "Giới hạn km/ngày không được là số âm, vui lòng nhập lại, ví dụ: 300.");
                return false;
            }

            if (!RegexSoNguyen.IsMatch(raw) || !int.TryParse(raw, out gioiHanKm) || gioiHanKm < 50 || gioiHanKm > 2000)
            {
                DatLoiO(tbGioiHanKm, errGioiHanKm, "Giới hạn km/ngày phải lớn hơn 0 (từ 50 đến 2000 km), vui lòng nhập lại, ví dụ: 300.");
                return false;
            }

            DatLoiO(tbGioiHanKm, errGioiHanKm, null);
            return true;
        }

        private bool ValidateGiaThueNgay(out decimal giaThueNgay, bool batBuocNhap = false)
        {
            giaThueNgay = 0;
            string raw = (tbGiaThueNgay.Text ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (!batBuocNhap)
                {
                    DatLoiO(tbGiaThueNgay, errGiaThueNgay, null);
                    return true;
                }

                DatLoiO(tbGiaThueNgay, errGiaThueNgay, "Giá thuê phải lớn hơn 0 (tối thiểu 50.000đ), vui lòng nhập lại, ví dụ: 1200000.");
                return false;
            }

            if (raw.Contains('-'))
            {
                DatLoiO(tbGiaThueNgay, errGiaThueNgay, "Giá thuê không được là số âm, vui lòng nhập lại, ví dụ: 1200000.");
                return false;
            }

            if (!RegexSoCoPhanCach.IsMatch(raw))
            {
                DatLoiO(tbGiaThueNgay, errGiaThueNgay, "Giá thuê phải lớn hơn 0 (chỉ nhập số VNĐ), vui lòng nhập lại, ví dụ: 1200000.");
                return false;
            }

            string clean = raw.Replace(",", "").Replace(".", "");
            if (!decimal.TryParse(clean, NumberStyles.Integer, CultureInfo.InvariantCulture, out giaThueNgay) || giaThueNgay < 50000m)
            {
                DatLoiO(tbGiaThueNgay, errGiaThueNgay, "Giá thuê phải lớn hơn 0 (tối thiểu 50.000đ), vui lòng nhập lại, ví dụ: 1200000.");
                return false;
            }

            DatLoiO(tbGiaThueNgay, errGiaThueNgay, null);
            return true;
        }

        private bool ValidateHinhAnh()
        {
            string raw = (tbHinhAnh.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(raw))
            {
                DatLoiO(tbHinhAnh, errHinhAnh, null);
                return true;
            }

            bool laUrl = Uri.TryCreate(raw, UriKind.Absolute, out Uri? uri)
                         && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            bool laFile = File.Exists(raw);

            if (!laUrl && !laFile)
            {
                DatLoiO(tbHinhAnh, errHinhAnh, "Nhập sai định dạng đường dẫn ảnh, vui lòng nhập lại, ví dụ: https://... hoặc bấm Chọn ảnh.");
                return false;
            }

            DatLoiO(tbHinhAnh, errHinhAnh, null);
            return true;
        }

        // ============================================================
        // SỰ KIỆN LOSTFOCUS (CHỈ BÁO LỖI KHI ĐÃ NHẬP VÀ RỜI Ô) & TEXTCHANGED (GỠ LỖI KHI SỬA)
        // ============================================================

        private void TbBienSo_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            string upper = tbBienSo.Text.Trim().ToUpperInvariant();
            if (tbBienSo.Text != upper)
            {
                tbBienSo.Text = upper;
            }
            ValidateBienSo(checkDuplicate: true, batBuocNhap: false);
        }

        private void TbBienSo_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbBienSo.Tag as string == "Error")
                DatLoiO(tbBienSo, errBienSo, null);
        }

        private void CbHangXe_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateHangXe(batBuocNhap: false);
        }

        private void CbHangXe_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (errHangXe.Visibility == Visibility.Visible)
                DatLoiHangXe(null);
        }

        private void TbTenXe_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateTenXe(batBuocNhap: false);
        }

        private void TbTenXe_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbTenXe.Tag as string == "Error")
                DatLoiO(tbTenXe, errTenXe, null);
        }

        private void TbNamSanXuat_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateNamSanXuat(out _, batBuocNhap: false);
        }

        private void TbNamSanXuat_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbNamSanXuat.Tag as string == "Error")
                DatLoiO(tbNamSanXuat, errNamSanXuat, null);
        }

        private void TbSoChoNgoi_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateSoChoNgoi(out _, batBuocNhap: false);
        }

        private void TbSoChoNgoi_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbSoChoNgoi.Tag as string == "Error")
                DatLoiO(tbSoChoNgoi, errSoChoNgoi, null);
        }

        private void TbSoKm_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateSoKm(out _);
        }

        private void TbSoKm_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbSoKm.Tag as string == "Error")
                DatLoiO(tbSoKm, errSoKm, null);
        }

        private void TbMaLuc_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateMaLuc(out _, batBuocNhap: false);
        }

        private void TbMaLuc_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbMaLuc.Tag as string == "Error")
                DatLoiO(tbMaLuc, errMaLuc, null);
        }

        private void TbDungTich_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateDungTich(out _, tuDongDinhDang: true);
        }

        private void TbDungTich_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbDungTich.Tag as string == "Error")
                DatLoiO(tbDungTich, errDungTich, null);
        }

        private void CbNhienLieu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_dangKhoiTao) return;
            CapNhatNhanDungTichTheoNhienLieu();
            if (_mode != VehicleDialogMode.Detail && !string.IsNullOrWhiteSpace(tbDungTich.Text))
            {
                ValidateDungTich(out _, tuDongDinhDang: false);
            }
        }

        private void TbGioiHanKm_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateGioiHanKm(out _, batBuocNhap: false);
        }

        private void TbGioiHanKm_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbGioiHanKm.Tag as string == "Error")
                DatLoiO(tbGioiHanKm, errGioiHanKm, null);
        }

        private void TbGiaThueNgay_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateGiaThueNgay(out _, batBuocNhap: false);
        }

        private void TbGiaThueNgay_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            if (tbGiaThueNgay.Tag as string == "Error")
                DatLoiO(tbGiaThueNgay, errGiaThueNgay, null);
        }

        private void TbHinhAnh_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_dangKhoiTao || _mode == VehicleDialogMode.Detail) return;
            ValidateHinhAnh();
        }

        private void TbHinhAnh_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_dangKhoiTao) return;
            if (tbHinhAnh.Tag as string == "Error")
                DatLoiO(tbHinhAnh, errHinhAnh, null);
            _ = CapNhatAnhXemTruocAsync(tbHinhAnh.Text);
        }

        // ============================================================
        // CHỌN ẢNH & XEM TRƯỚC BẤT ĐỒNG BỘ CÓ CACHE
        // ============================================================

        private static void ChonComboBoxTheoNoiDung(ComboBox combo, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                combo.SelectedIndex = 0;
                return;
            }

            foreach (var item in combo.Items)
            {
                if (item is ComboBoxItem cbi && string.Equals(cbi.Content?.ToString(), value.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedItem = cbi;
                    return;
                }
            }

            var extra = new ComboBoxItem { Content = value.Trim() };
            combo.Items.Add(extra);
            combo.SelectedItem = extra;
        }

        private void ChonTrangThaiTheoMa(string? maTrangThai)
        {
            if (string.IsNullOrWhiteSpace(maTrangThai))
            {
                cbTrangThai.SelectedIndex = 0;
                return;
            }

            foreach (var item in cbTrangThai.Items)
            {
                if (item is ComboBoxItem cbi && string.Equals(cbi.Tag?.ToString(), maTrangThai, StringComparison.OrdinalIgnoreCase))
                {
                    cbTrangThai.SelectedItem = cbi;
                    return;
                }
            }

            var temp = new ComboBoxItem
            {
                Content = VehicleService.LayTenTrangThaiHienThi(maTrangThai),
                Tag = maTrangThai
            };
            cbTrangThai.Items.Add(temp);
            cbTrangThai.SelectedItem = temp;
        }

        private void BtnChonAnh_Click(object sender, RoutedEventArgs e)
        {
            var openDialog = new OpenFileDialog
            {
                Title = "Chọn hình ảnh phương tiện",
                Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp;*.webp)|*.jpg;*.jpeg;*.png;*.bmp;*.webp|Tất cả file (*.*)|*.*"
            };

            if (openDialog.ShowDialog() == true)
            {
                tbHinhAnh.Text = openDialog.FileName;
                ValidateHinhAnh();
                _ = CapNhatAnhXemTruocAsync(openDialog.FileName);
            }
        }

        private async Task CapNhatAnhXemTruocAsync(string? path)
        {
            string? trimmed = path?.Trim();
            _lastPreviewPath = trimmed;

            if (string.IsNullOrWhiteSpace(trimmed))
            {
                imgPreview.Source = null;
                pnlImagePlaceholder.Visibility = Visibility.Visible;
                return;
            }

            var bmp = await VehicleImageLoader.LoadImageAsync(trimmed, decodePixelWidth: 640);
            if (!string.Equals(_lastPreviewPath, trimmed, StringComparison.Ordinal))
                return;

            if (bmp != null)
            {
                imgPreview.Source = bmp;
                pnlImagePlaceholder.Visibility = Visibility.Collapsed;
            }
            else
            {
                imgPreview.Source = null;
                pnlImagePlaceholder.Visibility = Visibility.Visible;
            }
        }

        private void BtnHuy_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnLuu_Click(object sender, RoutedEventArgs e)
        {
            if (_mode == VehicleDialogMode.Detail)
            {
                YeuCauChuyenSangSua = true;
                DialogResult = false;
                Close();
                return;
            }

            tbBienSo.Text = tbBienSo.Text.Trim().ToUpperInvariant();

            bool okBienSo = ValidateBienSo(checkDuplicate: true, batBuocNhap: true);
            bool okHang = ValidateHangXe(batBuocNhap: true);
            bool okTen = ValidateTenXe(batBuocNhap: true);
            bool okNam = ValidateNamSanXuat(out int namSanXuat, batBuocNhap: true);
            bool okCho = ValidateSoChoNgoi(out int soChoNgoi, batBuocNhap: true);
            bool okKm = ValidateSoKm(out int soKm);
            bool okMaLuc = ValidateMaLuc(out int maLuc, batBuocNhap: true);
            bool okDungTich = ValidateDungTich(out string dungTichChuan, tuDongDinhDang: true);
            bool okGioiHan = ValidateGioiHanKm(out int gioiHanKm, batBuocNhap: true);
            bool okGia = ValidateGiaThueNgay(out decimal giaThueNgay, batBuocNhap: true);
            bool okAnh = ValidateHinhAnh();

            if (!(okBienSo && okHang && okTen && okNam && okCho && okKm && okMaLuc && okDungTich && okGioiHan && okGia && okAnh))
            {
                if (!okBienSo) tbBienSo.Focus();
                else if (!okHang) cbHangXe.Focus();
                else if (!okTen) tbTenXe.Focus();
                else if (!okNam) tbNamSanXuat.Focus();
                else if (!okCho) tbSoChoNgoi.Focus();
                else if (!okKm) tbSoKm.Focus();
                else if (!okMaLuc) tbMaLuc.Focus();
                else if (!okDungTich) tbDungTich.Focus();
                else if (!okGioiHan) tbGioiHanKm.Focus();
                else if (!okGia) tbGiaThueNgay.Focus();
                else if (!okAnh) tbHinhAnh.Focus();
                return;
            }

            string trangThaiVatLy = (cbTrangThai.SelectedItem as ComboBoxItem)?.Tag?.ToString()
                                    ?? _xeGoc?.TrangThaiVatLy
                                    ?? VehicleService.TrangThaiSanSang;

            string phanKhuc = (cbPhanKhuc.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Sedan";
            string hopSo = string.IsNullOrWhiteSpace(cbHopSo.Text) ? "Tự động" : cbHopSo.Text.Trim();
            string nhienLieu = (cbNhienLieu.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Xăng";

            KetQuaXe = new Xe
            {
                MaXe = _xeGoc?.MaXe ?? 0,
                BienSo = tbBienSo.Text.Trim().ToUpperInvariant(),
                TenXe = tbTenXe.Text.Trim(),
                HangXe = cbHangXe.Text.Trim(),
                PhanKhuc = phanKhuc,
                NamSanXuat = namSanXuat,
                SoChoNgoi = soChoNgoi,
                HopSo = hopSo,
                LoaiNhienLieu = nhienLieu,
                MaLuc = maLuc,
                DungTichDongCo = dungTichChuan,
                GioiHanKmNgay = gioiHanKm,
                GiaThueNgay = giaThueNgay,
                SoKmHienTai = soKm,
                TrangThaiVatLy = trangThaiVatLy,
                HinhAnh = tbHinhAnh.Text.Trim()
            };

            DialogResult = true;
            Close();
        }
    }
}
