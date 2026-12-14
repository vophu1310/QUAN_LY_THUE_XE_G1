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
    /// ViewModel màn hình Nhân viên duyệt hoặc từ chối các đơn đặt xe Online ở trạng thái 'ChoDuyet'.
    /// </summary>
    public class OrderApprovalViewModel : BaseViewModel
    {
        private const string NhanBlacklist = "[BLACKLIST]";
        private const string NhanCanhBao = "[CANH_BAO]";
        private const int ThoiGianGiuChoPhut = 30;

        public string TieuDe => "Duyệt đơn đặt xe Online";
        public string MoTa => "Kiểm tra hồ sơ khách hàng, cảnh báo [BLACKLIST] / [CANH_BAO], xác minh lịch xe khả dụng và duyệt giữ chỗ 30 phút.";

        // Danh sách đơn đang ở trạng thái ChoDuyet (cột trái DataGrid)
        public ObservableCollection<DonThue> DanhSachChoDuyet { get; } = new();

        // Lịch sử các đơn thuê trước đây của khách hàng thuộc đơn đang chọn (cột phải)
        public ObservableCollection<DonThue> LichSuThueCuaKhach { get; } = new();

        private DonThue? _donDuocChon;
        public DonThue? DonDuocChon
        {
            get => _donDuocChon;
            set
            {
                if (SetProperty(ref _donDuocChon, value))
                {
                    OnPropertyChanged(nameof(CoDonDuocChon));
                    OnPropertyChanged(nameof(KhongCoDonDuocChon));
                    CapNhatThongTinChiTietKhach();
                    LyDoTuChoi = string.Empty;

                    if (value != null)
                    {
                        _ = TaiLichSuThueCuaKhachAsync(value.MaKH, value.MaDon);
                    }
                    else
                    {
                        LichSuThueCuaKhach.Clear();
                        OnPropertyChanged(nameof(CoLichSuThue));
                        OnPropertyChanged(nameof(KhongCoLichSuThue));
                    }

                    // Yêu cầu WPF đánh giá lại CanExecute của nút Duyệt / Từ chối ngay lập tức
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public bool CoDonDuocChon => DonDuocChon != null;
        public bool KhongCoDonDuocChon => DonDuocChon == null;
        public bool CoLichSuThue => LichSuThueCuaKhach.Count > 0;
        public bool KhongCoLichSuThue => LichSuThueCuaKhach.Count == 0;

        // Trạng thái cảnh báo hồ sơ khách hàng (tách từ KhachHang.GhiChu)
        private bool _laKhachBlacklist;
        public bool LaKhachBlacklist
        {
            get => _laKhachBlacklist;
            private set => SetProperty(ref _laKhachBlacklist, value);
        }

        private bool _laKhachCanhBao;
        public bool LaKhachCanhBao
        {
            get => _laKhachCanhBao;
            private set => SetProperty(ref _laKhachCanhBao, value);
        }

        private bool _gplxHetHan;
        public bool GplxHetHan
        {
            get => _gplxHetHan;
            private set => SetProperty(ref _gplxHetHan, value);
        }

        // Giá trị dùng cho DataTrigger đổi màu Badge trên XAML: "BLACKLIST", "CANH_BAO", "BINH_THUONG"
        private string _loaiBadgeHoSo = "BINH_THUONG";
        public string LoaiBadgeHoSo
        {
            get => _loaiBadgeHoSo;
            private set => SetProperty(ref _loaiBadgeHoSo, value);
        }

        private string _nhanBadgeHoSo = "HỒ SƠ HỢP LỆ";
        public string NhanBadgeHoSo
        {
            get => _nhanBadgeHoSo;
            private set => SetProperty(ref _nhanBadgeHoSo, value);
        }

        private string _noiDungCanhBaoKhach = string.Empty;
        public string NoiDungCanhBaoKhach
        {
            get => _noiDungCanhBaoKhach;
            private set
            {
                if (SetProperty(ref _noiDungCanhBaoKhach, value))
                    OnPropertyChanged(nameof(CoCanhBaoKhach));
            }
        }
        public bool CoCanhBaoKhach => !string.IsNullOrWhiteSpace(NoiDungCanhBaoKhach);

        private string _ghiChuSach = "Không có ghi chú thêm.";
        public string GhiChuSach
        {
            get => _ghiChuSach;
            private set => SetProperty(ref _ghiChuSach, value);
        }

        // Ô nhập lý do từ chối trực tiếp trên panel chi tiết
        private string _lyDoTuChoi = string.Empty;
        public string LyDoTuChoi
        {
            get => _lyDoTuChoi;
            set => SetProperty(ref _lyDoTuChoi, value);
        }

        private bool _dangXuLy;
        public bool DangXuLy
        {
            get => _dangXuLy;
            private set
            {
                if (SetProperty(ref _dangXuLy, value))
                    CommandManager.InvalidateRequerySuggested();
            }
        }

        private string _thongBao = string.Empty;
        public string ThongBao
        {
            get => _thongBao;
            set
            {
                if (SetProperty(ref _thongBao, value))
                    OnPropertyChanged(nameof(CoThongBao));
            }
        }
        public bool CoThongBao => !string.IsNullOrWhiteSpace(ThongBao);

        private string _thongBaoLoi = string.Empty;
        public string ThongBaoLoi
        {
            get => _thongBaoLoi;
            set
            {
                if (SetProperty(ref _thongBaoLoi, value))
                    OnPropertyChanged(nameof(CoThongBaoLoi));
            }
        }
        public bool CoThongBaoLoi => !string.IsNullOrWhiteSpace(ThongBaoLoi);

        // Các Command gắn với nút trên XAML
        public ICommand LamMoiCommand { get; }
        public ICommand DuyetDonCommand { get; }
        public ICommand TuChoiDonCommand { get; }

        public OrderApprovalViewModel()
        {
            LamMoiCommand = new RelayCommand(
                async _ => await TaiDanhSachChoDuyetAsync(),
                _ => !DangXuLy);

            // Khóa nút Duyệt ngay khi chưa chọn đơn, đang xử lý hoặc khách hàng dính [BLACKLIST]
            DuyetDonCommand = new RelayCommand(
                async _ => await ThucHienDuyetDonAsync(),
                _ => !DangXuLy && DonDuocChon != null && !LaKhachBlacklist);

            TuChoiDonCommand = new RelayCommand(
                async _ => await ThucHienTuChoiDonAsync(),
                _ => !DangXuLy && DonDuocChon != null);

            _ = TaiDanhSachChoDuyetAsync();
        }

        /// <summary>
        /// Tải danh sách các đơn có TrangThai == "ChoDuyet" (sau khi giải phóng đơn quá hạn 30 phút).
        /// </summary>
        public async Task TaiDanhSachChoDuyetAsync()
        {
            try
            {
                DangXuLy = true;
                int? maDonDangChonTruocDo = DonDuocChon?.MaDon;

                using var context = new AppDbContext();
                var rentalService = new RentalService(context);
                await rentalService.GiaiPhongDonQuaHanAsync();

                var danhSach = await context.DonThues
                    .AsNoTracking()
                    .Include(d => d.KhachHang)
                    .Include(d => d.Xe)
                    .Where(d => d.TrangThai == "ChoDuyet")
                    .OrderByDescending(d => d.NgayTao)
                    .ToListAsync();

                DanhSachChoDuyet.Clear();
                foreach (var item in danhSach)
                {
                    DanhSachChoDuyet.Add(item);
                }

                // Tự động giữ lại dòng đang chọn nếu vẫn còn trong danh sách, ngược lại chọn dòng đầu tiên
                DonDuocChon = danhSach.FirstOrDefault(d => d.MaDon == maDonDangChonTruocDo)
                              ?? danhSach.FirstOrDefault();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "OrderApprovalViewModel.TaiDanhSachChoDuyetAsync");
                ThongBaoLoi = "Không thể tải danh sách đơn chờ duyệt từ cơ sở dữ liệu.";
            }
            finally
            {
                DangXuLy = false;
            }
        }

        /// <summary>
        /// Tách nhãn [BLACKLIST] / [CANH_BAO] trong KhachHang.GhiChu và kiểm tra hạn GPLX để hiển thị Badge.
        /// </summary>
        private void CapNhatThongTinChiTietKhach()
        {
            var kh = DonDuocChon?.KhachHang;
            if (kh == null)
            {
                LaKhachBlacklist = false;
                LaKhachCanhBao = false;
                GplxHetHan = false;
                LoaiBadgeHoSo = "BINH_THUONG";
                NhanBadgeHoSo = "HỒ SƠ HỢP LỆ";
                NoiDungCanhBaoKhach = string.Empty;
                GhiChuSach = "Không có ghi chú thêm.";
                return;
            }

            string ghiChu = kh.GhiChu ?? string.Empty;
            LaKhachBlacklist = ghiChu.Contains(NhanBlacklist, StringComparison.OrdinalIgnoreCase);
            LaKhachCanhBao = ghiChu.Contains(NhanCanhBao, StringComparison.OrdinalIgnoreCase);
            GplxHetHan = kh.HanGPLX.Date < DateTime.Today;

            // Tách nhãn ra khỏi ghi chú để phần nội dung chữ hiển thị gọn gàng hơn
            string sach = ghiChu
                .Replace(NhanBlacklist, string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace(NhanCanhBao, string.Empty, StringComparison.OrdinalIgnoreCase)
                .Trim(' ', '-', '|', ':', ';');
            GhiChuSach = string.IsNullOrWhiteSpace(sach) ? "Không có ghi chú thêm." : sach;

            var canhBaos = new List<string>();
            if (LaKhachBlacklist)
            {
                LoaiBadgeHoSo = "BLACKLIST";
                NhanBadgeHoSo = "BLACKLIST - CẤM THUÊ";
                canhBaos.Add("Khách hàng thuộc danh sách đen [BLACKLIST]. Hệ thống đã khóa nút Duyệt đơn — vui lòng từ chối đơn này.");
            }
            else if (LaKhachCanhBao)
            {
                LoaiBadgeHoSo = "CANH_BAO";
                NhanBadgeHoSo = "CẢNH BÁO HỒ SƠ";
                canhBaos.Add("Khách hàng có nhãn [CANH_BAO] trong hồ sơ. Nhân viên cần kiểm tra kỹ lịch sử thuê trước khi duyệt.");
            }
            else
            {
                LoaiBadgeHoSo = "BINH_THUONG";
                NhanBadgeHoSo = "HỒ SƠ HỢP LỆ";
            }

            if (GplxHetHan)
            {
                canhBaos.Add($"Giấy phép lái xe đã hết hạn từ ngày {kh.HanGPLX:dd/MM/yyyy}.");
            }

            NoiDungCanhBaoKhach = string.Join(Environment.NewLine, canhBaos);
        }

        /// <summary>
        /// Tải lịch sử các đơn thuê trước đây của khách hàng hiện tại để nhân viên đối chiếu.
        /// </summary>
        private async Task TaiLichSuThueCuaKhachAsync(int maKH, int maDonHienTai)
        {
            try
            {
                using var context = new AppDbContext();
                var lichSu = await context.DonThues
                    .AsNoTracking()
                    .Include(d => d.Xe)
                    .Where(d => d.MaKH == maKH && d.MaDon != maDonHienTai)
                    .OrderByDescending(d => d.NgayTao)
                    .ToListAsync();

                // Chống trường hợp người dùng click đổi dòng nhanh trước khi truy vấn cũ kịp trả về
                if (DonDuocChon?.MaKH != maKH)
                    return;

                LichSuThueCuaKhach.Clear();
                foreach (var item in lichSu)
                {
                    LichSuThueCuaKhach.Add(item);
                }

                OnPropertyChanged(nameof(CoLichSuThue));
                OnPropertyChanged(nameof(KhongCoLichSuThue));
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "OrderApprovalViewModel.TaiLichSuThueCuaKhachAsync");
            }
        }

        /// <summary>
        /// Nghiệp vụ Duyệt đơn: kiểm tra xe khả dụng qua RentalService, cập nhật ChoCoc + HanGiuCho 30 phút + ghi LogService.
        /// </summary>
        private async Task ThucHienDuyetDonAsync()
        {
            var don = DonDuocChon;
            if (don == null || DangXuLy)
                return;

            ThongBao = string.Empty;
            ThongBaoLoi = string.Empty;

            if (LaKhachBlacklist)
            {
                ThongBaoLoi = "Không thể duyệt đơn cho khách hàng đang bị gắn nhãn [BLACKLIST].";
                return;
            }

            try
            {
                DangXuLy = true;

                using var context = new AppDbContext();
                var rentalService = new RentalService(context);

                // Kiểm tra xe có khả dụng hay không (loại trừ chính đơn đang duyệt, vẫn tính 24h Buffer Day với các đơn khác)
                bool xeKhaDung = await rentalService.KiemTraXeKhaDungAsync(
                    don.MaXe,
                    don.NgayBatDau,
                    don.NgayKetThuc,
                    boQuaMaDon: don.MaDon);

                if (!xeKhaDung)
                {
                    ThongBaoLoi = $"Không thể duyệt đơn #{don.MaDon}: Xe {don.Xe?.BienSo} đã bị trùng lịch hoặc chưa đủ 24 giờ đệm dọn xe.";
                    return;
                }

                var donDb = await context.DonThues.FirstOrDefaultAsync(d => d.MaDon == don.MaDon);
                if (donDb == null || donDb.TrangThai != "ChoDuyet")
                {
                    ThongBaoLoi = $"Đơn #{don.MaDon} không còn ở trạng thái 'Chờ duyệt'. Danh sách sẽ được làm mới.";
                    await TaiDanhSachChoDuyetAsync();
                    return;
                }

                donDb.HanGiuCho = DateTime.Now.AddMinutes(ThoiGianGiuChoPhut);
                donDb.TrangThai = "ChoCoc";
                donDb.MaNhanVienDuyet = UserSession.CurrentTaiKhoan?.MaTK;

                await context.SaveChangesAsync();

                LogService.GhiNhatKy(
                    "DuyetDon",
                    $"DonThue #{donDb.MaDon}",
                    $"Duyệt đơn đặt xe {don.Xe?.BienSo} cho khách {don.KhachHang?.HoTen}, chuyển sang ChoCoc (hạn giữ chỗ đến {donDb.HanGiuCho:HH:mm dd/MM/yyyy}).");

                ThongBao = $"Đã duyệt đơn #{donDb.MaDon} thành công! Đơn chuyển sang 'Chờ cọc' với thời hạn giữ chỗ 30 phút.";
                await TaiDanhSachChoDuyetAsync();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "OrderApprovalViewModel.ThucHienDuyetDonAsync");
                ThongBaoLoi = "Có lỗi xảy ra khi duyệt đơn. Vui lòng thử lại.";
            }
            finally
            {
                DangXuLy = false;
            }
        }

        /// <summary>
        /// Nghiệp vụ Từ chối đơn: lưu LyDoHuyHoacTuChoi, chuyển TrangThai = "DaHuy", ghi LogService và làm mới danh sách.
        /// </summary>
        private async Task ThucHienTuChoiDonAsync()
        {
            var don = DonDuocChon;
            if (don == null || DangXuLy)
                return;

            ThongBao = string.Empty;
            ThongBaoLoi = string.Empty;

            if (string.IsNullOrWhiteSpace(LyDoTuChoi))
            {
                ThongBaoLoi = "Vui lòng nhập lý do từ chối đơn trước khi xác nhận.";
                return;
            }

            var xacNhan = MessageBox.Show(
                $"Bạn có chắc chắn muốn từ chối đơn #{don.MaDon} của khách {don.KhachHang?.HoTen}?\nLý do: {LyDoTuChoi.Trim()}",
                "Xác nhận từ chối đơn",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (xacNhan != MessageBoxResult.Yes)
                return;

            try
            {
                DangXuLy = true;

                using var context = new AppDbContext();
                var donDb = await context.DonThues.FirstOrDefaultAsync(d => d.MaDon == don.MaDon);
                if (donDb == null || donDb.TrangThai != "ChoDuyet")
                {
                    ThongBaoLoi = $"Đơn #{don.MaDon} không còn ở trạng thái 'Chờ duyệt'. Danh sách sẽ được làm mới.";
                    await TaiDanhSachChoDuyetAsync();
                    return;
                }

                donDb.TrangThai = "DaHuy";
                donDb.LyDoHuyHoacTuChoi = LyDoTuChoi.Trim();
                donDb.MaNhanVienDuyet = UserSession.CurrentTaiKhoan?.MaTK;

                await context.SaveChangesAsync();

                LogService.GhiNhatKy(
                    "TuChoiDon",
                    $"DonThue #{donDb.MaDon}",
                    $"Từ chối đơn #{donDb.MaDon} của khách {don.KhachHang?.HoTen}. Lý do: {donDb.LyDoHuyHoacTuChoi}");

                ThongBao = $"Đã từ chối đơn #{donDb.MaDon} (trạng thái 'Đã hủy').";
                LyDoTuChoi = string.Empty;
                await TaiDanhSachChoDuyetAsync();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "OrderApprovalViewModel.ThucHienTuChoiDonAsync");
                ThongBaoLoi = "Có lỗi xảy ra khi từ chối đơn. Vui lòng thử lại.";
            }
            finally
            {
                DangXuLy = false;
            }
        }
    }
}
