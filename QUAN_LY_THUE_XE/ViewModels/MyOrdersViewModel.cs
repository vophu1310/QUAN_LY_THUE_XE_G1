using System;
using System.Collections.ObjectModel;
using System.Linq;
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
    /// Màn hình Đơn của tôi phía Khách hàng: xem danh sách đơn, thanh toán VietQR cọc giữ chỗ 30% và hủy đơn theo BR-03.
    /// </summary>
    public class MyOrdersViewModel : BaseViewModel
    {
        // Thông tin tài khoản nhận tiền mặc định để tạo mã VietQR
        private const string VietQrBankId = "MB";
        private const string VietQrAccountNo = "0123456789";
        private const string VietQrAccountName = "ADMIN QUAN LY THUE XE G1";

        public string TieuDe => "Đơn đặt xe của tôi";
        public string MoTa => "Theo dõi trạng thái đơn thuê, thanh toán cọc giữ chỗ 30% qua VietQR và hủy đơn theo chính sách BR-03.";

        public ObservableCollection<DonThue> DanhSachDonCuaToi { get; } = new();

        public bool CoDonThue => DanhSachDonCuaToi.Count > 0;

        private string _statusMessage = string.Empty;
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        // Trạng thái Popup thanh toán VietQR
        private bool _isQrPopupOpen;
        public bool IsQrPopupOpen
        {
            get => _isQrPopupOpen;
            set => SetProperty(ref _isQrPopupOpen, value);
        }

        private DonThue? _donThanhToan;
        public DonThue? DonThanhToan
        {
            get => _donThanhToan;
            set => SetProperty(ref _donThanhToan, value);
        }

        private string _qrImageUrl = string.Empty;
        public string QrImageUrl
        {
            get => _qrImageUrl;
            set => SetProperty(ref _qrImageUrl, value);
        }

        private string _noiDungChuyenKhoan = string.Empty;
        public string NoiDungChuyenKhoan
        {
            get => _noiDungChuyenKhoan;
            set => SetProperty(ref _noiDungChuyenKhoan, value);
        }

        // Trạng thái Popup Hủy đơn (BR-03)
        private bool _isCancelPopupOpen;
        public bool IsCancelPopupOpen
        {
            get => _isCancelPopupOpen;
            set => SetProperty(ref _isCancelPopupOpen, value);
        }

        private DonThue? _donCanHuy;
        public DonThue? DonCanHuy
        {
            get => _donCanHuy;
            set => SetProperty(ref _donCanHuy, value);
        }

        private string _thongTinChinhSachHuy = string.Empty;
        public string ThongTinChinhSachHuy
        {
            get => _thongTinChinhSachHuy;
            set => SetProperty(ref _thongTinChinhSachHuy, value);
        }

        private string _lyDoHuy = string.Empty;
        public string LyDoHuy
        {
            get => _lyDoHuy;
            set => SetProperty(ref _lyDoHuy, value);
        }

        // Danh sách command gắn với nút Làm mới, Popup VietQR và Popup Hủy đơn
        public ICommand LamMoiCommand { get; }
        public ICommand MoThanhToanQrCommand { get; }
        public ICommand DongQrPopupCommand { get; }
        public ICommand XacNhanDaCocCommand { get; }
        public ICommand MoHuyDonCommand { get; }
        public ICommand DongHuyDonPopupCommand { get; }
        public ICommand XacNhanHuyDonCommand { get; }

        public MyOrdersViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            MoThanhToanQrCommand = new RelayCommand(param => MoThanhToanQr(param as DonThue));
            DongQrPopupCommand = new RelayCommand(_ => IsQrPopupOpen = false);
            XacNhanDaCocCommand = new RelayCommand(_ => XacNhanDaCoc());
            MoHuyDonCommand = new RelayCommand(param => MoHuyDon(param as DonThue));
            DongHuyDonPopupCommand = new RelayCommand(_ => IsCancelPopupOpen = false);
            XacNhanHuyDonCommand = new RelayCommand(_ => XacNhanHuyDon());

            LoadDuLieu();
        }

        // Tải lại danh sách đơn thuê của khách hàng đang đăng nhập từ DB
        public void LoadDuLieu()
        {
            try
            {
                DanhSachDonCuaToi.Clear();

                if (UserSession.CurrentKhachHang == null)
                {
                    OnPropertyChanged(nameof(CoDonThue));
                    StatusMessage = "Chưa xác định được tài khoản khách hàng đang đăng nhập.";
                    return;
                }

                using var context = new AppDbContext();
                var list = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.Xe)
                    .Where(d => d.MaKH == UserSession.CurrentKhachHang.MaKH)
                    .OrderByDescending(d => d.NgayTao)
                    .ToList();

                foreach (var item in list)
                    DanhSachDonCuaToi.Add(item);

                OnPropertyChanged(nameof(CoDonThue));
                StatusMessage = $"Đã tải {DanhSachDonCuaToi.Count} đơn đặt xe của bạn.";
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "MyOrdersViewModel.LoadDuLieu");
                StatusMessage = $"Lỗi tải danh sách đơn: {ex.Message}";
            }
        }

        // Mở popup VietQR cho đơn ở trạng thái ChoCoc với đúng số tiền TienCocGiuCho
        private void MoThanhToanQr(DonThue? don)
        {
            if (don == null || don.TrangThai != "ChoCoc")
                return;

            long soTienCoc = Math.Max(0, (long)Math.Round(don.TienCocGiuCho));
            string memo = $"COC DON {don.MaDon}";

            DonThanhToan = don;
            NoiDungChuyenKhoan = memo;
            QrImageUrl = $"https://img.vietqr.io/image/{VietQrBankId}-{VietQrAccountNo}-compact2.png" +
                         $"?amount={soTienCoc}" +
                         $"&addInfo={Uri.EscapeDataString(memo)}" +
                         $"&accountName={Uri.EscapeDataString(VietQrAccountName)}";
            IsQrPopupOpen = true;
        }

        // Xác nhận khách đã chuyển khoản: kiểm tra hạn giữ chỗ 30p, cập nhật TrangThai = DaCoc và ghi log
        private void XacNhanDaCoc()
        {
            if (DonThanhToan == null)
                return;

            try
            {
                using var context = new AppDbContext();
                var donDb = context.DonThues.FirstOrDefault(d => d.MaDon == DonThanhToan.MaDon);
                if (donDb == null)
                {
                    MessageBox.Show("Không tìm thấy đơn thuê cần xác nhận.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    IsQrPopupOpen = false;
                    return;
                }

                if (donDb.TrangThai != "ChoCoc")
                {
                    MessageBox.Show($"Đơn #{donDb.MaDon} hiện không ở trạng thái Chờ cọc.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    IsQrPopupOpen = false;
                    LoadDuLieu();
                    return;
                }

                // Nếu đơn đã quá hạn giữ chỗ 30 phút (Soft Lock) thì chuyển sang HetHan thay vì DaCoc
                if (donDb.HanGiuCho.HasValue && donDb.HanGiuCho.Value < DateTime.Now)
                {
                    donDb.TrangThai = "HetHan";
                    donDb.LyDoHuyHoacTuChoi = "Đơn đã quá thời hạn giữ chỗ 30 phút.";
                    context.SaveChanges();

                    IsQrPopupOpen = false;
                    LoadDuLieu();
                    MessageBox.Show($"Đơn #{donDb.MaDon} đã quá hạn giữ chỗ 30 phút nên không thể xác nhận cọc.", "Hết hạn giữ chỗ", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                donDb.TrangThai = "DaCoc";
                context.SaveChanges();

                LogService.GhiNhatKy(
                    "ThanhToanCocVietQR",
                    $"DonThue #{donDb.MaDon}",
                    $"Khách hàng xác nhận thanh toán cọc giữ chỗ {donDb.TienCocGiuCho:N0} đ qua VietQR, chuyển trạng thái sang DaCoc.");

                IsQrPopupOpen = false;
                LoadDuLieu();
                StatusMessage = $"Đã xác nhận thanh toán cọc giữ chỗ cho đơn #{donDb.MaDon} (Trạng thái: DaCoc).";
                MessageBox.Show($"Đã xác nhận thanh toán cọc đơn #{donDb.MaDon} thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "MyOrdersViewModel.XacNhanDaCoc");
                MessageBox.Show($"Lỗi khi xác nhận thanh toán cọc: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Mở popup xác nhận hủy đơn và tính sẵn mức hoàn/phạt theo quy định BR-03
        private void MoHuyDon(DonThue? don)
        {
            if (don == null)
                return;

            if (don.TrangThai != "ChoDuyet" && don.TrangThai != "ChoCoc" && don.TrangThai != "DaCoc")
            {
                MessageBox.Show("Chỉ có thể hủy các đơn ở trạng thái Chờ duyệt, Chờ cọc hoặc Đã cọc.", "Không thể hủy", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            DonCanHuy = don;
            LyDoHuy = string.Empty;

            if (don.TrangThai == "DaCoc")
            {
                decimal tienHoan = don.TienCocGiuCho * 0.70m;
                decimal tienPhat = don.TienCocGiuCho * 0.30m;
                ThongTinChinhSachHuy =
                    $"Đơn #{don.MaDon} đã đặt cọc ({don.TienCocGiuCho:N0} đ).\n" +
                    $"Theo quy định BR-03:\n" +
                    $"• Hoàn lại 70% tiền cọc: {tienHoan:N0} đ\n" +
                    $"• Phí phạt hủy đơn 30%: {tienPhat:N0} đ";
            }
            else
            {
                ThongTinChinhSachHuy =
                    $"Đơn #{don.MaDon} đang ở trạng thái {(don.TrangThai == "ChoDuyet" ? "Chờ duyệt" : "Chờ cọc")}.\n" +
                    $"Theo quy định BR-03: Hủy đơn miễn phí (0 đ phí phạt).";
            }

            IsCancelPopupOpen = true;
        }

        // Thực hiện hủy đơn: lưu lý do, đổi sang DaHuy, mở khóa lịch xe nếu cần và ghi log
        private void XacNhanHuyDon()
        {
            if (DonCanHuy == null)
                return;

            try
            {
                using var context = new AppDbContext();
                var donDb = context.DonThues.FirstOrDefault(d => d.MaDon == DonCanHuy.MaDon);
                if (donDb == null)
                {
                    MessageBox.Show("Không tìm thấy đơn thuê cần hủy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    IsCancelPopupOpen = false;
                    return;
                }

                if (donDb.TrangThai != "ChoDuyet" && donDb.TrangThai != "ChoCoc" && donDb.TrangThai != "DaCoc")
                {
                    MessageBox.Show($"Đơn #{donDb.MaDon} hiện không thể hủy (trạng thái: {donDb.TrangThai}).", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    IsCancelPopupOpen = false;
                    LoadDuLieu();
                    return;
                }

                string trangThaiCu = donDb.TrangThai;
                string lyDoNhap = string.IsNullOrWhiteSpace(LyDoHuy)
                    ? "Khách hàng yêu cầu hủy đơn"
                    : LyDoHuy.Trim();

                // Nếu đã cọc (DaCoc) thì ghi nhận hoàn 70% - phạt 30%; còn ChoDuyet/ChoCoc thì hủy miễn phí
                if (trangThaiCu == "DaCoc")
                {
                    decimal tienHoan = donDb.TienCocGiuCho * 0.70m;
                    decimal tienPhat = donDb.TienCocGiuCho * 0.30m;
                    donDb.LyDoHuyHoacTuChoi = $"{lyDoNhap} (BR-03: Hoàn 70% = {tienHoan:N0} đ, Phạt 30% = {tienPhat:N0} đ)";
                }
                else
                {
                    donDb.LyDoHuyHoacTuChoi = $"{lyDoNhap} (Hủy miễn phí)";
                }

                donDb.TrangThai = "DaHuy";

                // Mở khóa lịch xe: đưa Xe.TrangThaiVatLy về "SanSang" nếu xe không bảo trì/ngưng hoạt động và không còn đơn DangThue
                var xe = context.Xes.FirstOrDefault(x => x.MaXe == donDb.MaXe);
                if (xe != null && xe.TrangThaiVatLy != "BaoTri" && xe.TrangThaiVatLy != "NgungHoatDong")
                {
                    bool conDonDangThue = context.DonThues.Any(d => d.MaXe == xe.MaXe && d.MaDon != donDb.MaDon && d.TrangThai == "DangThue");
                    if (!conDonDangThue)
                    {
                        xe.TrangThaiVatLy = "SanSang";
                    }
                }

                context.SaveChanges();

                LogService.GhiNhatKy(
                    "HuyDonThue",
                    $"DonThue #{donDb.MaDon}",
                    $"Khách hàng hủy đơn #{donDb.MaDon} từ trạng thái {trangThaiCu} -> DaHuy. Lý do: {donDb.LyDoHuyHoacTuChoi}");

                IsCancelPopupOpen = false;
                LoadDuLieu();
                StatusMessage = $"Đã hủy đơn #{donDb.MaDon} và cập nhật lại lịch xe.";
                MessageBox.Show($"Đã hủy đơn #{donDb.MaDon} thành công.", "Đã hủy đơn", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "MyOrdersViewModel.XacNhanHuyDon");
                MessageBox.Show($"Lỗi khi hủy đơn: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
