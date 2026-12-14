using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class HandoverViewModel : BaseViewModel
    {
        private const decimal DonGiaVuotKm = 5000m;     // 5.000đ / km vượt giới hạn
        private const decimal DonGiaThieuXangMoiPhanTram = 15000m; // 15.000đ / 1% xăng thiếu

        public string TieuDe => "Biên bản Giao / Nhận xe & Quyết toán";
        public string MoTa => "Thu tiền cọc nhận xe, ghi nhận ODO & mức xăng, tính phụ phí phát sinh, xuất hóa đơn và in PDF.";

        // ============================================================
        // 1. QUẢN LÝ TAB (0: Giao xe, 1: Nhận xe & Quyết toán, 2: Lịch sử biên bản)
        // ============================================================
        private int _tabDangChon;
        public int TabDangChon
        {
            get => _tabDangChon;
            set => SetProperty(ref _tabDangChon, value);
        }

        // ============================================================
        // 2. DANH SÁCH DỮ LIỆU
        // ============================================================
        public ObservableCollection<DonThue> DanhSachChoGiao { get; } = new();
        public ObservableCollection<DonThue> DanhSachDangThue { get; } = new();
        public ObservableCollection<BienBanGiaoNhan> DanhSachBienBan { get; } = new();
        public ObservableCollection<PhuPhi> DanhSachPhuPhiTam { get; } = new();

        public string[] CacLoaiPhuPhi { get; } = { "VuotKm", "ThieuXang", "VeSinh", "HuHong", "TreGio" };
        public string[] CacPhuongThucThanhToan { get; } = { "ChuyenKhoan", "TienMat", "QuetThe" };

        // ============================================================
        // 3. THÔNG BÁO
        // ============================================================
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

        // ============================================================
        // 4. THUỘC TÍNH TAB GIAO XE
        // ============================================================
        private DonThue? _donChonGiao;
        public DonThue? DonChonGiao
        {
            get => _donChonGiao;
            set
            {
                if (SetProperty(ref _donChonGiao, value))
                {
                    OnPropertyChanged(nameof(CoDonChonGiao));
                    if (value != null)
                    {
                        SoKmGiao = value.Xe?.SoKmHienTai ?? 0;
                        MucXangGiao = 100;
                        TienCocNhanXeGiao = value.TienCocNhanXe > 0 ? value.TienCocNhanXe : 15000000m;
                        TinhTrangNgoaiThatGiao = "Xe sạch sẽ, ngoại thất nguyên vẹn, đủ giấy tờ & phụ kiện";
                        GhiChuGiao = string.Empty;
                    }
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }
        public bool CoDonChonGiao => DonChonGiao != null;

        private int _soKmGiao;
        public int SoKmGiao
        {
            get => _soKmGiao;
            set => SetProperty(ref _soKmGiao, value);
        }

        private int _mucXangGiao = 100;
        public int MucXangGiao
        {
            get => _mucXangGiao;
            set => SetProperty(ref _mucXangGiao, value);
        }

        private decimal _tienCocNhanXeGiao = 15000000m;
        public decimal TienCocNhanXeGiao
        {
            get => _tienCocNhanXeGiao;
            set => SetProperty(ref _tienCocNhanXeGiao, value);
        }

        private string _tinhTrangNgoaiThatGiao = string.Empty;
        public string TinhTrangNgoaiThatGiao
        {
            get => _tinhTrangNgoaiThatGiao;
            set => SetProperty(ref _tinhTrangNgoaiThatGiao, value);
        }

        private string _ghiChuGiao = string.Empty;
        public string GhiChuGiao
        {
            get => _ghiChuGiao;
            set => SetProperty(ref _ghiChuGiao, value);
        }

        // ============================================================
        // 5. THUỘC TÍNH TAB NHẬN XE & QUYẾT TOÁN
        // ============================================================
        private DonThue? _donChonNhan;
        public DonThue? DonChonNhan
        {
            get => _donChonNhan;
            set
            {
                if (SetProperty(ref _donChonNhan, value))
                {
                    OnPropertyChanged(nameof(CoDonChonNhan));
                    NapThongTinNhanXe(value);
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }
        public bool CoDonChonNhan => DonChonNhan != null;

        private int _soKmLucGiao;
        public int SoKmLucGiao
        {
            get => _soKmLucGiao;
            set { if (SetProperty(ref _soKmLucGiao, value)) CapNhatThongKeQuyetToan(); }
        }

        private int _mucXangLucGiao = 100;
        public int MucXangLucGiao
        {
            get => _mucXangLucGiao;
            set { if (SetProperty(ref _mucXangLucGiao, value)) CapNhatThongKeQuyetToan(); }
        }

        private int _soKmNhan;
        public int SoKmNhan
        {
            get => _soKmNhan;
            set { if (SetProperty(ref _soKmNhan, value)) CapNhatThongKeQuyetToan(); }
        }

        private int _mucXangNhan = 100;
        public int MucXangNhan
        {
            get => _mucXangNhan;
            set { if (SetProperty(ref _mucXangNhan, value)) CapNhatThongKeQuyetToan(); }
        }

        private string _tinhTrangNgoaiThatNhan = "Nguyên vẹn, không hư hỏng mới";
        public string TinhTrangNgoaiThatNhan
        {
            get => _tinhTrangNgoaiThatNhan;
            set => SetProperty(ref _tinhTrangNgoaiThatNhan, value);
        }

        private string _ghiChuNhan = string.Empty;
        public string GhiChuNhan
        {
            get => _ghiChuNhan;
            set => SetProperty(ref _ghiChuNhan, value);
        }

        // Nhập phụ phí mới
        private string _loaiPhuPhiMoi = "VuotKm";
        public string LoaiPhuPhiMoi
        {
            get => _loaiPhuPhiMoi;
            set => SetProperty(ref _loaiPhuPhiMoi, value);
        }

        private decimal _soTienPhuPhiMoi;
        public decimal SoTienPhuPhiMoi
        {
            get => _soTienPhuPhiMoi;
            set => SetProperty(ref _soTienPhuPhiMoi, value);
        }

        private string _moTaPhuPhiMoi = string.Empty;
        public string MoTaPhuPhiMoi
        {
            get => _moTaPhuPhiMoi;
            set => SetProperty(ref _moTaPhuPhiMoi, value);
        }

        private string _phuongThucThanhToan = "ChuyenKhoan";
        public string PhuongThucThanhToan
        {
            get => _phuongThucThanhToan;
            set => SetProperty(ref _phuongThucThanhToan, value);
        }

        // Các chỉ số quyết toán tự động
        public int SoNgayThueDonNhan => DonChonNhan == null
            ? 0
            : Math.Max(1, (int)(DonChonNhan.NgayKetThuc.Date - DonChonNhan.NgayBatDau.Date).TotalDays);

        public int GioiHanKmChoPhep => DonChonNhan == null
            ? 0
            : SoNgayThueDonNhan * (DonChonNhan.Xe?.GioiHanKmNgay > 0 ? DonChonNhan.Xe.GioiHanKmNgay : 300);

        public int SoKmDaDi => Math.Max(0, SoKmNhan - SoKmLucGiao);
        public int SoKmVuot => Math.Max(0, SoKmDaDi - GioiHanKmChoPhep);
        public int PhanTramXangThieu => Math.Max(0, MucXangLucGiao - MucXangNhan);

        public decimal TienThueThucTe => DonChonNhan?.TienThueDuKien ?? 0m;
        public decimal TongPhuPhi => DanhSachPhuPhiTam.Sum(p => p.SoTien);
        public decimal TienCocGiuChoDaTru => DonChonNhan?.TienCocGiuCho ?? 0m;
        public decimal SoTienThanhToanCuoi => Math.Max(0m, TienThueThucTe + TongPhuPhi - TienCocGiuChoDaTru);
        public decimal TienCocNhanXeHoanLai => DonChonNhan?.TienCocNhanXe ?? 0m;

        // ============================================================
        // 6. COMMANDS
        // ============================================================
        public ICommand ChonTabCommand { get; }
        public ICommand LamMoiCommand { get; }
        public ICommand XacNhanGiaoXeCommand { get; }
        public ICommand ThemPhuPhiCommand { get; }
        public ICommand XoaPhuPhiCommand { get; }
        public ICommand TuDongTinhPhuPhiCommand { get; }
        public ICommand XacNhanNhanXeQuyetToanCommand { get; }
        public ICommand InPdfQuyetToanCommand { get; }

        public HandoverViewModel()
        {
            ChonTabCommand = new RelayCommand(p =>
            {
                if (p != null && int.TryParse(p.ToString(), out int idx))
                    TabDangChon = idx;
            });

            LamMoiCommand = new RelayCommand(_ => LoadDuLieu());
            XacNhanGiaoXeCommand = new RelayCommand(_ => ThucHienGiaoXe(), _ => DonChonGiao != null);
            ThemPhuPhiCommand = new RelayCommand(_ => ThemPhuPhi(), _ => DonChonNhan != null);
            XoaPhuPhiCommand = new RelayCommand(p => XoaPhuPhi(p as PhuPhi));
            TuDongTinhPhuPhiCommand = new RelayCommand(_ => TuDongTinhPhuPhi(), _ => DonChonNhan != null);
            XacNhanNhanXeQuyetToanCommand = new RelayCommand(_ => ThucHienNhanXeVaQuyetToan(), _ => DonChonNhan != null);
            InPdfQuyetToanCommand = new RelayCommand(_ => InBienBanVaHoaDonPdf(), _ => DonChonNhan != null);

            LoadDuLieu();
        }

        public void LoadDuLieu()
        {
            ThongBaoLoi = string.Empty;
            try
            {
                using var context = new AppDbContext();

                var dsChoGiao = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.KhachHang)
                    .Include(d => d.Xe)
                    .Where(d => d.TrangThai == "DaCoc")
                    .OrderBy(d => d.NgayBatDau)
                    .ToList();

                DanhSachChoGiao.Clear();
                foreach (var d in dsChoGiao)
                    DanhSachChoGiao.Add(d);

                var dsDangThue = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.KhachHang)
                    .Include(d => d.Xe)
                    .Include(d => d.DanhSachBienBan)
                    .Where(d => d.TrangThai == "DangThue")
                    .OrderBy(d => d.NgayKetThuc)
                    .ToList();

                DanhSachDangThue.Clear();
                foreach (var d in dsDangThue)
                    DanhSachDangThue.Add(d);

                var dsBienBan = context.BienBanGiaoNhans
                    .AsNoTracking()
                    .Include(b => b.DonThue).ThenInclude(d => d.KhachHang)
                    .Include(b => b.DonThue).ThenInclude(d => d.Xe)
                    .Include(b => b.NhanVienThucHien)
                    .OrderByDescending(b => b.ThoiGian)
                    .Take(100)
                    .ToList();

                DanhSachBienBan.Clear();
                foreach (var bb in dsBienBan)
                    DanhSachBienBan.Add(bb);

                DonChonGiao = DanhSachChoGiao.FirstOrDefault();
                DonChonNhan = DanhSachDangThue.FirstOrDefault();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "HandoverViewModel.LoadDuLieu");
                ThongBaoLoi = $"Không thể tải dữ liệu Giao / Nhận xe: {ex.Message}";
            }
        }

        private void NapThongTinNhanXe(DonThue? don)
        {
            DanhSachPhuPhiTam.Clear();
            if (don == null)
            {
                SoKmLucGiao = 0;
                MucXangLucGiao = 100;
                SoKmNhan = 0;
                MucXangNhan = 100;
                CapNhatThongKeQuyetToan();
                return;
            }

            var bbGiao = don.DanhSachBienBan?
                .Where(b => b.LoaiBienBan == "GiaoXe")
                .OrderByDescending(b => b.ThoiGian)
                .FirstOrDefault();

            SoKmLucGiao = bbGiao?.SoKm ?? don.Xe?.SoKmHienTai ?? 0;
            MucXangLucGiao = bbGiao?.MucXangPhanTram ?? 100;
            SoKmNhan = SoKmLucGiao;
            MucXangNhan = MucXangLucGiao;
            TinhTrangNgoaiThatNhan = "Nguyên vẹn, không trầy xước mới";
            GhiChuNhan = string.Empty;

            CapNhatThongKeQuyetToan();
        }

        private void CapNhatThongKeQuyetToan()
        {
            OnPropertyChanged(nameof(SoNgayThueDonNhan));
            OnPropertyChanged(nameof(GioiHanKmChoPhep));
            OnPropertyChanged(nameof(SoKmDaDi));
            OnPropertyChanged(nameof(SoKmVuot));
            OnPropertyChanged(nameof(PhanTramXangThieu));
            OnPropertyChanged(nameof(TienThueThucTe));
            OnPropertyChanged(nameof(TongPhuPhi));
            OnPropertyChanged(nameof(TienCocGiuChoDaTru));
            OnPropertyChanged(nameof(SoTienThanhToanCuoi));
            OnPropertyChanged(nameof(TienCocNhanXeHoanLai));
        }

        private void ThucHienGiaoXe()
        {
            ThongBao = string.Empty;
            ThongBaoLoi = string.Empty;

            if (DonChonGiao == null) return;

            if (SoKmGiao < 0)
            {
                ThongBaoLoi = "Số ODO lúc giao xe không hợp lệ.";
                return;
            }

            if (MucXangGiao < 0 || MucXangGiao > 100)
            {
                ThongBaoLoi = "Mức xăng phải nằm trong khoảng 0% - 100%.";
                return;
            }

            if (TienCocNhanXeGiao < 0)
            {
                ThongBaoLoi = "Tiền cọc nhận xe không được âm.";
                return;
            }

            var confirm = MessageBox.Show(
                $"Xác nhận lập Biên bản GIAO XE cho đơn #{DonChonGiao.MaDon}?\n\n" +
                $"• Khách hàng: {DonChonGiao.KhachHang?.HoTen}\n" +
                $"• Xe: {DonChonGiao.Xe?.TenXe} ({DonChonGiao.Xe?.BienSo})\n" +
                $"• Tiền cọc nhận xe đã thu: {TienCocNhanXeGiao:N0} đ\n" +
                $"• ODO lúc giao: {SoKmGiao:N0} km | Mức xăng: {MucXangGiao}%",
                "Xác nhận Giao xe",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using var context = new AppDbContext();
                using var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable);

                var don = context.DonThues.Include(d => d.Xe).FirstOrDefault(d => d.MaDon == DonChonGiao.MaDon);
                if (don == null || don.TrangThai != "DaCoc")
                {
                    transaction.Rollback();
                    ThongBaoLoi = "Đơn hàng không còn ở trạng thái 'DaCoc'. Vui lòng làm mới danh sách.";
                    LoadDuLieu();
                    return;
                }

                var bienBan = new BienBanGiaoNhan
                {
                    MaDon = don.MaDon,
                    LoaiBienBan = "GiaoXe",
                    ThoiGian = DateTime.Now,
                    SoKm = SoKmGiao,
                    MucXangPhanTram = MucXangGiao,
                    TinhTrangNgoaiThat = TinhTrangNgoaiThatGiao.Trim(),
                    GhiChu = GhiChuGiao.Trim(),
                    MaNhanVienThucHien = UserSession.CurrentTaiKhoan?.MaTK
                };

                context.BienBanGiaoNhans.Add(bienBan);

                don.TrangThai = "DangThue";
                don.TienCocNhanXe = TienCocNhanXeGiao;

                if (don.Xe != null)
                {
                    don.Xe.TrangThaiVatLy = "DangThue";
                    don.Xe.SoKmHienTai = SoKmGiao;
                }

                context.SaveChanges();
                transaction.Commit();

                LogService.GhiNhatKy(
                    "GiaoXe",
                    $"DonThue #{don.MaDon}",
                    $"Lập biên bản giao xe {don.Xe?.BienSo}, ODO={SoKmGiao} km, xăng={MucXangGiao}%, cọc nhận xe={TienCocNhanXeGiao:N0}đ");

                ThongBao = $"✅ Đã lập Biên bản Giao xe cho đơn #{don.MaDon}. Xe đã chuyển sang trạng thái 'DangThue'.";
                LoadDuLieu();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "HandoverViewModel.ThucHienGiaoXe");
                ThongBaoLoi = $"Lỗi khi lưu biên bản giao xe: {ex.Message}";
            }
        }

        private void ThemPhuPhi()
        {
            ThongBaoLoi = string.Empty;
            if (SoTienPhuPhiMoi <= 0)
            {
                ThongBaoLoi = "Số tiền phụ phí phải lớn hơn 0.";
                return;
            }

            DanhSachPhuPhiTam.Add(new PhuPhi
            {
                MaDon = DonChonNhan?.MaDon ?? 0,
                LoaiPhuPhi = LoaiPhuPhiMoi,
                SoTien = SoTienPhuPhiMoi,
                MoTa = string.IsNullOrWhiteSpace(MoTaPhuPhiMoi) ? $"Phụ phí {LoaiPhuPhiMoi}" : MoTaPhuPhiMoi.Trim()
            });

            SoTienPhuPhiMoi = 0;
            MoTaPhuPhiMoi = string.Empty;
            CapNhatThongKeQuyetToan();
        }

        private void XoaPhuPhi(PhuPhi? item)
        {
            if (item == null) return;
            DanhSachPhuPhiTam.Remove(item);
            CapNhatThongKeQuyetToan();
        }

        private void TuDongTinhPhuPhi()
        {
            ThongBaoLoi = string.Empty;
            if (DonChonNhan == null) return;

            if (SoKmNhan < SoKmLucGiao)
            {
                ThongBaoLoi = "Số ODO lúc nhận không được nhỏ hơn số ODO lúc giao xe.";
                return;
            }

            // Xóa các dòng tự động tính cũ nếu có để tránh cộng dồn trùng
            var cu = DanhSachPhuPhiTam.Where(p => p.LoaiPhuPhi == "VuotKm" || p.LoaiPhuPhi == "ThieuXang").ToList();
            foreach (var item in cu) DanhSachPhuPhiTam.Remove(item);

            int soKhoanThem = 0;

            if (SoKmVuot > 0)
            {
                decimal phiVuotKm = SoKmVuot * DonGiaVuotKm;
                DanhSachPhuPhiTam.Add(new PhuPhi
                {
                    MaDon = DonChonNhan.MaDon,
                    LoaiPhuPhi = "VuotKm",
                    SoTien = phiVuotKm,
                    MoTa = $"Vượt {SoKmVuot:N0} km (giới hạn {GioiHanKmChoPhep:N0} km) × {DonGiaVuotKm:N0} đ/km"
                });
                soKhoanThem++;
            }

            if (PhanTramXangThieu > 0)
            {
                decimal phiXang = PhanTramXangThieu * DonGiaThieuXangMoiPhanTram;
                DanhSachPhuPhiTam.Add(new PhuPhi
                {
                    MaDon = DonChonNhan.MaDon,
                    LoaiPhuPhi = "ThieuXang",
                    SoTien = phiXang,
                    MoTa = $"Thiếu {PhanTramXangThieu}% nhiên liệu (giao {MucXangLucGiao}% → nhận {MucXangNhan}%)"
                });
                soKhoanThem++;
            }

            CapNhatThongKeQuyetToan();

            if (soKhoanThem == 0)
            {
                ThongBao = "Xe không vượt giới hạn km và không thiếu nhiên liệu (0 đ phụ phí tự động).";
            }
            else
            {
                ThongBao = $"Đã tự động tính {soKhoanThem} khoản phụ phí vào bảng quyết toán.";
            }
        }

        private void ThucHienNhanXeVaQuyetToan()
        {
            ThongBao = string.Empty;
            ThongBaoLoi = string.Empty;

            if (DonChonNhan == null) return;

            if (SoKmNhan < SoKmLucGiao)
            {
                ThongBaoLoi = $"Số ODO lúc nhận ({SoKmNhan:N0} km) không được nhỏ hơn ODO lúc giao ({SoKmLucGiao:N0} km).";
                return;
            }

            if (MucXangNhan < 0 || MucXangNhan > 100)
            {
                ThongBaoLoi = "Mức xăng lúc nhận phải từ 0% đến 100%.";
                return;
            }

            var confirm = MessageBox.Show(
                $"Xác nhận hoàn tất NHẬN XE & QUYẾT TOÁN HÓA ĐƠN cho đơn #{DonChonNhan.MaDon}?\n\n" +
                $"• Khách hàng: {DonChonNhan.KhachHang?.HoTen}\n" +
                $"• Xe: {DonChonNhan.Xe?.TenXe} ({DonChonNhan.Xe?.BienSo})\n" +
                $"• ODO trả xe: {SoKmNhan:N0} km (đã đi {SoKmDaDi:N0} km)\n" +
                $"• Tổng phụ phí: {TongPhuPhi:N0} đ\n" +
                $"• Khách cần thanh toán cuối: {SoTienThanhToanCuoi:N0} đ ({PhuongThucThanhToan})\n" +
                $"• Hoàn lại tiền cọc nhận xe: {TienCocNhanXeHoanLai:N0} đ",
                "Xác nhận Nhận xe & Quyết toán",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using var context = new AppDbContext();
                using var transaction = context.Database.BeginTransaction(IsolationLevel.Serializable);

                var don = context.DonThues.Include(d => d.Xe).FirstOrDefault(d => d.MaDon == DonChonNhan.MaDon);
                if (don == null || don.TrangThai != "DangThue")
                {
                    transaction.Rollback();
                    ThongBaoLoi = "Đơn hàng không còn ở trạng thái 'DangThue'. Vui lòng làm mới danh sách.";
                    LoadDuLieu();
                    return;
                }

                // 1. Lưu biên bản nhận xe
                var bbNhan = new BienBanGiaoNhan
                {
                    MaDon = don.MaDon,
                    LoaiBienBan = "NhanXe",
                    ThoiGian = DateTime.Now,
                    SoKm = SoKmNhan,
                    MucXangPhanTram = MucXangNhan,
                    TinhTrangNgoaiThat = TinhTrangNgoaiThatNhan.Trim(),
                    GhiChu = GhiChuNhan.Trim(),
                    MaNhanVienThucHien = UserSession.CurrentTaiKhoan?.MaTK
                };
                context.BienBanGiaoNhans.Add(bbNhan);

                // 2. Lưu các khoản phụ phí phát sinh
                foreach (var pp in DanhSachPhuPhiTam)
                {
                    context.PhuPhis.Add(new PhuPhi
                    {
                        MaDon = don.MaDon,
                        LoaiPhuPhi = pp.LoaiPhuPhi,
                        SoTien = pp.SoTien,
                        MoTa = pp.MoTa
                    });
                }

                // 3. Lưu hóa đơn quyết toán (tránh trùng nếu đã có hóa đơn)
                var existingHd = context.HoaDons.FirstOrDefault(h => h.MaDon == don.MaDon);
                if (existingHd == null)
                {
                    context.HoaDons.Add(new HoaDon
                    {
                        MaDon = don.MaDon,
                        NgayThanhToan = DateTime.Now,
                        TienThueThucTe = TienThueThucTe,
                        TongPhuPhi = TongPhuPhi,
                        TienCocGiuChoDaTru = TienCocGiuChoDaTru,
                        SoTienThanhToanCuoi = SoTienThanhToanCuoi,
                        TienCocNhanXeHoanLai = TienCocNhanXeHoanLai,
                        PhuongThucThanhToan = PhuongThucThanhToan
                    });
                }

                // 4. Đóng đơn thuê & trả xe về trạng thái SanSang + cập nhật ODO mới
                don.TrangThai = "HoanThanh";
                if (don.Xe != null)
                {
                    don.Xe.TrangThaiVatLy = "SanSang";
                    don.Xe.SoKmHienTai = SoKmNhan;
                }

                context.SaveChanges();
                transaction.Commit();

                LogService.GhiNhatKy(
                    "NhanXeQuyetToan",
                    $"DonThue #{don.MaDon}",
                    $"Hoàn tất nhận xe {don.Xe?.BienSo}, ODO={SoKmNhan} km, phụ phí={TongPhuPhi:N0}đ, thu cuối={SoTienThanhToanCuoi:N0}đ, hoàn cọc={TienCocNhanXeHoanLai:N0}đ");

                ThongBao = $"✅ Đã hoàn tất Nhận xe & Xuất Hóa đơn cho đơn #{don.MaDon}! Xe {don.Xe?.BienSo} đã quay lại 'SanSang' với ODO {SoKmNhan:N0} km.";
                LoadDuLieu();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "HandoverViewModel.ThucHienNhanXeVaQuyetToan");
                ThongBaoLoi = $"Lỗi khi quyết toán nhận xe: {ex.Message}";
            }
        }

        private void InBienBanVaHoaDonPdf()
        {
            if (DonChonNhan == null) return;

            try
            {
                var printDialog = new PrintDialog();
                if (printDialog.ShowDialog() != true) return;

                var doc = new FlowDocument
                {
                    PagePadding = new Thickness(48),
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = 13,
                    ColumnWidth = printDialog.PrintableAreaWidth
                };

                doc.Blocks.Add(new Paragraph(new Run("GROUP 1 - HỆ THỐNG CHO THUÊ XE TỰ LÁI"))
                {
                    FontSize = 18,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(19, 46, 36)),
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 4)
                });

                doc.Blocks.Add(new Paragraph(new Run($"BIÊN BẢN NHẬN XE & HÓA ĐƠN QUYẾT TOÁN - ĐƠN #{DonChonNhan.MaDon}"))
                {
                    FontSize = 14,
                    FontWeight = FontWeights.SemiBold,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 18)
                });

                doc.Blocks.Add(new Paragraph(new Run(
                    $"Ngày lập: {DateTime.Now:dd/MM/yyyy HH:mm}\n" +
                    $"Nhân viên thực hiện: {UserSession.CurrentTaiKhoan?.TenDangNhap ?? "nhanvien"}\n" +
                    $"Khách hàng: {DonChonNhan.KhachHang?.HoTen}  |  SĐT: {DonChonNhan.KhachHang?.SoDienThoai}  |  CCCD: {DonChonNhan.KhachHang?.CCCD}\n" +
                    $"Phương tiện: {DonChonNhan.Xe?.TenXe} ({DonChonNhan.Xe?.BienSo})\n" +
                    $"Thời gian thuê: {DonChonNhan.NgayBatDau:dd/MM/yyyy} → {DonChonNhan.NgayKetThuc:dd/MM/yyyy} ({SoNgayThueDonNhan} ngày)\n" +
                    $"Chỉ số ODO: Giao {SoKmLucGiao:N0} km → Nhận {SoKmNhan:N0} km (Đã đi: {SoKmDaDi:N0} km, Vượt: {SoKmVuot:N0} km)\n" +
                    $"Nhiên liệu: Giao {MucXangLucGiao}% → Nhận {MucXangNhan}%\n" +
                    $"Tình trạng ngoại thất: {TinhTrangNgoaiThatNhan}"))
                {
                    LineHeight = 22,
                    Margin = new Thickness(0, 0, 0, 14)
                });

                if (DanhSachPhuPhiTam.Count > 0)
                {
                    doc.Blocks.Add(new Paragraph(new Run("CHI TIẾT PHỤ PHÍ PHÁT SINH:")) { FontWeight = FontWeights.Bold, Margin = new Thickness(0, 6, 0, 4) });
                    foreach (var pp in DanhSachPhuPhiTam)
                    {
                        doc.Blocks.Add(new Paragraph(new Run($"  • [{pp.LoaiPhuPhi}] {pp.MoTa}: {pp.SoTien:N0} đ")) { Margin = new Thickness(0, 0, 0, 3) });
                    }
                }

                doc.Blocks.Add(new Paragraph(new Run(
                    $"\nTỔNG HỢP QUYẾT TOÁN:\n" +
                    $"  • Tiền thuê dự kiến (gồm VAT): {TienThueThucTe:N0} đ\n" +
                    $"  • Tổng phụ phí phát sinh:      + {TongPhuPhi:N0} đ\n" +
                    $"  • Tiền cọc giữ chỗ đã trừ:     - {TienCocGiuChoDaTru:N0} đ\n" +
                    $"  • SỐ TIỀN THANH TOÁN CUỐI:     {SoTienThanhToanCuoi:N0} đ ({PhuongThucThanhToan})\n" +
                    $"  • Tiền cọc nhận xe hoàn lại:   {TienCocNhanXeHoanLai:N0} đ"))
                {
                    FontWeight = FontWeights.SemiBold,
                    LineHeight = 22,
                    Margin = new Thickness(0, 8, 0, 24)
                });

                doc.Blocks.Add(new Paragraph(new Run("Đại diện bên giao/nhận (Nhân viên)                    Đại diện khách hàng"))
                {
                    FontStyle = FontStyles.Italic,
                    TextAlignment = TextAlignment.Center
                });

                IDocumentPaginatorSource idpSource = doc;
                printDialog.PrintDocument(idpSource.DocumentPaginator, $"BienBan_HoaDon_Don_{DonChonNhan.MaDon}");

                ThongBao = $"🖨 Đã gửi lệnh in / xuất PDF Biên bản & Hóa đơn cho đơn #{DonChonNhan.MaDon}.";
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "HandoverViewModel.InBienBanVaHoaDonPdf");
                ThongBaoLoi = $"Không thể xuất PDF / in biên bản: {ex.Message}";
            }
        }
    }
}
