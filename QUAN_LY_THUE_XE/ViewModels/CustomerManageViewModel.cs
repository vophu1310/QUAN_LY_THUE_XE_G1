using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Input;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;
using QUAN_LY_THUE_XE.Views;

namespace QUAN_LY_THUE_XE.ViewModels
{
    /// <summary>
    /// Item hiển thị cho từng dòng khách hàng trên DataGrid, bọc quanh Model KhachHang từ DB.
    /// </summary>
    public class CustomerRowItem
    {
        public KhachHang Model { get; }

        public CustomerRowItem(KhachHang model)
        {
            Model = model;
        }

        public int MaKH => Model.MaKH;
        public string HoTen => Model.HoTen;
        public string SoDienThoai => Model.SoDienThoai;
        public string CCCD => Model.CCCD;
        public string GPLX => Model.GPLX;
        public DateTime HanGPLX => Model.HanGPLX;
        public string DiaChi => Model.DiaChi;
        public string GhiChu => Model.GhiChu;

        private string TrimmedNote => (Model.GhiChu ?? string.Empty).TrimStart();

        private bool HasExplicitSafeTag =>
            TrimmedNote.StartsWith("[An toàn]", StringComparison.OrdinalIgnoreCase);

        private bool HasExplicitWarningTag =>
            TrimmedNote.StartsWith("[Cảnh báo]", StringComparison.OrdinalIgnoreCase);

        private bool HasExplicitBlacklistTag =>
            TrimmedNote.StartsWith("[Blacklist]", StringComparison.OrdinalIgnoreCase);

        public bool IsBlacklisted =>
            !HasExplicitSafeTag &&
            !HasExplicitWarningTag &&
            (HasExplicitBlacklistTag ||
             (!string.IsNullOrWhiteSpace(Model.GhiChu) &&
              (Model.GhiChu.Contains("blacklist", StringComparison.OrdinalIgnoreCase) ||
               Model.GhiChu.Contains("cấm", StringComparison.OrdinalIgnoreCase))));

        public bool IsWarning =>
            !HasExplicitSafeTag &&
            !IsBlacklisted &&
            (HasExplicitWarningTag ||
             Model.HanGPLX.Date < DateTime.Today ||
             (!string.IsNullOrWhiteSpace(Model.GhiChu) &&
              (Model.GhiChu.Contains("cảnh báo", StringComparison.OrdinalIgnoreCase) ||
               Model.GhiChu.Contains("nợ xấu", StringComparison.OrdinalIgnoreCase) ||
               Model.GhiChu.Contains("vi phạm", StringComparison.OrdinalIgnoreCase))));
    }

    /// <summary>
    /// ViewModel Quản lý Khách hàng — kết nối trực tiếp CSDL qua CustomerService (AppDbContext).
    /// </summary>
    public class CustomerManageViewModel : BaseViewModel
    {
        private const int PageSize = 10;
        private readonly CustomerService _customerService = new();
        private List<CustomerRowItem> _allCustomers = new();

        public string TieuDe => "Quản lý Khách hàng";
        public string MoTa => "Phân công cho: Hoàng • Phát triển CRUD khách hàng qua AddCustomerDialog, tìm kiếm theo CCCD/SĐT, validation 2 lớp và xem lịch sử đơn thuê.";

        public ObservableCollection<CustomerRowItem> DanhSachKhachHang { get; } = new();
        public ObservableCollection<DonThue> LichSuThueCuaKhach { get; } = new();

        private CustomerRowItem? _selectedCustomer;
        public CustomerRowItem? SelectedCustomer
        {
            get => _selectedCustomer;
            set
            {
                if (SetProperty(ref _selectedCustomer, value))
                {
                    OnPropertyChanged(nameof(TenKhachDangChon));
                    LoadLichSuThue(value);
                }
            }
        }

        public string TenKhachDangChon => SelectedCustomer != null
            ? $"{SelectedCustomer.HoTen} (KH{SelectedCustomer.MaKH:D3})"
            : "Chưa chọn khách hàng";

        public bool CoLichSuThue => LichSuThueCuaKhach.Count > 0;

        public string ThongBaoLichSu => SelectedCustomer == null
            ? "Chọn một khách hàng ở bảng trên để xem lịch sử các đơn đã thuê."
            : CoLichSuThue
                ? $"{LichSuThueCuaKhach.Count} đơn thuê"
                : $"Khách hàng {SelectedCustomer.HoTen} chưa có lịch sử đơn thuê xe nào.";

