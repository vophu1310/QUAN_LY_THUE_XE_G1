using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;
using QUAN_LY_THUE_XE.Views;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// Wrapper hiển thị từng thẻ xe trên VehicleView (không sửa đổi Models/Xe.cs).
    /// - LichHienThiThe: ngắn gọn trên thẻ (chỉ hiện ngày xe đang bận để không bị tràn chữ).
    /// - LichRanhText: đầy đủ (hiển thị trong ToolTip & cửa sổ Chi tiết).
    /// </summary>
    public class VehicleCardItem : BaseViewModel
    {
        public Xe Xe { get; }

        public int MaXe => Xe.MaXe;
        public string BienSo => Xe.BienSo;
        public string TenXe => Xe.TenXe;
        public string HangXe => Xe.HangXe;
        public string PhanKhuc => Xe.PhanKhuc;
        public int NamSanXuat => Xe.NamSanXuat;
        public int SoChoNgoi => Xe.SoChoNgoi;
        public string HopSo => Xe.HopSo;
        public string LoaiNhienLieu => Xe.LoaiNhienLieu;
        public int MaLuc => Xe.MaLuc;
        public string DungTichDongCo => Xe.DungTichDongCo;
        public int GioiHanKmNgay => Xe.GioiHanKmNgay;
        public decimal GiaThueNgay => Xe.GiaThueNgay;
        public int SoKmHienTai => Xe.SoKmHienTai;
        public string TrangThaiVatLy => Xe.TrangThaiVatLy;
        public string HinhAnh => Xe.HinhAnh;

        public string TrangThaiHienThi => VehicleService.LayTenTrangThaiHienThi(Xe.TrangThaiVatLy);

        public string ThongTinPhu => $"{SoChoNgoi} chỗ · {NamSanXuat} · {LoaiNhienLieu}";

        public bool LaXeMaLucYeu => Xe.MaLuc < 120;

        private string _lichRanhText = "Đang kiểm tra lịch...";
        public string LichRanhText
        {
            get => _lichRanhText;
            set
            {
                string cleaned = LamSachChuoiLich(value, Xe.TrangThaiVatLy);
                if (SetProperty(ref _lichRanhText, cleaned))
                {
                    OnPropertyChanged(nameof(CoLichBan));
                    OnPropertyChanged(nameof(LichHienThiThe));
                }
            }
        }

        public bool CoLichBan => !string.IsNullOrWhiteSpace(_lichRanhText)
            && _lichRanhText.StartsWith("Bận", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Chuỗi rút gọn hiển thị trên thẻ xe ở giao diện chung:
        /// chỉ hiển thị khoảng ngày bận (bỏ đoạn "| Rảnh: ...") để không bao giờ bị tràn hoặc cắt chữ.
        /// </summary>
        public string LichHienThiThe
        {
            get
            {
                if (Xe.TrangThaiVatLy == VehicleService.TrangThaiBaoTri)
                    return "Đang bảo trì · Tạm ngưng";
                if (Xe.TrangThaiVatLy == VehicleService.TrangThaiNgungHoatDong)
                    return "Ngưng hoạt động";

                if (string.IsNullOrWhiteSpace(_lichRanhText))
                    return "Hiện chưa có lịch bận";

                if (_lichRanhText.StartsWith("Bận", StringComparison.OrdinalIgnoreCase))
                {
                    int sepIdx = _lichRanhText.IndexOf('|');
                    string phanBan = sepIdx > 0
                        ? _lichRanhText[..sepIdx].Trim()
                        : _lichRanhText.Trim();
                    return phanBan.Replace("(+24h đệm)", "(+24h)");
                }

                if (_lichRanhText.StartsWith("Rảnh", StringComparison.OrdinalIgnoreCase))
                    return "Hiện chưa có lịch bận";

                return _lichRanhText;
            }
        }

        private static string LamSachChuoiLich(string? raw, string trangThaiVatLy)
        {
            if (trangThaiVatLy == VehicleService.TrangThaiBaoTri)
                return "Xe đang trong trạng thái Bảo trì, tạm ngưng cho thuê.";
            if (trangThaiVatLy == VehicleService.TrangThaiNgungHoatDong)
                return "Xe đã Ngưng hoạt động.";
            if (string.IsNullOrWhiteSpace(raw))
                return "Hiện chưa có lịch bận.";

            return raw
                .Replace("BaoTri", "Bảo trì")
                .Replace("NgungHoatDong", "Ngưng hoạt động")
                .Trim();
        }

        public VehicleCardItem(Xe xe)
        {
            Xe = xe;
            if (xe.TrangThaiVatLy == VehicleService.TrangThaiBaoTri)
                _lichRanhText = "Xe đang trong trạng thái Bảo trì, tạm ngưng cho thuê.";
            else if (xe.TrangThaiVatLy == VehicleService.TrangThaiNgungHoatDong)
                _lichRanhText = "Xe đã Ngưng hoạt động.";
        }
    }

    /// <summary>
    /// ViewModel Quản lý Phương tiện (Đội xe) dành cho Nhân viên.
    /// </summary>
    public class VehicleViewModel : BaseViewModel
    {
        private readonly VehicleService _vehicleService = new();
        private const int SoXeMoiTrang = 8;

        private List<VehicleCardItem> _tatCaXeItems = new();
        private HashSet<int>? _maXeKhaDungTheoNgay;

        public string TieuDe => "Quản lý Phương tiện";
        public string MoTa => "Quản lý đội xe, thông số mã lực (HP), lịch bận (+24h đệm) và quy tắc nghiệp vụ BR-01";

        public ObservableCollection<Xe> DanhSachXe { get; } = new();

        private ObservableCollection<VehicleCardItem> _danhSachXeHienThi = new();
        public ObservableCollection<VehicleCardItem> DanhSachXeHienThi
        {
            get => _danhSachXeHienThi;
            set
            {
                if (SetProperty(ref _danhSachXeHienThi, value))
                {
                    OnPropertyChanged(nameof(KhongCoDuLieu));
                }
            }
        }

        public bool KhongCoDuLieu => DanhSachXeHienThi.Count == 0;

        // ============================================================
        // THỐNG KÊ KPI HEADER
        // ============================================================

        private int _tongSoXe;
        public int TongSoXe
        {
            get => _tongSoXe;
            set => SetProperty(ref _tongSoXe, value);
        }

        private int _soXeSanSang;
        public int SoXeSanSang
        {
            get => _soXeSanSang;
            set => SetProperty(ref _soXeSanSang, value);
        }

        private int _soXeDangThue;
        public int SoXeDangThue
        {
            get => _soXeDangThue;
            set => SetProperty(ref _soXeDangThue, value);
        }

        private int _soXeBaoTri;
        public int SoXeBaoTri
        {
            get => _soXeBaoTri;
            set => SetProperty(ref _soXeBaoTri, value);
        }

        // ============================================================
        // TÌM KIẾM, BỘ LỌC & PHÂN TRANG
        // ============================================================

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
                }
            }
        }

        // "Tất cả", "Sedan", "SUV", "MPV"
        private string _selectedSegment = "Tất cả";
        public string SelectedSegment
        {
            get => _selectedSegment;
            set
            {
                if (SetProperty(ref _selectedSegment, value))
                {
                    ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
                }
            }
        }

        // 0: Tất cả, 1: Sẵn sàng, 2: Đang thuê, 3: Bảo trì, 4: Ngưng hoạt động
        private int _statusFilterIndex;
        public int StatusFilterIndex
        {
            get => _statusFilterIndex;
            set
            {
                if (SetProperty(ref _statusFilterIndex, value))
                {
                    ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
                }
            }
        }

        private DateTime? _filterTuNgay;
        public DateTime? FilterTuNgay
        {
            get => _filterTuNgay;
            set
            {
                if (SetProperty(ref _filterTuNgay, value))
                {
                    OnPropertyChanged(nameof(CoLocNgay));
                    if (_filterTuNgay.HasValue && _filterDenNgay.HasValue && _filterDenNgay.Value.Date <= _filterTuNgay.Value.Date)
                    {
                        _filterDenNgay = _filterTuNgay.Value.Date.AddDays(1);
                        OnPropertyChanged(nameof(FilterDenNgay));
                    }
                    _ = CapNhatLocTheoNgayAsync();
                }
            }
        }

        private DateTime? _filterDenNgay;
        public DateTime? FilterDenNgay
        {
            get => _filterDenNgay;
            set
            {
                if (SetProperty(ref _filterDenNgay, value))
                {
                    OnPropertyChanged(nameof(CoLocNgay));
                    _ = CapNhatLocTheoNgayAsync();
                }
            }
        }

        public bool CoLocNgay => _filterTuNgay.HasValue || _filterDenNgay.HasValue;

        public bool CoBoLocDangBat =>
            !string.IsNullOrWhiteSpace(_searchText)
            || _selectedSegment != "Tất cả"
            || _statusFilterIndex != 0
            || CoLocNgay;

        private int _trangHienTai = 1;
        public int TrangHienTai
        {
            get => _trangHienTai;
            set
            {
                if (SetProperty(ref _trangHienTai, value))
                {
                    CapNhatTrangHienTai();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        private int _tongSoTrang = 1;
        public int TongSoTrang
        {
            get => _tongSoTrang;
            set => SetProperty(ref _tongSoTrang, value);
        }

        private string _thongTinTrang = "Đang tải...";
        public string ThongTinTrang
        {
            get => _thongTinTrang;
            set => SetProperty(ref _thongTinTrang, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        // ============================================================
        // COMMANDS
        // ============================================================

        public ICommand LamMoiCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DetailCommand { get; }
        public ICommand ToggleMaintenanceCommand { get; }
        public ICommand SoftDeleteCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand SelectSegmentCommand { get; }
        public ICommand ClearDateFilterCommand { get; }
        public ICommand ResetFilterCommand { get; }
        public ICommand PreviousPageCommand { get; }
        public ICommand NextPageCommand { get; }

        public VehicleViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            AddCommand = new RelayCommand(_ => MoDialogThemXe());
            EditCommand = new RelayCommand(p => MoDialogSuaXe(p as VehicleCardItem), p => p is VehicleCardItem);
            DetailCommand = new RelayCommand(p => MoDialogChiTietXe(p as VehicleCardItem), p => p is VehicleCardItem);
            ToggleMaintenanceCommand = new RelayCommand(p => ChuyenBaoTri(p as VehicleCardItem), p => p is VehicleCardItem);
            SoftDeleteCommand = new RelayCommand(p => XoaMemHoacKhoiPhucXe(p as VehicleCardItem), p => p is VehicleCardItem);
            DeleteCommand = new RelayCommand(p => XoaVinhVienXe(p as VehicleCardItem), p => p is VehicleCardItem);
            SelectSegmentCommand = new RelayCommand(p =>
            {
                if (p is string seg && !string.IsNullOrWhiteSpace(seg))
                {
                    SelectedSegment = seg;
                }
            });
            ClearDateFilterCommand = new RelayCommand(_ => XoaLocNgay());
            ResetFilterCommand = new RelayCommand(_ => DatLaiBoLoc());
            PreviousPageCommand = new RelayCommand(_ => TrangHienTai--, _ => TrangHienTai > 1);
            NextPageCommand = new RelayCommand(_ => TrangHienTai++, _ => TrangHienTai < TongSoTrang);

            LoadDuLieu();
        }

        // ============================================================
        // TẢI DỮ LIỆU, LỊCH BẬN & BỘ LỌC
        // ============================================================

        public void LoadDuLieu()
        {
            try
            {
                var dsXe = _vehicleService.LayTatCaXe();

                DanhSachXe.Clear();
                foreach (var xe in dsXe)
                {
                    DanhSachXe.Add(xe);
                }

                _tatCaXeItems = dsXe.Select(x => new VehicleCardItem(x)).ToList();

                TongSoXe = dsXe.Count;
                SoXeSanSang = dsXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiSanSang);
                SoXeDangThue = dsXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiDangThue);
                SoXeBaoTri = dsXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiBaoTri);

                if (CoLocNgay)
                {
                    _ = CapNhatLocTheoNgayAsync();
                }
                else
                {
                    _maXeKhaDungTheoNgay = null;
                    ApDungBoLocVaPhanTrang(resetVeTrangDau: false);
                }

                _ = TaiLichRanhChoDanhSachAsync(_tatCaXeItems);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.LoadDuLieu");
                StatusMessage = $"Lỗi tải danh sách xe: {ex.Message}";
            }
        }

        private async Task TaiLichRanhChoDanhSachAsync(List<VehicleCardItem> snapshot)
        {
            try
            {
                var ketQua = await Task.Run(async () =>
                {
                    var map = new Dictionary<int, string>();
                    using var context = new AppDbContext();
                    var rentalService = new RentalService(context);

                    await rentalService.GiaiPhongDonQuaHanAsync();
                    foreach (var item in snapshot)
                    {
                        map[item.MaXe] = await rentalService.LayChuoiLichRanhXeAsync(item.MaXe);
                    }
                    return map;
                });

                var dispatcher = Application.Current?.Dispatcher;
                if (dispatcher != null)
                {
                    await dispatcher.InvokeAsync(() =>
                    {
                        foreach (var item in snapshot)
                        {
                            if (ketQua.TryGetValue(item.MaXe, out string? lich))
                            {
                                item.LichRanhText = lich;
                            }
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.TaiLichRanhChoDanhSachAsync");
            }
        }

        private async Task CapNhatLocTheoNgayAsync()
        {
            try
            {
                if (!CoLocNgay)
                {
                    _maXeKhaDungTheoNgay = null;
                    ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
                    return;
                }

                DateTime tuNgay = (_filterTuNgay ?? _filterDenNgay)!.Value.Date.AddHours(8);
                DateTime denNgay = (_filterDenNgay ?? _filterTuNgay!.Value.AddDays(1)).Date.AddHours(8);
                if (denNgay <= tuNgay)
                {
                    denNgay = tuNgay.AddDays(1);
                }

                var khaDung = await Task.Run(async () =>
                {
                    using var context = new AppDbContext();
                    var rentalService = new RentalService(context);
                    var list = await rentalService.LayDanhSachXeKhaDungAsync(tuNgay, denNgay);
                    return list.Select(x => x.MaXe).ToHashSet();
                });

                _maXeKhaDungTheoNgay = khaDung;
                ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.CapNhatLocTheoNgayAsync");
                StatusMessage = $"Lỗi lọc xe theo ngày: {ex.Message}";
            }
        }

        private List<VehicleCardItem> LayDanhSachSauBoLoc()
        {
            IEnumerable<VehicleCardItem> query = _tatCaXeItems;

            if (!string.IsNullOrWhiteSpace(_searchText))
            {
                string kw = _searchText.Trim();
                query = query.Where(x =>
                    x.BienSo.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.TenXe.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.HangXe.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.PhanKhuc.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.LoaiNhienLieu.Contains(kw, StringComparison.OrdinalIgnoreCase)
                    || x.DungTichDongCo.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(_selectedSegment) && _selectedSegment != "Tất cả")
            {
                query = query.Where(x => x.PhanKhuc.Equals(_selectedSegment, StringComparison.OrdinalIgnoreCase));
            }

            query = _statusFilterIndex switch
            {
                1 => query.Where(x => x.TrangThaiVatLy == VehicleService.TrangThaiSanSang),
                2 => query.Where(x => x.TrangThaiVatLy == VehicleService.TrangThaiDangThue),
                3 => query.Where(x => x.TrangThaiVatLy == VehicleService.TrangThaiBaoTri),
                4 => query.Where(x => x.TrangThaiVatLy == VehicleService.TrangThaiNgungHoatDong),
                _ => query
            };

            if (CoLocNgay && _maXeKhaDungTheoNgay != null)
            {
                query = query.Where(x => _maXeKhaDungTheoNgay.Contains(x.MaXe));
            }

            return query.ToList();
        }

        private void ApDungBoLocVaPhanTrang(bool resetVeTrangDau)
        {
            var filtered = LayDanhSachSauBoLoc();
            TongSoTrang = Math.Max(1, (int)Math.Ceiling((double)filtered.Count / SoXeMoiTrang));

            if (resetVeTrangDau || _trangHienTai > TongSoTrang)
            {
                _trangHienTai = 1;
                OnPropertyChanged(nameof(TrangHienTai));
            }

            CapNhatTrangHienTai(filtered);
            OnPropertyChanged(nameof(CoBoLocDangBat));

            if (CoLocNgay)
            {
                DateTime tu = (_filterTuNgay ?? _filterDenNgay)!.Value.Date;
                DateTime den = (_filterDenNgay ?? _filterTuNgay!.Value.AddDays(1)).Date;
                if (den <= tu) den = tu.AddDays(1);
                StatusMessage = $"Đang lọc xe trống lịch (+24h đệm) từ {tu:dd/MM/yyyy} đến {den:dd/MM/yyyy} → {filtered.Count}/{TongSoXe} xe khả dụng.";
            }
            else
            {
                StatusMessage = $"Đã tải {TongSoXe} phương tiện (Sẵn sàng: {SoXeSanSang} · Đang thuê: {SoXeDangThue} · Bảo trì: {SoXeBaoTri}).";
            }

            CommandManager.InvalidateRequerySuggested();
        }

        private void CapNhatTrangHienTai(List<VehicleCardItem>? prefiltered = null)
        {
            var filtered = prefiltered ?? LayDanhSachSauBoLoc();
            int total = filtered.Count;

            var pageItems = filtered
                .Skip((_trangHienTai - 1) * SoXeMoiTrang)
                .Take(SoXeMoiTrang)
                .ToList();

            DanhSachXeHienThi = new ObservableCollection<VehicleCardItem>(pageItems);

            if (total == 0)
            {
                ThongTinTrang = "Không có phương tiện phù hợp";
            }
            else
            {
                int start = (_trangHienTai - 1) * SoXeMoiTrang + 1;
                int end = Math.Min(_trangHienTai * SoXeMoiTrang, total);
                ThongTinTrang = $"Hiển thị {start}–{end} / {total} phương tiện";
            }
        }

        private void XoaLocNgay()
        {
            _filterTuNgay = null;
            _filterDenNgay = null;
            _maXeKhaDungTheoNgay = null;
            OnPropertyChanged(nameof(FilterTuNgay));
            OnPropertyChanged(nameof(FilterDenNgay));
            OnPropertyChanged(nameof(CoLocNgay));
            ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
        }

        private void DatLaiBoLoc()
        {
            _searchText = string.Empty;
            _selectedSegment = "Tất cả";
            _statusFilterIndex = 0;
            _filterTuNgay = null;
            _filterDenNgay = null;
            _maXeKhaDungTheoNgay = null;

            OnPropertyChanged(nameof(SearchText));
            OnPropertyChanged(nameof(SelectedSegment));
            OnPropertyChanged(nameof(StatusFilterIndex));
            OnPropertyChanged(nameof(FilterTuNgay));
            OnPropertyChanged(nameof(FilterDenNgay));
            OnPropertyChanged(nameof(CoLocNgay));
            ApDungBoLocVaPhanTrang(resetVeTrangDau: true);
        }

        // ============================================================
        // CRUD DIALOGS & NGHIỆP VỤ BR-01
        // ============================================================

        private static VehicleDialog TaoVehicleDialogAnToan(Xe? xe, string? lichRanhText, VehicleDialogMode mode)
        {
            Window? owner = Application.Current?.Windows
                .OfType<Window>()
                .FirstOrDefault(w => w.IsLoaded && w.IsVisible && w.IsActive)
                ?? Application.Current?.Windows
                    .OfType<Window>()
                    .FirstOrDefault(w => w.IsLoaded && w.IsVisible);

            if (Application.Current != null && Application.Current.MainWindow == null && owner != null)
            {
                Application.Current.MainWindow = owner;
            }

            var dialog = new VehicleDialog(xe, lichRanhText, mode);
            if (owner != null && !ReferenceEquals(owner, dialog))
            {
                dialog.Owner = owner;
            }
            else
            {
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            return dialog;
        }

        private void MoDialogThemXe()
        {
            try
            {
                var dialog = TaoVehicleDialogAnToan(null, null, VehicleDialogMode.Add);
                if (dialog.ShowDialog() == true && dialog.KetQuaXe != null)
                {
                    if (_vehicleService.ThemXe(dialog.KetQuaXe, out string msg))
                    {
                        LoadDuLieu();
                        StatusMessage = msg;
                        MessageBox.Show(msg, "Thêm xe thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        StatusMessage = msg;
                        MessageBox.Show(msg, "Không thể thêm xe", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.MoDialogThemXe");
                MessageBox.Show($"Lỗi mở cửa sổ thêm xe: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MoDialogSuaXe(VehicleCardItem? item)
        {
            if (item == null) return;

            try
            {
                var dialog = TaoVehicleDialogAnToan(item.Xe, item.LichRanhText, VehicleDialogMode.Edit);
                if (dialog.ShowDialog() == true && dialog.KetQuaXe != null)
                {
                    if (_vehicleService.CapNhatXe(dialog.KetQuaXe, out string msg))
                    {
                        LoadDuLieu();
                        StatusMessage = msg;
                        MessageBox.Show(msg, "Cập nhật thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        StatusMessage = msg;
                        MessageBox.Show(msg, "Không thể cập nhật", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.MoDialogSuaXe");
                MessageBox.Show($"Lỗi mở cửa sổ sửa xe: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MoDialogChiTietXe(VehicleCardItem? item)
        {
            if (item == null) return;

            try
            {
                var dialog = TaoVehicleDialogAnToan(item.Xe, item.LichRanhText, VehicleDialogMode.Detail);
                dialog.ShowDialog();

                if (dialog.YeuCauChuyenSangSua)
                {
                    MoDialogSuaXe(item);
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleViewModel.MoDialogChiTietXe");
                MessageBox.Show($"Lỗi mở chi tiết xe: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ChuyenBaoTri(VehicleCardItem? item)
        {
            if (item == null) return;

            string hanhDong = item.TrangThaiVatLy == VehicleService.TrangThaiBaoTri
                ? $"xác nhận hoàn tất bảo trì cho xe {item.TenXe} ({item.BienSo}) và đưa về trạng thái Sẵn sàng"
                : $"chuyển xe {item.TenXe} ({item.BienSo}) sang trạng thái Bảo trì";

            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn {hanhDong}?",
                "Xác nhận trạng thái bảo trì",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            if (_vehicleService.ChuyenTrangThaiBaoTri(item.MaXe, out string msg))
            {
                LoadDuLieu();
                StatusMessage = msg;
            }
            else
            {
                StatusMessage = msg;
                MessageBox.Show(msg, "Thông báo nghiệp vụ (BR-01)", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void XoaMemHoacKhoiPhucXe(VehicleCardItem? item)
        {
            if (item == null) return;

            bool dangNgung = item.TrangThaiVatLy == VehicleService.TrangThaiNgungHoatDong;
            string tieuDe = dangNgung ? "Khôi phục phương tiện" : "Ngưng hoạt động (Xóa mềm BR-01)";
            string noiDung = dangNgung
                ? $"Khôi phục xe {item.TenXe} ({item.BienSo}) về trạng thái Sẵn sàng?"
                : $"Chuyển xe {item.TenXe} ({item.BienSo}) sang trạng thái Ngưng hoạt động?\nLịch sử hợp đồng cũ vẫn được bảo toàn theo quy tắc BR-01.";

            var confirm = MessageBox.Show(
                noiDung,
                tieuDe,
                MessageBoxButton.YesNo,
                dangNgung ? MessageBoxImage.Question : MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            if (_vehicleService.XoaMemXe(item.MaXe, out string msg))
            {
                LoadDuLieu();
                StatusMessage = msg;
            }
            else
            {
                StatusMessage = msg;
                MessageBox.Show(msg, "Không thể thực hiện (BR-01)", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void XoaVinhVienXe(VehicleCardItem? item)
        {
            if (item == null) return;

            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa vĩnh viễn xe {item.TenXe} ({item.BienSo})?\nLưu ý: Theo BR-01, hệ thống sẽ chặn nếu xe đang thuê hoặc đã có lịch sử đơn thuê.",
                "Xác nhận xóa phương tiện",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            if (_vehicleService.XoaXeVinhVien(item.MaXe, out string msg))
            {
                LoadDuLieu();
                StatusMessage = msg;
                MessageBox.Show(msg, "Xóa phương tiện thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                StatusMessage = msg;
                MessageBox.Show(msg, "Không thể xóa phương tiện (BR-01)", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
