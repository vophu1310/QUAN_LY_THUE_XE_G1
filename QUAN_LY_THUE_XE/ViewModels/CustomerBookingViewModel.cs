using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// ViewModel màn hình Khách hàng Tìm kiếm & Đặt xe Tự lái (Cổng Khách Hàng).
    /// Tích hợp trực tiếp các hàm nghiệp vụ lõi từ RentalService:
    /// - LayDanhSachXeKhaDungAsync (có 24h Buffer Day & giải phóng Soft Lock 30p)
    /// - LayChuoiLichRanhXeAsync (hiển thị lịch xe rảnh/bận)
    /// - LayCanhBaoLoTrinh (cảnh báo đường xa > 450km/ngày hoặc xe < 120 HP đi >= 300km)
    /// - KiemTraKhachBlacklistAsync & TaoDonThueCoKiemTraAsync (tạo đơn ChoDuyet + Transaction Serializable)
    /// </summary>
    public class CustomerBookingViewModel : BaseViewModel
    {
        private const decimal TienCocNhanXeMacDinh = 0m;

        private List<Xe> _danhSachXeGocTheoNgay = new();

        public string TieuDe => "Tìm kiếm & Đặt xe Tự lái";
        public string MoTa => "Chọn khoảng ngày nhận/trả để lọc xe rảnh (+24h đệm), xem mã lực HP, cảnh báo lộ trình và đặt giữ chỗ 30 phút";

        // Giữ tương thích với khung cũ + dùng làm nguồn hiển thị chính
        public ObservableCollection<Xe> DanhSachXeSanSang { get; } = new();

        public bool KhongCoXeKhaDung => DanhSachXeSanSang.Count == 0;

        private bool _dangTai;
        public bool DangTai
        {
            get => _dangTai;
            set => SetProperty(ref _dangTai, value);
        }

        // ============================================================
        // BỘ LỌC NGÀY NHẬN / TRẢ, PHÂN KHÚC, MỨC GIÁ & TÌM KIẾM
        // ============================================================

        private DateTime _ngayNhan = DateTime.Today.AddDays(1);
        public DateTime NgayNhan
        {
            get => _ngayNhan;
            set
            {
                if (SetProperty(ref _ngayNhan, value))
                {
                    if (_ngayTra.Date <= _ngayNhan.Date)
                    {
                        _ngayTra = _ngayNhan.Date.AddDays(1);
                        OnPropertyChanged(nameof(NgayTra));
                    }
                    OnPropertyChanged(nameof(ThongBaoKhaDungTheoLich));
                    TinhToanChiPhiVaCanhBao();
                    _ = TaiDanhSachXeKhaDungAsync();
                }
            }
        }

        private DateTime _ngayTra = DateTime.Today.AddDays(3);
        public DateTime NgayTra
        {
            get => _ngayTra;
            set
            {
                if (SetProperty(ref _ngayTra, value))
                {
                    if (_ngayTra.Date <= _ngayNhan.Date)
                    {
                        ThongBaoLoi = "Ngày trả xe phải sau ngày nhận xe ít nhất 1 ngày.";
                    }
                    else
                    {
                        ThongBaoLoi = string.Empty;
                        _ = TaiDanhSachXeKhaDungAsync();
                    }
                    OnPropertyChanged(nameof(ThongBaoKhaDungTheoLich));
                    TinhToanChiPhiVaCanhBao();
                }
            }
        }

        // "Tất cả", "Sedan", "SUV", "MPV"
        private string _selectedPhanKhuc = "Tất cả";
        public string SelectedPhanKhuc
        {
            get => _selectedPhanKhuc;
            set
            {
                if (SetProperty(ref _selectedPhanKhuc, value))
                {
                    _ = TaiDanhSachXeKhaDungAsync();
                }
            }
        }

        // 0: Tất cả mức giá, 1: < 1tr, 2: 1tr - 1.5tr, 3: > 1.5tr
        private int _selectedMucGiaIndex;
        public int SelectedMucGiaIndex
        {
            get => _selectedMucGiaIndex;
            set
            {
                if (SetProperty(ref _selectedMucGiaIndex, value))
                {
                    ApDungBoLocGiaVaTuKhoa();
                }
            }
        }

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApDungBoLocGiaVaTuKhoa();
                }
            }
        }

        // ============================================================
        // XE ĐANG CHỌN, LỊCH RẢNH & CẢNH BÁO LỘ TRÌNH
        // ============================================================

        private Xe? _selectedXe;
        public Xe? SelectedXe
        {
            get => _selectedXe;
            set
            {
                if (SetProperty(ref _selectedXe, value))
                {
                    OnPropertyChanged(nameof(CoXeDuocChon));
                    OnPropertyChanged(nameof(ChuaChonXe));
                    OnPropertyChanged(nameof(DanhGiaCongSuatXe));
                    OnPropertyChanged(nameof(LaXeMaLucYeu));
                    ThongBaoLoi = string.Empty;
                    ThongBaoThanhCong = string.Empty;

                    TinhToanChiPhiVaCanhBao();
                    _ = TaiLichRanhXeDangChonAsync();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool CoXeDuocChon => SelectedXe != null;
        public bool ChuaChonXe => SelectedXe == null;

        public bool LaXeMaLucYeu => SelectedXe != null && SelectedXe.MaLuc < 120;

        public string DanhGiaCongSuatXe => SelectedXe == null
            ? string.Empty
            : SelectedXe.MaLuc >= 150
                ? $"{SelectedXe.MaLuc} HP · Động cơ mạnh, chạy tốt đường trường & đèo dốc"
                : SelectedXe.MaLuc >= 120
                    ? $"{SelectedXe.MaLuc} HP · Công suất tiêu chuẩn, linh hoạt đô thị & liên tỉnh"
                    : $"{SelectedXe.MaLuc} HP · Công suất nhỏ (<120 HP), phù hợp nội thành & cung đường ngắn";

        private string _lichRanhXeDuocChon = "Chọn một chiếc xe để xem lịch rảnh từ ngày nào đến ngày nào.";
        public string LichRanhXeDuocChon
        {
            get => _lichRanhXeDuocChon;
            set
            {
                if (SetProperty(ref _lichRanhXeDuocChon, value))
                {
                    OnPropertyChanged(nameof(XeCoLichBan));
                }
            }
        }

        public bool XeCoLichBan => !string.IsNullOrWhiteSpace(_lichRanhXeDuocChon)
            && _lichRanhXeDuocChon.StartsWith("Bận", StringComparison.OrdinalIgnoreCase);

        public string ThongBaoKhaDungTheoLich =>
            $"Xe sẵn sàng cho lịch {NgayNhan:dd/MM/yyyy} – {NgayTra:dd/MM/yyyy} (đã kiểm tra +24h đệm dọn xe)";

        private string _tuyenDuongDuKien = string.Empty;
        public string TuyenDuongDuKien
        {
            get => _tuyenDuongDuKien;
            set => SetProperty(ref _tuyenDuongDuKien, value);
        }

        private string _quangDuongText = string.Empty;
        public string QuangDuongText
        {
            get => _quangDuongText;
            set
            {
                if (SetProperty(ref _quangDuongText, value))
                {
                    string digits = new string((_quangDuongText ?? string.Empty).Where(char.IsDigit).ToArray());
                    _quangDuongDuKienKm = int.TryParse(digits, out int km) ? km : 0;
                    OnPropertyChanged(nameof(QuangDuongDuKienKm));
                    OnPropertyChanged(nameof(ThongBaoKhaDungTheoLich));
                    TinhToanChiPhiVaCanhBao();
                }
            }
        }

        private int _quangDuongDuKienKm;
        public int QuangDuongDuKienKm => _quangDuongDuKienKm;

        private string _canhBaoLoTrinh = string.Empty;
        public string CanhBaoLoTrinh
        {
            get => _canhBaoLoTrinh;
            set
            {
                if (SetProperty(ref _canhBaoLoTrinh, value))
                {
                    OnPropertyChanged(nameof(CoCanhBaoLoTrinh));
                }
            }
        }

        public bool CoCanhBaoLoTrinh => !string.IsNullOrWhiteSpace(_canhBaoLoTrinh);

        // ============================================================
        // BẢNG TẠM TÍNH CHI PHÍ & 2 LOẠI TIỀN CỌC
        // ============================================================

        private int _soNgayThue = 2;
        public int SoNgayThue
        {
            get => _soNgayThue;
            set => SetProperty(ref _soNgayThue, value);
        }

        private decimal _tienThueTamTinh;
        public decimal TienThueTamTinh
        {
            get => _tienThueTamTinh;
            set => SetProperty(ref _tienThueTamTinh, value);
        }

        private decimal _tienVAT;
        public decimal TienVAT
        {
            get => _tienVAT;
            set => SetProperty(ref _tienVAT, value);
        }

        private decimal _tongTienDuKien;
        public decimal TongTienDuKien
        {
            get => _tongTienDuKien;
            set => SetProperty(ref _tongTienDuKien, value);
        }

        private decimal _tienCocGiuCho;
        public decimal TienCocGiuCho
        {
            get => _tienCocGiuCho;
            set => SetProperty(ref _tienCocGiuCho, value);
        }

        public decimal TienCocNhanXe => TienCocNhanXeMacDinh;

        private decimal _soTienConLai;
        public decimal SoTienConLai
        {
            get => _soTienConLai;
            set => SetProperty(ref _soTienConLai, value);
        }

        private string _chiTietTinhGia = "0 ngày × 0 đ";
        public string ChiTietTinhGia
        {
            get => _chiTietTinhGia;
            set => SetProperty(ref _chiTietTinhGia, value);
        }

        // ============================================================
        // THÔNG BÁO TRẠNG THÁI
        // ============================================================

        private string _thongBaoLoi = string.Empty;
        public string ThongBaoLoi
        {
            get => _thongBaoLoi;
            set
            {
                if (SetProperty(ref _thongBaoLoi, value))
                {
                    OnPropertyChanged(nameof(CoThongBaoLoi));
                }
            }
        }
        public bool CoThongBaoLoi => !string.IsNullOrWhiteSpace(_thongBaoLoi);

        private string _thongBaoThanhCong = string.Empty;
        public string ThongBaoThanhCong
        {
            get => _thongBaoThanhCong;
            set
            {
                if (SetProperty(ref _thongBaoThanhCong, value))
                {
                    OnPropertyChanged(nameof(CoThongBaoThanhCong));
                }
            }
        }
        public bool CoThongBaoThanhCong => !string.IsNullOrWhiteSpace(_thongBaoThanhCong);

        private string _thongTinKetQuaLoc = "Đang tìm kiếm xe khả dụng...";
        public string ThongTinKetQuaLoc
        {
            get => _thongTinKetQuaLoc;
            set => SetProperty(ref _thongTinKetQuaLoc, value);
        }

        // ============================================================
        // COMMANDS
        // ============================================================

        public ICommand TimXeCommand { get; }
        public ICommand DatLaiBoLocCommand { get; }
        public ICommand SelectPhanKhucCommand { get; }
        public ICommand ChonTuyenMauCommand { get; }
        public ICommand DatXeCommand { get; }

        public CustomerBookingViewModel()
        {
            TimXeCommand = new RelayCommand(_ => _ = TaiDanhSachXeKhaDungAsync());
            DatLaiBoLocCommand = new RelayCommand(_ => DatLaiBoLoc());
            SelectPhanKhucCommand = new RelayCommand(p =>
            {
                if (p is string pk && !string.IsNullOrWhiteSpace(pk))
                {
                    SelectedPhanKhuc = pk;
                }
            });
            ChonTuyenMauCommand = new RelayCommand(ApDungTuyenMau);
            DatXeCommand = new RelayCommand(_ => _ = ThucHienDatXeAsync(), _ => SelectedXe != null && !DangTai);

            _ = TaiDanhSachXeKhaDungAsync();
        }

        // ============================================================
        // XỬ LÝ TÌM XE KHẢ DỤNG & LỊCH RẢNH
        // ============================================================

        public async Task TaiDanhSachXeKhaDungAsync()
        {
            if (NgayTra.Date <= NgayNhan.Date)
            {
                ThongBaoLoi = "Ngày trả xe phải sau ngày nhận xe ít nhất 1 ngày.";
                DanhSachXeSanSang.Clear();
                OnPropertyChanged(nameof(KhongCoXeKhaDung));
                SelectedXe = null;
                return;
            }

            try
            {
                DangTai = true;
                ThongBaoLoi = string.Empty;

                DateTime mocNhan = NgayNhan.Date.AddHours(8);
                DateTime mocTra = NgayTra.Date.AddHours(8);
                string? phanKhucParam = SelectedPhanKhuc == "Tất cả" ? null : SelectedPhanKhuc;

                var ketQua = await Task.Run(async () =>
                {
                    using var context = new AppDbContext();
                    var rentalService = new RentalService(context);
                    return await rentalService.LayDanhSachXeKhaDungAsync(mocNhan, mocTra, phanKhucParam);
                });

                _danhSachXeGocTheoNgay = ketQua;
                ApDungBoLocGiaVaTuKhoa();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerBookingViewModel.TaiDanhSachXeKhaDungAsync");
                ThongBaoLoi = $"Không thể tải danh sách xe khả dụng: {ex.Message}";
            }
            finally
            {
                DangTai = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void ApDungBoLocGiaVaTuKhoa()
        {
            try
            {
                IEnumerable<Xe> query = _danhSachXeGocTheoNgay;

                query = _selectedMucGiaIndex switch
                {
                    1 => query.Where(x => x.GiaThueNgay < 1000000m),
                    2 => query.Where(x => x.GiaThueNgay >= 1000000m && x.GiaThueNgay <= 1500000m),
                    3 => query.Where(x => x.GiaThueNgay > 1500000m),
                    _ => query
                };

                if (!string.IsNullOrWhiteSpace(_searchText))
                {
                    string kw = _searchText.Trim();
                    query = query.Where(x =>
                        (x.TenXe ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase)
                        || (x.HangXe ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase)
                        || (x.BienSo ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase)
                        || (x.LoaiNhienLieu ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                var filtered = query.ToList();
                int? maXeDangChon = SelectedXe?.MaXe;

                DanhSachXeSanSang.Clear();
                foreach (var xe in filtered)
                {
                    DanhSachXeSanSang.Add(xe);
                }

                OnPropertyChanged(nameof(KhongCoXeKhaDung));
                ThongTinKetQuaLoc = $"Tìm thấy {filtered.Count} xe rảnh từ {NgayNhan:dd/MM/yyyy} đến {NgayTra:dd/MM/yyyy} (đã tính +24h đệm dọn xe)";

                if (filtered.Count > 0)
                {
                    var giuLai = maXeDangChon.HasValue
                        ? filtered.FirstOrDefault(x => x.MaXe == maXeDangChon.Value)
                        : null;
                    SelectedXe = giuLai ?? filtered[0];
                }
                else
                {
                    SelectedXe = null;
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerBookingViewModel.ApDungBoLocGiaVaTuKhoa");
                ThongBaoLoi = $"Lỗi lọc danh sách xe: {ex.Message}";
            }
        }

        private async Task TaiLichRanhXeDangChonAsync()
        {
            var xe = SelectedXe;
            if (xe == null)
            {
                LichRanhXeDuocChon = "Chọn một chiếc xe để xem lịch rảnh từ ngày nào đến ngày nào.";
                return;
            }

            try
            {
                LichRanhXeDuocChon = "Đang tải lịch rảnh của xe...";
                int maXe = xe.MaXe;

                string chuoiLich = await Task.Run(async () =>
                {
                    using var context = new AppDbContext();
                    var rentalService = new RentalService(context);
                    return await rentalService.LayChuoiLichRanhXeAsync(maXe);
                });

                // Chỉ cập nhật nếu khách vẫn đang chọn đúng chiếc xe này
                if (SelectedXe != null && SelectedXe.MaXe == maXe)
                {
                    LichRanhXeDuocChon = chuoiLich;
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerBookingViewModel.TaiLichRanhXeDangChonAsync");
                LichRanhXeDuocChon = "Không thể tải lịch rảnh của xe.";
            }
        }

        private void TinhToanChiPhiVaCanhBao()
        {
            int soNgay = (NgayTra.Date - NgayNhan.Date).Days;
            SoNgayThue = soNgay > 0 ? soNgay : 1;

            if (SelectedXe == null)
            {
                TienThueTamTinh = 0;
                TienVAT = 0;
                TongTienDuKien = 0;
                TienCocGiuCho = 0;
                SoTienConLai = 0;
                ChiTietTinhGia = "0 ngày × 0 đ";
                CanhBaoLoTrinh = string.Empty;
                return;
            }

            TienThueTamTinh = SoNgayThue * SelectedXe.GiaThueNgay;
            TienVAT = TienThueTamTinh * 0.1m;
            TongTienDuKien = TienThueTamTinh + TienVAT;
            TienCocGiuCho = TongTienDuKien * 0.3m;
            SoTienConLai = TongTienDuKien - TienCocGiuCho;
            ChiTietTinhGia = $"{SoNgayThue} ngày × {SelectedXe.GiaThueNgay:N0} đ";

            // Gọi trực tiếp hàm cảnh báo lộ trình chuẩn từ RentalService
            using var context = new AppDbContext();
            var rentalService = new RentalService(context);
            CanhBaoLoTrinh = rentalService.LayCanhBaoLoTrinh(SelectedXe, SoNgayThue, _quangDuongDuKienKm);
        }

        private void ApDungTuyenMau(object? parameter)
        {
            if (parameter is not string raw || string.IsNullOrWhiteSpace(raw)) return;

            var parts = raw.Split('|');
            if (parts.Length == 2)
            {
                TuyenDuongDuKien = parts[0].Trim();
                QuangDuongText = parts[1].Trim();
            }
        }

        private void DatLaiBoLoc()
        {
            _ngayNhan = DateTime.Today.AddDays(1);
            _ngayTra = DateTime.Today.AddDays(3);
            _selectedPhanKhuc = "Tất cả";
            _selectedMucGiaIndex = 0;
            _searchText = string.Empty;

            OnPropertyChanged(nameof(NgayNhan));
            OnPropertyChanged(nameof(NgayTra));
            OnPropertyChanged(nameof(ThongBaoKhaDungTheoLich));
            OnPropertyChanged(nameof(SelectedPhanKhuc));
            OnPropertyChanged(nameof(SelectedMucGiaIndex));
            OnPropertyChanged(nameof(SearchText));

            TinhToanChiPhiVaCanhBao();
            _ = TaiDanhSachXeKhaDungAsync();
        }

        // ============================================================
        // ĐẶT XE ONLINE (TRẠNG THÁI ChoDuyet + KIỂM TRA CCCD/GPLX/BLACKLIST)
        // ============================================================

        private async Task ThucHienDatXeAsync()
        {
            ThongBaoLoi = string.Empty;
            ThongBaoThanhCong = string.Empty;

            if (SelectedXe == null)
            {
                ThongBaoLoi = "Vui lòng chọn một chiếc xe muốn đặt.";
                return;
            }

            if (NgayNhan.Date < DateTime.Today)
            {
                ThongBaoLoi = "Ngày nhận xe không được nằm trong quá khứ.";
                return;
            }

            if (NgayTra.Date <= NgayNhan.Date)
            {
                ThongBaoLoi = "Ngày trả xe phải sau ngày nhận xe ít nhất 1 ngày.";
                return;
            }

            try
            {
                DangTai = true;

                // 1. Tải hồ sơ khách hàng mới nhất từ CSDL để kiểm tra CCCD / GPLX / BLACKLIST
                KhachHang? khachHang = await Task.Run(async () =>
                {
                    using var context = new AppDbContext();
                    if (UserSession.CurrentKhachHang != null)
                    {
                        return await context.KhachHangs
                            .AsNoTracking()
                            .FirstOrDefaultAsync(k => k.MaKH == UserSession.CurrentKhachHang.MaKH);
                    }

                    if (UserSession.CurrentTaiKhoan != null)
                    {
                        return await context.KhachHangs
                            .AsNoTracking()
                            .FirstOrDefaultAsync(k => k.MaTK == UserSession.CurrentTaiKhoan.MaTK);
                    }

                    return null;
                });

                if (khachHang == null)
                {
                    ThongBaoLoi = "Không tìm thấy hồ sơ khách hàng liên kết với tài khoản này. Vui lòng cập nhật ở mục 'Hồ sơ cá nhân'.";
                    MessageBox.Show(ThongBaoLoi, "Thiếu hồ sơ khách hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Cập nhật lại UserSession cho đồng bộ
                UserSession.CurrentKhachHang = khachHang;

                // 2. Kiểm tra đầy đủ CCCD (12 chữ số) và GPLX
                string cccd = (khachHang.CCCD ?? string.Empty).Trim();
                string gplx = (khachHang.GPLX ?? string.Empty).Trim();

                if (cccd.Length != 12 || !cccd.All(char.IsDigit))
                {
                    ThongBaoLoi = "Hồ sơ của bạn chưa có số CCCD hợp lệ (đủ 12 chữ số). Vui lòng cập nhật tại mục 'Hồ sơ cá nhân' trước khi đặt xe.";
                    MessageBox.Show(ThongBaoLoi, "Thiếu thông tin CCCD", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(gplx))
                {
                    ThongBaoLoi = "Hồ sơ của bạn chưa có số Giấy phép lái xe (GPLX). Vui lòng bổ sung tại mục 'Hồ sơ cá nhân' trước khi đặt xe.";
                    MessageBox.Show(ThongBaoLoi, "Thiếu thông tin GPLX", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (khachHang.HanGPLX.Date < DateTime.Today)
                {
                    ThongBaoLoi = $"Giấy phép lái xe của bạn đã hết hạn ({khachHang.HanGPLX:dd/MM/yyyy}). Vui lòng cập nhật GPLX còn hạn trước khi đặt xe.";
                    MessageBox.Show(ThongBaoLoi, "GPLX đã hết hạn", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // 3. Kiểm tra [BLACKLIST] bằng hàm có sẵn của RentalService
                bool biBlacklist = await Task.Run(async () =>
                {
                    using var context = new AppDbContext();
                    var rentalService = new RentalService(context);
                    return await rentalService.KiemTraKhachBlacklistAsync(khachHang.MaKH);
                });

                if (biBlacklist)
                {
                    ThongBaoLoi = $"Tài khoản của khách hàng {khachHang.HoTen} đang nằm trong danh sách hạn chế [BLACKLIST], không được phép đặt xe.";
                    MessageBox.Show(ThongBaoLoi, "Bị hạn chế đặt xe", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // 4. Nếu có cảnh báo lộ trình (đi xa/xe yếu), yêu cầu khách xác nhận rõ trước khi gửi đơn
                if (CoCanhBaoLoTrinh)
                {
                    var confirmCanhBao = MessageBox.Show(
                        $"⚠️ CẢNH BÁO LỘ TRÌNH & CÔNG SUẤT XE:\n\n{CanhBaoLoTrinh}\n\n" +
                        $"Bạn có chắc chắn vẫn muốn gửi yêu cầu đặt xe {SelectedXe.TenXe} ({SelectedXe.MaLuc} HP) cho hành trình này không?",
                        "Xác nhận cảnh báo lộ trình",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (confirmCanhBao != MessageBoxResult.Yes)
                        return;
                }

                // 5. Gọi RentalService.TaoDonThueCoKiemTraAsync tạo đơn ChoDuyet (Soft Lock 30p + Serializable Transaction)
                DateTime mocNhan = NgayNhan.Date.AddHours(8);
                DateTime mocTra = NgayTra.Date.AddHours(8);
                int maXeDat = SelectedXe.MaXe;
                string tenXeDat = SelectedXe.TenXe;
                string bienSoDat = SelectedXe.BienSo;

                var (thanhCong, thongBao, maDon) = await Task.Run(async () =>
                {
                    using var context = new AppDbContext();
                    var rentalService = new RentalService(context);
                    return await rentalService.TaoDonThueCoKiemTraAsync(
                        khachHang.MaKH,
                        maXeDat,
                        mocNhan,
                        mocTra,
                        TienThueTamTinh,
                        TienVAT,
                        TienCocGiuCho,
                        TuyenDuongDuKien.Trim(),
                        QuangDuongDuKienKm,
                        isDatOnline: true);
                });

                if (thanhCong)
                {
                    ThongBaoThanhCong = thongBao;
                    MessageBox.Show(
                        $"✅ {thongBao}\n\n" +
                        $"• Phương tiện: {tenXeDat} ({bienSoDat})\n" +
                        $"• Thời gian: {NgayNhan:dd/MM/yyyy} → {NgayTra:dd/MM/yyyy} ({SoNgayThue} ngày)\n" +
                        $"• Cọc giữ chỗ (30%): {TienCocGiuCho:N0} đ (quét VietQR sau khi nhân viên duyệt)\n\n" +
                        "Vui lòng theo dõi trạng thái duyệt đơn tại tab 'Đơn của tôi'.",
                        $"Đặt xe thành công - Đơn #{maDon}",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    TuyenDuongDuKien = string.Empty;
                    QuangDuongText = string.Empty;
                    await TaiDanhSachXeKhaDungAsync();
                }
                else
                {
                    ThongBaoLoi = thongBao;
                    MessageBox.Show(thongBao, "Không thể đặt xe", MessageBoxButton.OK, MessageBoxImage.Warning);
                    await TaiDanhSachXeKhaDungAsync();
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerBookingViewModel.ThucHienDatXeAsync");
                ThongBaoLoi = $"Lỗi khi gửi yêu cầu đặt xe: {ex.Message}";
                MessageBox.Show(ThongBaoLoi, "Lỗi hệ thống", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                DangTai = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
}
