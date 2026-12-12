using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    /// <summary>
    /// Lớp dịch vụ phụ trách toàn bộ nghiệp vụ lõi về Thuê, Đặt chỗ, Kiểm tra lịch rảnh & Trả xe.
    /// </summary>
    public class RentalService
    {
        private readonly AppDbContext _context;

        // Các trạng thái đơn đang giữ lịch xe (không cho xe khác đặt trùng)
        private static readonly string[] TrangThaiDonActive = { "ChoDuyet", "ChoCoc", "DaCoc", "DangThue" };

        // Các trạng thái đơn đang trong thời gian giữ chỗ 30 phút (Soft Lock)
        private static readonly string[] TrangThaiChoGiuCho = { "ChoDuyet", "ChoCoc" };

        // Các trạng thái vật lý xe ngừng phục vụ hoàn toàn
        private static readonly string[] TrangThaiXeKhongKhaDung = { "BaoTri", "NgungHoatDong" };

        private const int ThoiGianGiuChoPhut = 30;
        private const int SoGioBufferDay = 24;
        private const double NguongCanhBaoKmMoiNgay = 450.0;
        private const int NguongMaLucYeu = 120;
        private const int NguongDuongXaKm = 300;
        private const string NhanBlacklist = "[BLACKLIST]";

        public RentalService() : this(new AppDbContext())
        {
        }

        public RentalService(AppDbContext context)
        {
            _context = context;
        }

        // =====================================================================
        // NHÓM HÀM TRUY VẤN CƠ BẢN (GIỮ TƯƠNG THÍCH CHO RENTALVIEWMODEL)
        // =====================================================================

        /// <summary>
        /// Lấy danh sách tất cả Khách hàng để đổ vào ComboBox chọn người thuê.
        /// </summary>
        public List<KhachHang> LayDanhSachKhachHang()
        {
            try
            {
                return _context.KhachHangs
                               .AsNoTracking()
                               .OrderBy(k => k.HoTen)
                               .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachKhachHang");
                return new List<KhachHang>();
            }
        }

        /// <summary>
        /// Lọc lấy những chiếc xe đang ở trạng thái "SanSang".
        /// </summary>
        public List<Xe> LayDanhSachXeSanSang()
        {
            try
            {
                return _context.Xes
                               .AsNoTracking()
                               .Where(x => x.TrangThaiVatLy == "SanSang")
                               .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachXeSanSang");
                return new List<Xe>();
            }
        }

        /// <summary>
        /// Lấy danh sách các hợp đồng thuê xe kèm thông tin Xe và Khách hàng.
        /// </summary>
        public List<DonThue> LayDanhSachDonThue()
        {
            try
            {
                return _context.DonThues
                               .AsNoTracking()
                               .Include(d => d.Xe)
                               .Include(d => d.KhachHang)
                               .OrderByDescending(d => d.NgayTao)
                               .ToList();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachDonThue");
                return new List<DonThue>();
            }
        }

        // =====================================================================
        // 1. GIẢI PHÓNG ĐƠN QUÁ HẠN GIỮ CHỖ 30 PHÚT (SOFT LOCK)
        // =====================================================================

        /// <summary>
        /// Tìm các đơn ChoDuyet hoặc ChoCoc đã quá HanGiuCho, chuyển sang HetHan và mở khóa trạng thái xe tương ứng.
        /// </summary>
        public async Task<int> GiaiPhongDonQuaHanAsync()
        {
            try
            {
                DateTime now = DateTime.Now;

                // Lấy các đơn đang chờ duyệt / chờ cọc nhưng đã vượt quá thời hạn giữ chỗ
                var donQuaHans = await _context.DonThues
                    .Include(d => d.Xe)
                    .Where(d => TrangThaiChoGiuCho.Contains(d.TrangThai)
                             && d.HanGiuCho.HasValue
                             && d.HanGiuCho.Value < now)
                    .ToListAsync();

                if (donQuaHans.Count == 0)
                    return 0;

                var danhSachMaXeCanKiemTra = new HashSet<int>();
                foreach (var don in donQuaHans)
                {
                    DanhDauDonHetHan(don);
                    danhSachMaXeCanKiemTra.Add(don.MaXe);
                }

                // Kiểm tra các xe liên quan: chỉ mở khóa về SanSang nếu không còn đơn DangThue khác và không BaoTri/NgungHoatDong
                var maXeDangThueKhac = await _context.DonThues
                    .AsNoTracking()
                    .Where(d => danhSachMaXeCanKiemTra.Contains(d.MaXe)
                             && d.TrangThai == "DangThue")
                    .Select(d => d.MaXe)
                    .Distinct()
                    .ToListAsync();

                foreach (var don in donQuaHans)
                {
                    MoKhoaTrangThaiXeNeuHopLe(don.Xe, maXeDangThueKhac);
                }

                await _context.SaveChangesAsync();
                LogService.GhiNhatKy(
                    "GiaiPhongDonQuaHan",
                    $"DonThue ({donQuaHans.Count} đơn)",
                    $"Tự động chuyển {donQuaHans.Count} đơn quá hạn giữ chỗ {ThoiGianGiuChoPhut} phút sang HetHan.");

                return donQuaHans.Count;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.GiaiPhongDonQuaHanAsync");
                return 0;
            }
        }

        // =====================================================================
        // 2. KIỂM TRA & LỌC XE KHẢ DỤNG (CÓ BUFFER DAY 24H)
        // =====================================================================

        /// <summary>
        /// Kiểm tra 1 chiếc xe có khả dụng trong khoảng [ngayNhan, ngayTra] hay không (cộng 24h Buffer Day trước/sau mỗi đơn).
        /// Tham số boQuaMaDon dùng khi duyệt 1 đơn đang tồn tại để không tự báo trùng với chính nó.
        /// </summary>
        public async Task<bool> KiemTraXeKhaDungAsync(int maXe, DateTime ngayNhan, DateTime ngayTra, int? boQuaMaDon = null)
        {
            if (ngayTra <= ngayNhan)
                return false;

            try
            {
                // Giải phóng các đơn hết hạn trước khi kiểm tra lịch để không bị giữ chỗ ảo
                await GiaiPhongDonQuaHanAsync();

                var xe = await _context.Xes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.MaXe == maXe);

                if (xe == null || TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy))
                    return false;

                // Mở rộng cửa sổ kiểm tra thêm 24h về cả 2 phía để đảm bảo có 1 ngày đệm dọn xe giữa 2 đơn
                DateTime mocTruoc = ngayNhan.AddHours(-SoGioBufferDay);
                DateTime mocSau = ngayTra.AddHours(SoGioBufferDay);

                // Hai khoảng [A_start, A_end] và [B_start, B_end] giao nhau khi A_start < B_end && A_end > B_start
                bool coDonTrungLich = await _context.DonThues
                    .AsNoTracking()
                    .AnyAsync(d => d.MaXe == maXe
                                && (!boQuaMaDon.HasValue || d.MaDon != boQuaMaDon.Value)
                                && TrangThaiDonActive.Contains(d.TrangThai)
                                && d.NgayBatDau < mocSau
                                && d.NgayKetThuc > mocTruoc);

                return !coDonTrungLich;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.KiemTraXeKhaDungAsync");
                return false;
            }
        }

        /// <summary>
        /// Lấy danh sách tất cả các xe khả dụng trong khoảng [ngayNhan, ngayTra] (tùy chọn lọc phân khúc và số chỗ ngồi).
        /// </summary>
        public async Task<List<Xe>> LayDanhSachXeKhaDungAsync(
            DateTime ngayNhan,
            DateTime ngayTra,
            string? phanKhuc = null,
            int? soChoNgoi = null)
        {
            if (ngayTra <= ngayNhan)
                return new List<Xe>();

            try
            {
                await GiaiPhongDonQuaHanAsync();

                DateTime mocTruoc = ngayNhan.AddHours(-SoGioBufferDay);
                DateTime mocSau = ngayTra.AddHours(SoGioBufferDay);

                // Lấy tập MaXe đang có đơn active trùng lịch (đã tính cả 24h Buffer Day)
                var danhSachMaXeBan = await _context.DonThues
                    .AsNoTracking()
                    .Where(d => TrangThaiDonActive.Contains(d.TrangThai)
                             && d.NgayBatDau < mocSau
                             && d.NgayKetThuc > mocTruoc)
                    .Select(d => d.MaXe)
                    .Distinct()
                    .ToListAsync();

                // Chỉ lấy xe không bảo trì/ngừng hoạt động và không nằm trong tập xe bận
                IQueryable<Xe> query = _context.Xes
                    .AsNoTracking()
                    .Where(x => !TrangThaiXeKhongKhaDung.Contains(x.TrangThaiVatLy)
                             && !danhSachMaXeBan.Contains(x.MaXe));

                if (!string.IsNullOrWhiteSpace(phanKhuc) && phanKhuc != "Tất cả")
                {
                    query = query.Where(x => x.PhanKhuc == phanKhuc);
                }

                if (soChoNgoi.HasValue && soChoNgoi.Value > 0)
                {
                    query = query.Where(x => x.SoChoNgoi == soChoNgoi.Value);
                }

                return await query.OrderBy(x => x.GiaThueNgay).ToListAsync();
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayDanhSachXeKhaDungAsync");
                return new List<Xe>();
            }
        }

        // =====================================================================
        // 3. CHUỖI LỊCH RẢNH / BẬN CỦA XE HIỂN THỊ LÊN UI
        // =====================================================================

        /// <summary>
        /// Trả về chuỗi tóm tắt các khoảng ngày xe đang bận (kèm 24h đệm) và các khoảng ngày rảnh từ hôm nay.
        /// </summary>
        public async Task<string> LayChuoiLichRanhXeAsync(int maXe)
        {
            try
            {
                await GiaiPhongDonQuaHanAsync();

                var xe = await _context.Xes
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.MaXe == maXe);

                if (xe == null)
                    return "Không tìm thấy thông tin xe.";

                if (TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy))
                    return $"Xe đang ở trạng thái {xe.TrangThaiVatLy}, tạm ngưng cho thuê.";

                DateTime homNay = DateTime.Today;
                DateTime mocLoc = homNay.AddHours(-SoGioBufferDay);

                // Chỉ lấy các đơn còn ảnh hưởng từ hôm nay trở đi
                var donSapToi = await _context.DonThues
                    .AsNoTracking()
                    .Where(d => d.MaXe == maXe
                             && TrangThaiDonActive.Contains(d.TrangThai)
                             && d.NgayKetThuc >= mocLoc)
                    .OrderBy(d => d.NgayBatDau)
                    .Select(d => new { d.NgayBatDau, d.NgayKetThuc })
                    .ToListAsync();

                if (donSapToi.Count == 0)
                    return "Rảnh toàn thời gian từ hôm nay.";

                // Quy đổi từng đơn sang khoảng ngày bận đã cộng thêm 24h Buffer Day sau khi trả xe
                var khoangBanGoc = donSapToi
                    .Select(d => (
                        BatDau: d.NgayBatDau.Date,
                        KetThuc: d.NgayKetThuc.AddHours(SoGioBufferDay).Date))
                    .OrderBy(k => k.BatDau)
                    .ToList();

                // Gộp các khoảng bận giao nhau hoặc liền kề nhau để chuỗi hiển thị gọn gàng
                var khoangBanDaGop = new List<(DateTime BatDau, DateTime KetThuc)>();
                foreach (var khoang in khoangBanGoc)
                {
                    if (khoangBanDaGop.Count == 0)
                    {
                        khoangBanDaGop.Add(khoang);
                        continue;
                    }

                    var cuoi = khoangBanDaGop[^1];
                    if (khoang.BatDau <= cuoi.KetThuc.AddDays(1))
                    {
                        DateTime ketThucMoi = khoang.KetThuc > cuoi.KetThuc ? khoang.KetThuc : cuoi.KetThuc;
                        khoangBanDaGop[^1] = (cuoi.BatDau, ketThucMoi);
                    }
                    else
                    {
                        khoangBanDaGop.Add(khoang);
                    }
                }

                var danhSachBanText = khoangBanDaGop
                    .Select(k => $"{k.BatDau:dd/MM} - {k.KetThuc:dd/MM}")
                    .ToList();

                // Tính các khoảng rảnh xen kẽ từ hôm nay
                var danhSachRanhText = new List<string>();
                DateTime conTroNgay = homNay;
                foreach (var ban in khoangBanDaGop)
                {
                    if (conTroNgay < ban.BatDau)
                    {
                        DateTime ranhKetThuc = ban.BatDau.AddDays(-1);
                        danhSachRanhText.Add(conTroNgay == ranhKetThuc
                            ? $"{conTroNgay:dd/MM}"
                            : $"{conTroNgay:dd/MM} - {ranhKetThuc:dd/MM}");
                    }

                    if (ban.KetThuc.AddDays(1) > conTroNgay)
                    {
                        conTroNgay = ban.KetThuc.AddDays(1);
                    }
                }
                danhSachRanhText.Add($"từ {conTroNgay:dd/MM} trở đi");

                return $"Bận (+24h đệm): {string.Join(", ", danhSachBanText)} | Rảnh: {string.Join(", ", danhSachRanhText)}";
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.LayChuoiLichRanhXeAsync");
                return "Không thể tải lịch rảnh của xe.";
            }
        }

        // =====================================================================
        // 4. CẢNH BÁO LỘ TRÌNH & CÔNG SUẤT XE (MÃ LỰC HP)
        // =====================================================================

        /// <summary>
        /// Đánh giá cảnh báo lộ trình: chạy quá 450 km/ngày hoặc xe dưới 120 HP đi đường xa (>= 300 km).
        /// Trả về chuỗi rỗng nếu lộ trình an toàn.
        /// </summary>
        public string LayCanhBaoLoTrinh(Xe xe, int soNgay, int quangDuongKm)
        {
            if (xe == null || soNgay <= 0 || quangDuongKm <= 0)
                return string.Empty;

            var canhBaos = new List<string>();
            double kmMoiNgay = (double)quangDuongKm / soNgay;

            if (kmMoiNgay > NguongCanhBaoKmMoiNgay)
            {
                canhBaos.Add(
                    $"Cường độ di chuyển cao ({kmMoiNgay:N0} km/ngày > {NguongCanhBaoKmMoiNgay:N0} km/ngày), cần lưu ý lịch nghỉ và phí vượt {xe.GioiHanKmNgay:N0} km/ngày.");
            }

            if (xe.MaLuc < NguongMaLucYeu && quangDuongKm >= NguongDuongXaKm)
            {
                canhBaos.Add(
                    $"Xe {xe.TenXe} có công suất {xe.MaLuc} HP (< {NguongMaLucYeu} HP), không khuyến nghị đi đường xa ({quangDuongKm:N0} km), đặc biệt nếu đi đèo dốc.");
            }

            return string.Join(Environment.NewLine, canhBaos);
        }

        // =====================================================================
        // 5. KIỂM TRA BLACKLIST & TẠO ĐƠN THUÊ BỌC DATABASE TRANSACTION
        // =====================================================================

        /// <summary>
        /// Kiểm tra khách hàng có bị gắn nhãn [BLACKLIST] trong GhiChu hay không.
        /// </summary>
        public async Task<bool> KiemTraKhachBlacklistAsync(int maKH)
        {
            try
            {
                string? ghiChu = await _context.KhachHangs
                    .AsNoTracking()
                    .Where(k => k.MaKH == maKH)
                    .Select(k => k.GhiChu)
                    .FirstOrDefaultAsync();

                return LaKhachBlacklist(ghiChu);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.KiemTraKhachBlacklistAsync");
                return false;
            }
        }

        /// <summary>
        /// Tạo đơn thuê đầy đủ: chặn [BLACKLIST], kiểm tra trùng lịch + 24h Buffer Day và bọc Serializable Transaction chống race condition.
        /// </summary>
        public async Task<(bool ThanhCong, string ThongBao, int? MaDon)> TaoDonThueCoKiemTraAsync(
            int maKH,
            int maXe,
            DateTime ngayBatDau,
            DateTime ngayKetThuc,
            decimal tongTienThue,
            decimal tienVAT,
            decimal tienCocGiuCho,
            string tuyenDuongDuKien = "",
            int quangDuongDuKienKm = 0,
            bool isDatOnline = true)
        {
            if (ngayKetThuc <= ngayBatDau)
                return (false, "Ngày trả xe phải sau ngày nhận xe.", null);

            // Dùng IsolationLevel.Serializable để khóa phạm vi dữ liệu đọc-ghi, chống 2 người đặt trùng cùng 1 giây
            await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            try
            {
                // Bước 1: Kiểm tra hồ sơ khách hàng & chặn ngay nếu dính [BLACKLIST]
                var khachHang = await _context.KhachHangs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(k => k.MaKH == maKH);

                if (khachHang == null)
                {
                    await transaction.RollbackAsync();
                    return (false, "Không tìm thấy thông tin khách hàng.", null);
                }

                if (LaKhachBlacklist(khachHang.GhiChu))
                {
                    await transaction.RollbackAsync();
                    return (false, $"Khách hàng {khachHang.HoTen} đang bị gắn nhãn [BLACKLIST], không được phép đặt xe.", null);
                }

                // Bước 2: Giải phóng các đơn quá hạn 30 phút của xe ngay trong cùng Transaction (tránh mở Transaction lồng nhau)
                DateTime now = DateTime.Now;
                var donQuaHanCuaXe = await _context.DonThues
                    .Where(d => d.MaXe == maXe
                             && TrangThaiChoGiuCho.Contains(d.TrangThai)
                             && d.HanGiuCho.HasValue
                             && d.HanGiuCho.Value < now)
                    .ToListAsync();

                foreach (var donCu in donQuaHanCuaXe)
                {
                    DanhDauDonHetHan(donCu);
                }

                // Bước 3: Kiểm tra trạng thái vật lý của xe
                var xe = await _context.Xes.FirstOrDefaultAsync(x => x.MaXe == maXe);
                if (xe == null)
                {
                    await transaction.RollbackAsync();
                    return (false, "Không tìm thấy xe được chọn.", null);
                }

                // Nếu vừa giải phóng đơn quá hạn của xe này thì đồng bộ lại trạng thái xe về SanSang (nếu không có đơn DangThue khác)
                if (donQuaHanCuaXe.Count > 0 && !TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy))
                {
                    bool conDonDangThue = await _context.DonThues
                        .AsNoTracking()
                        .AnyAsync(d => d.MaXe == maXe && d.TrangThai == "DangThue");
                    if (!conDonDangThue)
                    {
                        xe.TrangThaiVatLy = "SanSang";
                    }
                }

                if (TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy))
                {
                    await transaction.RollbackAsync();
                    return (false, $"Xe {xe.BienSo} hiện đang '{xe.TrangThaiVatLy}', không thể cho thuê.", null);
                }

                if (!isDatOnline && xe.TrangThaiVatLy != "SanSang")
                {
                    await transaction.RollbackAsync();
                    return (false, $"Xe {xe.BienSo} hiện đang '{xe.TrangThaiVatLy}', chưa sẵn sàng giao xe tại quầy.", null);
                }

                // Bước 4: Kiểm tra trùng lịch + 24h Buffer Day ngay trong Transaction đã khóa Serializable
                DateTime mocTruoc = ngayBatDau.AddHours(-SoGioBufferDay);
                DateTime mocSau = ngayKetThuc.AddHours(SoGioBufferDay);

                bool biTrungLich = await _context.DonThues
                    .AnyAsync(d => d.MaXe == maXe
                                && TrangThaiDonActive.Contains(d.TrangThai)
                                && d.NgayBatDau < mocSau
                                && d.NgayKetThuc > mocTruoc);

                if (biTrungLich)
                {
                    await transaction.RollbackAsync();
                    return (false, $"Xe {xe.BienSo} vừa có đơn trùng lịch hoặc chưa đủ {SoGioBufferDay} giờ đệm dọn xe.", null);
                }

                // Bước 5: Khởi tạo đơn thuê mới (Online -> ChoDuyet + giữ chỗ 30 phút; Tại quầy -> DangThue)
                var donThue = new DonThue
                {
                    MaKH = maKH,
                    MaXe = maXe,
                    NgayTao = now,
                    NgayBatDau = ngayBatDau,
                    NgayKetThuc = ngayKetThuc,
                    TuyenDuongDuKien = tuyenDuongDuKien ?? string.Empty,
                    QuangDuongDuKienKm = quangDuongDuKienKm,
                    TienThueDuKien = tongTienThue + tienVAT,
                    TienVAT = tienVAT,
                    TienCocGiuCho = tienCocGiuCho,
                    TienCocNhanXe = 15000000m,
                    HanGiuCho = isDatOnline ? now.AddMinutes(ThoiGianGiuChoPhut) : null,
                    TrangThai = isDatOnline ? "ChoDuyet" : "DangThue",
                    MaNhanVienDuyet = isDatOnline ? null : UserSession.CurrentTaiKhoan?.MaTK
                };

                _context.DonThues.Add(donThue);

                if (!isDatOnline)
                {
                    xe.TrangThaiVatLy = "DangThue";
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                LogService.GhiNhatKy(
                    isDatOnline ? "DatXeOnline" : "TaoHopDong",
                    $"DonThue #{donThue.MaDon}",
                    $"Tạo đơn ({donThue.TrangThai}) xe {xe.BienSo} cho MaKH={maKH}");

                string thongBaoThanhCong = isDatOnline
                    ? $"Đặt xe thành công (Mã đơn #{donThue.MaDon})! Đơn đang chờ duyệt với thời gian giữ chỗ {ThoiGianGiuChoPhut} phút."
                    : $"Tạo hợp đồng thuê xe #{donThue.MaDon} thành công!";

                return (true, thongBaoThanhCong, donThue.MaDon);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                LogService.GhiLoi(ex, "RentalService.TaoDonThueCoKiemTraAsync");
                return (false, "Có lỗi xảy ra khi lưu đơn thuê xe vào cơ sở dữ liệu.", null);
            }
        }

        // =====================================================================
        // HÀM TƯƠNG THÍCH NGƯỢC CHO RENTALVIEWMODEL (ĐÃ NÂNG CẤP TRANSACTION)
        // =====================================================================

        /// <summary>
        /// Tạo hợp đồng thuê xe tại quầy (phiên bản đồng bộ giữ chữ ký cũ cho RentalViewModel, đã tích hợp Blacklist, Buffer 24h và Transaction).
        /// </summary>
        public bool TaoDonThue(int maKH, int maXe, DateTime ngayBatDau, DateTime ngayKetThuc, decimal tongTienThue, decimal tienVAT, decimal tienCocGiuCho)
        {
            if (ngayKetThuc <= ngayBatDau)
                return false;

            using var transaction = _context.Database.BeginTransaction(IsolationLevel.Serializable);
            try
            {
                var khachHang = _context.KhachHangs
                    .AsNoTracking()
                    .FirstOrDefault(k => k.MaKH == maKH);

                if (khachHang == null || LaKhachBlacklist(khachHang.GhiChu))
                {
                    transaction.Rollback();
                    return false;
                }

                DateTime now = DateTime.Now;
                var donQuaHanCuaXe = _context.DonThues
                    .Where(d => d.MaXe == maXe
                             && TrangThaiChoGiuCho.Contains(d.TrangThai)
                             && d.HanGiuCho.HasValue
                             && d.HanGiuCho.Value < now)
                    .ToList();

                foreach (var donCu in donQuaHanCuaXe)
                {
                    DanhDauDonHetHan(donCu);
                }

                var xe = _context.Xes.FirstOrDefault(x => x.MaXe == maXe);
                if (xe == null)
                {
                    transaction.Rollback();
                    return false;
                }

                if (donQuaHanCuaXe.Count > 0 && !TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy))
                {
                    bool conDonDangThue = _context.DonThues
                        .AsNoTracking()
                        .Any(d => d.MaXe == maXe && d.TrangThai == "DangThue");
                    if (!conDonDangThue)
                    {
                        xe.TrangThaiVatLy = "SanSang";
                    }
                }

                if (xe.TrangThaiVatLy != "SanSang")
                {
                    transaction.Rollback();
                    return false;
                }

                DateTime mocTruoc = ngayBatDau.AddHours(-SoGioBufferDay);
                DateTime mocSau = ngayKetThuc.AddHours(SoGioBufferDay);

                bool biTrungLich = _context.DonThues
                    .Any(d => d.MaXe == maXe
                           && TrangThaiDonActive.Contains(d.TrangThai)
                           && d.NgayBatDau < mocSau
                           && d.NgayKetThuc > mocTruoc);

                if (biTrungLich)
                {
                    transaction.Rollback();
                    return false;
                }

                var donThue = new DonThue
                {
                    MaKH = maKH,
                    MaXe = maXe,
                    NgayTao = now,
                    NgayBatDau = ngayBatDau,
                    NgayKetThuc = ngayKetThuc,
                    TienThueDuKien = tongTienThue + tienVAT,
                    TienVAT = tienVAT,
                    TienCocGiuCho = tienCocGiuCho,
                    TienCocNhanXe = 15000000m,
                    TrangThai = "DangThue",
                    MaNhanVienDuyet = UserSession.CurrentTaiKhoan?.MaTK
                };
                _context.DonThues.Add(donThue);

                xe.TrangThaiVatLy = "DangThue";

                _context.SaveChanges();
                transaction.Commit();

                LogService.GhiNhatKy("TaoHopDong", $"DonThue #{donThue.MaDon}", $"Tạo hợp đồng thuê xe {xe.BienSo} cho MaKH={maKH}");
                return true;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                LogService.GhiLoi(ex, "RentalService.TaoDonThue");
                return false;
            }
        }

        /// <summary>
        /// Xác nhận trả xe tại quầy: chuyển đơn sang HoanThanh và đưa xe về SanSang.
        /// </summary>
        public bool XacNhanTraXe(int maDonThue)
        {
            try
            {
                var donThue = _context.DonThues.Find(maDonThue);
                if (donThue == null) return false;

                donThue.TrangThai = "HoanThanh";

                var xe = _context.Xes.Find(donThue.MaXe);
                if (xe != null && !TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy))
                {
                    xe.TrangThaiVatLy = "SanSang";
                }

                _context.SaveChanges();
                LogService.GhiNhatKy("TraXe", $"DonThue #{donThue.MaDon}", $"Hoàn thành hợp đồng #{donThue.MaDon}, xe MaXe={donThue.MaXe} trở về SanSang");
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "RentalService.XacNhanTraXe");
                return false;
            }
        }

        // =====================================================================
        // HÀM HỖ TRỢ NỘI BỘ (HELPERS)
        // =====================================================================

        private static bool LaKhachBlacklist(string? ghiChu)
        {
            return !string.IsNullOrWhiteSpace(ghiChu)
                && ghiChu.Contains(NhanBlacklist, StringComparison.OrdinalIgnoreCase);
        }

        private static void DanhDauDonHetHan(DonThue don)
        {
            don.TrangThai = "HetHan";
            if (string.IsNullOrWhiteSpace(don.LyDoHuyHoacTuChoi))
            {
                don.LyDoHuyHoacTuChoi = $"Tự động hủy do quá thời hạn giữ chỗ {ThoiGianGiuChoPhut} phút.";
            }
        }

        private static void MoKhoaTrangThaiXeNeuHopLe(Xe? xe, ICollection<int> maXeDangThueKhac)
        {
            if (xe == null) return;

            if (!TrangThaiXeKhongKhaDung.Contains(xe.TrangThaiVatLy)
                && !maXeDangThueKhac.Contains(xe.MaXe))
            {
                xe.TrangThaiVatLy = "SanSang";
            }
        }
    }
}