        private string _searchText = string.Empty;
        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetProperty(ref _searchText, value))
                {
                    _trangHienTai = 1;
                    OnPropertyChanged(nameof(TrangHienTai));
                    ApplyFilterAndPagination();
                }
            }
        }

        private int _statusFilterIndex;
        public int StatusFilterIndex
        {
            get => _statusFilterIndex;
            set
            {
                if (SetProperty(ref _statusFilterIndex, value))
                {
                    _trangHienTai = 1;
                    OnPropertyChanged(nameof(TrangHienTai));
                    ApplyFilterAndPagination();
                }
            }
        }

        private int _tongSoKhachHang;
        public int TongSoKhachHang
        {
            get => _tongSoKhachHang;
            set => SetProperty(ref _tongSoKhachHang, value);
        }

        private int _soKhachAnToan;
        public int SoKhachAnToan
        {
            get => _soKhachAnToan;
            set => SetProperty(ref _soKhachAnToan, value);
        }

        private int _soKhachCanhBao;
        public int SoKhachCanhBao
        {
            get => _soKhachCanhBao;
            set => SetProperty(ref _soKhachCanhBao, value);
        }

        private int _soKhachBlacklist;
        public int SoKhachBlacklist
        {
            get => _soKhachBlacklist;
            set => SetProperty(ref _soKhachBlacklist, value);
        }

        private int _trangHienTai = 1;
        public int TrangHienTai
        {
            get => _trangHienTai;
            set
            {
                if (SetProperty(ref _trangHienTai, value))
                {
                    ApplyFilterAndPagination();
                }
            }
        }

        private int _tongSoTrang = 1;
        public int TongSoTrang
        {
            get => _tongSoTrang;
            set => SetProperty(ref _tongSoTrang, value);
        }

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        public ICommand LamMoiCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand HistoryCommand { get; }
        public ICommand PreviousPageCommand { get; }
        public ICommand NextPageCommand { get; }

        public CustomerManageViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            AddCommand = new RelayCommand(_ => ThemKhachHang());
            EditCommand = new RelayCommand(param => SuaKhachHang(param as CustomerRowItem ?? SelectedCustomer));
            DeleteCommand = new RelayCommand(param => XoaKhachHang(param as CustomerRowItem ?? SelectedCustomer));
            HistoryCommand = new RelayCommand(param => XemLichSuKhachHang(param as CustomerRowItem ?? SelectedCustomer));
            PreviousPageCommand = new RelayCommand(_ =>
            {
                if (TrangHienTai > 1) TrangHienTai--;
            });
            NextPageCommand = new RelayCommand(_ =>
            {
                if (TrangHienTai < TongSoTrang) TrangHienTai++;
            });

            LoadDuLieu();
        }

        public void LoadDuLieu()
        {
            try
            {
                var ds = _customerService.LayTatCaKhachHang();
                _allCustomers = ds.Select(kh => new CustomerRowItem(kh)).ToList();

                TongSoKhachHang = _allCustomers.Count;
                SoKhachBlacklist = _allCustomers.Count(c => c.IsBlacklisted);
                SoKhachCanhBao = _allCustomers.Count(c => c.IsWarning);
                SoKhachAnToan = TongSoKhachHang - SoKhachBlacklist - SoKhachCanhBao;

                ApplyFilterAndPagination();
                LoadLichSuThue(SelectedCustomer);
                StatusMessage = $"Đã tải {TongSoKhachHang} khách hàng từ cơ sở dữ liệu.";
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "CustomerManageViewModel.LoadDuLieu");
                StatusMessage = $"Lỗi tải dữ liệu khách hàng: {ex.Message}";
            }
        }

        private void ApplyFilterAndPagination()
        {
            IEnumerable<CustomerRowItem> query = _allCustomers;

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string kw = SearchText.Trim();
                query = query.Where(c =>
                    c.HoTen.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    c.SoDienThoai.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    c.CCCD.Contains(kw, StringComparison.OrdinalIgnoreCase));
            }

            if (StatusFilterIndex == 1)
            {
                query = query.Where(c => !c.IsBlacklisted && !c.IsWarning);
            }
            else if (StatusFilterIndex == 2)
            {
                query = query.Where(c => c.IsWarning);
            }
            else if (StatusFilterIndex == 3)
            {
                query = query.Where(c => c.IsBlacklisted);
            }

            var filtered = query.ToList();
            TongSoTrang = Math.Max(1, (int)Math.Ceiling(filtered.Count / (double)PageSize));
            if (_trangHienTai > TongSoTrang)
            {
                _trangHienTai = TongSoTrang;
                OnPropertyChanged(nameof(TrangHienTai));
            }

            var pageItems = filtered
                .Skip((_trangHienTai - 1) * PageSize)
                .Take(PageSize)
                .ToList();

            DanhSachKhachHang.Clear();
            foreach (var item in pageItems)
            {
                DanhSachKhachHang.Add(item);
            }
        }

        private void ThemKhachHang()
        {
            var dialog = new AddCustomerDialog(new KhachHang(), isEditMode: false);
            var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsVisible && w != dialog);
            if (owner != null) dialog.Owner = owner;

            if (dialog.ShowDialog() != true)
                return;

            if (_customerService.ThemKhachHang(dialog.KhachHangMoi, out string thongBao))
            {
                LoadDuLieu();
                StatusMessage = thongBao;
            }
            else
            {
                MessageBox.Show(thongBao, "Không thể thêm khách hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusMessage = thongBao;
            }
        }

        private void SuaKhachHang(CustomerRowItem? item)
        {
            if (item == null)
            {
                MessageBox.Show("Vui lòng chọn khách hàng cần chỉnh sửa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var editCopy = new KhachHang
            {
                MaKH = item.Model.MaKH,
                MaTK = item.Model.MaTK,
                HoTen = item.Model.HoTen,
                CCCD = item.Model.CCCD,
                SoDienThoai = item.Model.SoDienThoai,
                GPLX = item.Model.GPLX,
                HanGPLX = item.Model.HanGPLX,
                DiaChi = item.Model.DiaChi,
                GhiChu = item.Model.GhiChu
            };

            var dialog = new AddCustomerDialog(editCopy, isEditMode: true);
            var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsVisible && w != dialog);
            if (owner != null) dialog.Owner = owner;

            if (dialog.ShowDialog() != true)
                return;

            if (_customerService.CapNhatKhachHang(dialog.KhachHangMoi, out string thongBao))
            {
                LoadDuLieu();
                StatusMessage = thongBao;
            }
            else
            {
                MessageBox.Show(thongBao, "Không thể cập nhật khách hàng", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusMessage = thongBao;
            }
        }

        private void XoaKhachHang(CustomerRowItem? item)
        {
            if (item == null)
            {
                MessageBox.Show("Vui lòng chọn khách hàng cần xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn xóa khách hàng '{item.HoTen}' (CCCD: {item.CCCD})?",
                "Xác nhận xóa khách hàng",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes)
                return;

            if (_customerService.XoaKhachHang(item.MaKH, out string thongBao))
            {
                SelectedCustomer = null;
                LoadDuLieu();
                StatusMessage = thongBao;
            }
            else
            {
                MessageBox.Show(thongBao, "Không thể xóa khách hàng đã có lịch sử hợp đồng thuê xe.", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusMessage = thongBao;
            }
        }

        private void LoadLichSuThue(CustomerRowItem? customer)
        {
            LichSuThueCuaKhach.Clear();

            if (customer != null)
            {
                var lichSu = _customerService.LayLichSuThueTheoKhachHang(customer.MaKH);
                foreach (var don in lichSu)
                {
                    LichSuThueCuaKhach.Add(don);
                }
            }

            OnPropertyChanged(nameof(CoLichSuThue));
            OnPropertyChanged(nameof(ThongBaoLichSu));
        }

        private void XemLichSuKhachHang(CustomerRowItem? item)
        {
            if (item == null)
                return;

            var lichSu = _customerService.LayLichSuThueTheoKhachHang(item.MaKH);
            if (lichSu.Count == 0)
            {
                MessageBox.Show(
                    $"Khách hàng {item.HoTen} chưa có lịch sử đơn thuê xe nào.",
                    "Lịch sử thuê xe",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Lịch sử thuê xe của {item.HoTen} ({lichSu.Count} đơn):");
            sb.AppendLine();

            foreach (var don in lichSu.Take(10))
            {
                string tenXe = don.Xe != null ? $"{don.Xe.HangXe} {don.Xe.TenXe} ({don.Xe.BienSo})" : $"Xe #{don.MaXe}";
                decimal tongDuKien = don.TienThueDuKien + don.TienVAT;
                sb.AppendLine($"• Đơn #{don.MaDon} | {tenXe}");
                sb.AppendLine($"  {don.NgayBatDau:dd/MM/yyyy} → {don.NgayKetThuc:dd/MM/yyyy} | {don.TrangThai} | {tongDuKien:N0} đ");
            }

            if (lichSu.Count > 10)
            {
                sb.AppendLine($"... và {lichSu.Count - 10} đơn khác.");
            }

            MessageBox.Show(sb.ToString(), "Lịch sử khách hàng", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
