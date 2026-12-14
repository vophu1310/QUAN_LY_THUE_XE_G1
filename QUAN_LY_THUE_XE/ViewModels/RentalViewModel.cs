using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class RentalViewModel : BaseViewModel
    {
        private RentalService _rentalService;

        // 1. Quản lý Tab hiển thị (0: Lập hợp đồng mới, 1: Danh sách hợp đồng)
        private int _tabDangChon = 0;
        public int TabDangChon
        {
            get => _tabDangChon;
            set { _tabDangChon = value; OnPropertyChanged(); }
        }

        public ICommand ChonTabCommand { get; }

        // 2. Danh sách Khách, Xe và Hợp đồng
        public ObservableCollection<KhachHang> DanhSachKhachHang { get; set; } = new();
        public ObservableCollection<Xe> DanhSachXe { get; set; } = new();
        public ObservableCollection<DonThue> DanhSachDonThue { get; set; } = new();

        // 3. Đối tượng được chọn
        private KhachHang? _khachHangDuocChon;
        public KhachHang? KhachHangDuocChon
        {
            get => _khachHangDuocChon;
            set
            {
                _khachHangDuocChon = value;
                OnPropertyChanged();
                ThongBaoLoi = "";
            }
        }

        private Xe? _xeDuocChon;
        public Xe? XeDuocChon
        {
            get => _xeDuocChon;
            set
            {
                _xeDuocChon = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CoXeSanSang));
                OnPropertyChanged(nameof(HetXe));
                OnPropertyChanged(nameof(ChiTietDonGiaThue));
                OnPropertyChanged(nameof(HinhAnhHienThi));
                TinhToanChiPhi();
                ThongBaoLoi = "";
            }
        }

        public bool CoXeSanSang => DanhSachXe.Count > 0 && XeDuocChon != null;
        public bool HetXe => DanhSachXe.Count == 0;

        public string ChiTietDonGiaThue => XeDuocChon != null
            ? $"{SoNgayThue} ngày x {XeDuocChon.GiaThueNgay:N0} đ"
            : "0 ngày x 0 đ";

        public string HinhAnhHienThi => !string.IsNullOrEmpty(XeDuocChon?.HinhAnh)
            ? XeDuocChon.HinhAnh
            : "https://i.postimg.cc/QdT44Lxc/2022-mazda-cx-5-2p5-turbo-signature-123-1657559083.avif";

        // 4. Ngày thuê và ngày trả
        private DateTime _ngayBatDau = DateTime.Today;
        public DateTime NgayBatDau
        {
            get => _ngayBatDau;
            set
            {
                _ngayBatDau = value;
                OnPropertyChanged();
                TinhToanChiPhi();
                OnPropertyChanged(nameof(ChiTietDonGiaThue));
            }
        }

        private DateTime _ngayKetThuc = DateTime.Today.AddDays(5);
        public DateTime NgayKetThuc
        {
            get => _ngayKetThuc;
            set
            {
                _ngayKetThuc = value;
                OnPropertyChanged();
                TinhToanChiPhi();
                OnPropertyChanged(nameof(ChiTietDonGiaThue));
            }
        }

        // 5. Các con số chi phí
        private int _soNgayThue = 5;
        public int SoNgayThue
        {
            get => _soNgayThue;
            set { _soNgayThue = value; OnPropertyChanged(); }
        }

        private decimal _tongTienThue = 0;
        public decimal TongTienThue
        {
            get => _tongTienThue;
            set { _tongTienThue = value; OnPropertyChanged(); }
        }

        private decimal _thueVAT = 0;
        public decimal ThueVAT
        {
            get => _thueVAT;
            set { _thueVAT = value; OnPropertyChanged(); }
        }

        private decimal _tongCong = 0;
        public decimal TongCong
        {
            get => _tongCong;
            set { _tongCong = value; OnPropertyChanged(); }
        }

        private decimal _tienCoc = 0;
        public decimal TienCoc
        {
            get => _tienCoc;
            set
            {
                _tienCoc = value;
                OnPropertyChanged();
                TienConLai = TongCong - _tienCoc;
            }
        }

        private decimal _tienConLai = 0;
        public decimal TienConLai
        {
            get => _tienConLai;
            set { _tienConLai = value; OnPropertyChanged(); }
        }

        // 6. Thông báo
        private string _thongBao = "";
        public string ThongBao
        {
            get => _thongBao;
            set { _thongBao = value; OnPropertyChanged(); }
        }

        private string _thongBaoLoi = "";
        public string ThongBaoLoi
        {
            get => _thongBaoLoi;
            set { _thongBaoLoi = value; OnPropertyChanged(); }
        }

        private string _lanCapNhatCuoi = "";
        public string LanCapNhatCuoi
        {
            get => _lanCapNhatCuoi;
            set { _lanCapNhatCuoi = value; OnPropertyChanged(); }
        }

        // 7. Lệnh thao tác
        public ICommand TaoDonThueCommand { get; }
        public ICommand TraXeCommand { get; }
        public ICommand LamMoiCommand { get; }
        public ICommand ThemKhachHangCommand { get; }

        public RentalViewModel()
        {
            _rentalService = new RentalService(new AppDbContext());

            ChonTabCommand = new RelayCommand(p =>
            {
                if (p != null && int.TryParse(p.ToString(), out int tabIndex))
                {
                    TabDangChon = tabIndex;
                    if (tabIndex == 1)
                        LoadDuLieu();
                }
            });

            TaoDonThueCommand = new RelayCommand(ThucHienTaoDonThue, _ => CoXeSanSang);
            TraXeCommand = new RelayCommand(ThucHienTraXe);
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            ThemKhachHangCommand = new RelayCommand(_ => ThemKhachHangMoi());

            LoadDuLieu();
        }

        private void ThemKhachHangMoi()
        {
            try
            {
                var customerService = new CustomerService();
                var khachMoi = new KhachHang
                {
                    HoTen = string.Empty,
                    SoDienThoai = string.Empty,
                    CCCD = string.Empty,
                    GPLX = string.Empty,
                    HanGPLX = DateTime.Today.AddYears(5),
                    DiaChi = string.Empty,
                    GhiChu = "Thêm nhanh từ màn hình Hợp đồng"
                };

                var dialog = new Views.AddCustomerDialog(khachMoi);
                if (dialog.ShowDialog() == true)
                {
                    if (customerService.ThemKhachHang(dialog.KhachHangMoi, out string thongBao))
                    {
                        LoadDuLieu();
                        KhachHangDuocChon = DanhSachKhachHang.FirstOrDefault(k => k.CCCD == dialog.KhachHangMoi.CCCD)
                                            ?? DanhSachKhachHang.LastOrDefault();
                    }
                    else
                    {
                        MessageBox.Show(thongBao, "Không thể thêm khách hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalViewModel.ThemKhachHangMoi");
                MessageBox.Show($"Lỗi thêm khách hàng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void LoadDuLieu()
        {
            try
            {
                _rentalService = new RentalService(new AppDbContext());

                // Giải phóng các đơn quá hạn giữ chỗ 30 phút trước khi nạp danh sách mới
                System.Threading.Tasks.Task.Run(async () =>
                {
                    using var ctx = new AppDbContext();
                    await new RentalService(ctx).GiaiPhongDonQuaHanAsync();
                }).GetAwaiter().GetResult();

                DanhSachKhachHang.Clear();
                foreach (var kh in _rentalService.LayDanhSachKhachHang())
                    DanhSachKhachHang.Add(kh);

                DanhSachXe.Clear();
                foreach (var xe in _rentalService.LayDanhSachXeSanSang())
                    DanhSachXe.Add(xe);

                DanhSachDonThue.Clear();
                foreach (var dt in _rentalService.LayDanhSachDonThue())
                    DanhSachDonThue.Add(dt);

                if (KhachHangDuocChon == null && DanhSachKhachHang.Count > 0)
                    KhachHangDuocChon = DanhSachKhachHang[0];

                if (DanhSachXe.Count > 0)
                {
                    if (XeDuocChon == null || !DanhSachXe.Any(x => x.MaXe == XeDuocChon.MaXe))
                    {
                        XeDuocChon = DanhSachXe.FirstOrDefault(x =>
                            x.HangXe == "Mazda" || x.TenXe.Contains("CX-5"))
                            ?? DanhSachXe[0];
                    }
                    ThongBaoLoi = "";
                }
                else
                {
                    XeDuocChon = null;
                    ThongBaoLoi = "⚠️ Hiện tại tất cả các xe đều đang được thuê hoặc đang bảo trì. Vui lòng nhận xe trả ở tab 'Danh sách hợp đồng' hoặc quay lại sau!";
                }

                OnPropertyChanged(nameof(CoXeSanSang));
                OnPropertyChanged(nameof(HetXe));
                OnPropertyChanged(nameof(ChiTietDonGiaThue));
                OnPropertyChanged(nameof(HinhAnhHienThi));

                TinhToanChiPhi();
                LanCapNhatCuoi = $"Cập nhật lúc {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalViewModel.LoadDuLieu");
                ThongBaoLoi = $"Lỗi tải dữ liệu hợp đồng: {ex.Message}";
            }
        }

        private void TinhToanChiPhi()
        {
            int soNgay = (int)(NgayKetThuc.Date - NgayBatDau.Date).TotalDays;
            SoNgayThue = soNgay > 0 ? soNgay : 1;

            if (XeDuocChon != null)
            {
                TongTienThue = SoNgayThue * XeDuocChon.GiaThueNgay;
                ThueVAT = TongTienThue * 0.1m;
                TongCong = TongTienThue + ThueVAT;
                TienCoc = TongCong * 0.3m;
                TienConLai = TongCong - TienCoc;
            }
            else
            {
                TongTienThue = 0;
                ThueVAT = 0;
                TongCong = 0;
                TienCoc = 0;
                TienConLai = 0;
            }
        }

        private void ThucHienTaoDonThue(object? parameter)
        {
            ThongBaoLoi = "";
            ThongBao = "";

            if (KhachHangDuocChon == null)
            {
                ThongBaoLoi = "Vui lòng chọn khách hàng thuê xe!";
                return;
            }

            if (HetXe || XeDuocChon == null)
            {
                ThongBaoLoi = "Hiện tại không còn xe nào sẵn sàng để tạo hợp đồng thuê!";
                return;
            }

            if (!DanhSachXe.Any(x => x.MaXe == XeDuocChon.MaXe))
            {
                ThongBaoLoi = $"Xe '{XeDuocChon.TenXe}' hiện không còn sẵn sàng. Vui lòng chọn xe khác!";
                LoadDuLieu();
                return;
            }

            if (NgayKetThuc <= NgayBatDau)
            {
                ThongBaoLoi = "Ngày trả xe phải sau ngày nhận xe ít nhất 1 ngày!";
                return;
            }

            bool thanhCong = _rentalService.TaoDonThue(
                KhachHangDuocChon.MaKH,
                XeDuocChon.MaXe,
                NgayBatDau,
                NgayKetThuc,
                TongTienThue,
                ThueVAT,
                TienCoc
            );

            if (thanhCong)
            {
                MessageBox.Show("🎉 Tạo hợp đồng thuê xe thành công!\nHệ thống sẽ chuyển bạn sang Danh sách hợp đồng để theo dõi.",
                    "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadDuLieu();
                TabDangChon = 1;
            }
            else
            {
                ThongBaoLoi = "Lỗi khi lưu hợp đồng vào cơ sở dữ liệu! Xe có thể vừa được người khác thuê trước.";
                LoadDuLieu();
            }
        }

        private void ThucHienTraXe(object? parameter)
        {
            if (parameter is DonThue donThue)
            {
                var xacNhan = MessageBox.Show(
                    $"Bạn có chắc chắn muốn xác nhận trả xe cho Hợp đồng #{donThue.MaDon}?\n" +
                    $"• Khách: {donThue.KhachHang?.HoTen}\n" +
                    $"• Xe: {donThue.Xe?.TenXe} ({donThue.Xe?.BienSo})\n" +
                    $"• Số tiền thu nốt lúc trả xe: {(donThue.TienThueDuKien - donThue.TienCocGiuCho):N0} VNĐ",
                    "Xác nhận trả xe",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (xacNhan == MessageBoxResult.Yes)
                {
                    bool thanhCong = _rentalService.XacNhanTraXe(donThue.MaDon);
                    if (thanhCong)
                    {
                        MessageBox.Show("✅ Đã hoàn tất thủ tục trả xe!\nChiếc xe đã quay lại trạng thái 'Sẵn sàng' cho thuê.",
                            "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadDuLieu();
                    }
                }
            }
        }
    }
}
