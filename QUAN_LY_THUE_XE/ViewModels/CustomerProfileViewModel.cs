using System;
using System.Linq;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// Màn hình Hồ sơ cá nhân Khách hàng: Xem và cập nhật CCCD, Số điện thoại, GPLX, Hạn GPLX và Địa chỉ.
    /// </summary>
    public class CustomerProfileViewModel : BaseViewModel
    {
        private readonly CustomerService _customerService;

        public string TieuDe => "Hồ sơ cá nhân";
        public string MoTa => "Xem và cập nhật thông tin định danh, liên hệ và giấy phép lái xe của bạn.";

        public KhachHang? KhachHangHienTai => UserSession.CurrentKhachHang;
        public TaiKhoan? TaiKhoanHienTai => UserSession.CurrentTaiKhoan;

        // Thông tin tham chiếu (chỉ đọc)
        public string MaKHText => KhachHangHienTai != null ? $"KH-{KhachHangHienTai.MaKH:D4}" : "---";
        public string HoTen => KhachHangHienTai?.HoTen ?? UserSession.TenHienThi;
        public string TenDangNhap => TaiKhoanHienTai?.TenDangNhap ?? "---";
        public string TrangThaiTaiKhoan => (TaiKhoanHienTai?.TrangThaiHoatDong ?? true) ? "Đang hoạt động" : "Tạm khóa";

        // Các trường cho phép xem & cập nhật
        private string _cccd = string.Empty;
        public string CCCD
        {
            get => _cccd;
            set => SetProperty(ref _cccd, value);
        }

        private string _soDienThoai = string.Empty;
        public string SoDienThoai
        {
            get => _soDienThoai;
            set => SetProperty(ref _soDienThoai, value);
        }

        private string _gplx = string.Empty;
        public string GPLX
        {
            get => _gplx;
            set => SetProperty(ref _gplx, value);
        }

        private DateTime? _hanGPLX = DateTime.Today.AddYears(5);
        public DateTime? HanGPLX
        {
            get => _hanGPLX;
            set
            {
                if (SetProperty(ref _hanGPLX, value))
                {
                    OnPropertyChanged(nameof(HanGPLXHienThi));
                    OnPropertyChanged(nameof(IsGPLXConHan));
                    OnPropertyChanged(nameof(TrangThaiGPLXText));
                }
            }
        }

        private string _diaChi = string.Empty;
        public string DiaChi
        {
            get => _diaChi;
            set => SetProperty(ref _diaChi, value);
        }

        // Trạng thái giao diện (Xem / Chỉnh sửa)
        private bool _isEditing;
        public bool IsEditing
        {
            get => _isEditing;
            set
            {
                if (SetProperty(ref _isEditing, value))
                {
                    OnPropertyChanged(nameof(IsReadOnly));
                }
            }
        }

        public bool IsReadOnly => !IsEditing;

        // Thông báo phản hồi trên giao diện
        private string _thongBao = string.Empty;
        public string ThongBao
        {
            get => _thongBao;
            set
            {
                if (SetProperty(ref _thongBao, value))
                {
                    OnPropertyChanged(nameof(CoThongBao));
                }
            }
        }

        private bool _isThongBaoLoi;
        public bool IsThongBaoLoi
        {
            get => _isThongBaoLoi;
            set => SetProperty(ref _isThongBaoLoi, value);
        }

        public bool CoThongBao => !string.IsNullOrWhiteSpace(ThongBao);

        // Hiển thị tóm tắt bên thẻ trái
        public string HanGPLXHienThi => HanGPLX.HasValue ? HanGPLX.Value.ToString("dd/MM/yyyy") : "Chưa cập nhật";
        public bool IsGPLXConHan => HanGPLX.HasValue && HanGPLX.Value.Date >= DateTime.Today;
        public string TrangThaiGPLXText => IsGPLXConHan ? "GPLX còn hiệu lực" : "GPLX đã hết hạn";

        // Commands
        public ICommand BatDauChinhSuaCommand { get; }
        public ICommand HuyChinhSuaCommand { get; }
        public ICommand LuuHoSoCommand { get; }

        public CustomerProfileViewModel()
        {
            _customerService = new CustomerService();
            NapDuLieuTuSession();

            BatDauChinhSuaCommand = new RelayCommand(_ =>
            {
                ThongBao = string.Empty;
                IsThongBaoLoi = false;
                IsEditing = true;
            });

            HuyChinhSuaCommand = new RelayCommand(_ =>
            {
                NapDuLieuTuSession();
                ThongBao = string.Empty;
                IsThongBaoLoi = false;
                IsEditing = false;
            });

            LuuHoSoCommand = new RelayCommand(_ => LuuHoSo());
        }

        private void LuuHoSo()
        {
            var khHienTai = UserSession.CurrentKhachHang;
            if (khHienTai == null)
            {
                IsThongBaoLoi = true;
                ThongBao = "Không tìm thấy thông tin khách hàng đang đăng nhập.";
                return;
            }

            string cccd = (CCCD ?? string.Empty).Trim();
            string sdt = (SoDienThoai ?? string.Empty).Trim();
            string gplx = (GPLX ?? string.Empty).Trim();
            string diaChi = (DiaChi ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(cccd)
                || string.IsNullOrWhiteSpace(sdt)
                || string.IsNullOrWhiteSpace(gplx))
            {
                IsThongBaoLoi = true;
                ThongBao = "Vui lòng nhập đầy đủ Số CCCD, Số điện thoại và Số GPLX.";
                return;
            }

            if (cccd.Length != 12 || !cccd.All(char.IsDigit))
            {
                IsThongBaoLoi = true;
                ThongBao = "Số CCCD phải gồm đúng 12 chữ số.";
                return;
            }

            if (sdt.Length != 10 || !sdt.All(char.IsDigit) || sdt[0] != '0')
            {
                IsThongBaoLoi = true;
                ThongBao = "Số điện thoại phải gồm 10 chữ số và bắt đầu bằng số 0.";
                return;
            }

            if (gplx.Length != 12 || !gplx.All(char.IsDigit))
            {
                IsThongBaoLoi = true;
                ThongBao = "Số GPLX phải gồm đúng 12 chữ số.";
                return;
            }

            if (!HanGPLX.HasValue || HanGPLX.Value.Date <= DateTime.Today)
            {
                IsThongBaoLoi = true;
                ThongBao = "Hạn GPLX phải lớn hơn ngày hiện tại.";
                return;
            }

            var khCapNhat = new KhachHang
            {
                MaKH = khHienTai.MaKH,
                MaTK = khHienTai.MaTK,
                HoTen = khHienTai.HoTen,
                CCCD = cccd,
                SoDienThoai = sdt,
                GPLX = gplx,
                HanGPLX = HanGPLX.Value.Date,
                DiaChi = diaChi,
                GhiChu = khHienTai.GhiChu
            };

            if (!_customerService.CapNhatKhachHang(khCapNhat, out string thongBao))
            {
                IsThongBaoLoi = true;
                ThongBao = thongBao;
                return;
            }

            // Đồng bộ lại thông tin mới vào UserSession và giao diện
            khHienTai.CCCD = khCapNhat.CCCD;
            khHienTai.SoDienThoai = khCapNhat.SoDienThoai;
            khHienTai.GPLX = khCapNhat.GPLX;
            khHienTai.HanGPLX = khCapNhat.HanGPLX;
            khHienTai.DiaChi = khCapNhat.DiaChi;

            CCCD = khCapNhat.CCCD;
            SoDienThoai = khCapNhat.SoDienThoai;
            GPLX = khCapNhat.GPLX;
            HanGPLX = khCapNhat.HanGPLX;
            DiaChi = khCapNhat.DiaChi;

            IsThongBaoLoi = false;
            ThongBao = "Cập nhật hồ sơ cá nhân thành công.";
            IsEditing = false;
        }

        private void NapDuLieuTuSession()
        {
            var kh = UserSession.CurrentKhachHang;
            if (kh != null)
            {
                CCCD = kh.CCCD ?? string.Empty;
                SoDienThoai = kh.SoDienThoai ?? string.Empty;
                GPLX = kh.GPLX ?? string.Empty;
                HanGPLX = kh.HanGPLX;
                DiaChi = kh.DiaChi ?? string.Empty;
            }
            else
            {
                CCCD = string.Empty;
                SoDienThoai = string.Empty;
                GPLX = string.Empty;
                HanGPLX = DateTime.Today;
                DiaChi = string.Empty;
            }
        }
    }
}
