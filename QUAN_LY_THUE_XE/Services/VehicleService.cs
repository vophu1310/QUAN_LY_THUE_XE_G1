using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    /// <summary>
    /// Tầng Service EF Core cho Module Quản lý Đội xe (bảng Xes trên QuanLyThueXe_G1_DB).
    /// Tuân thủ BR-01, kiểm tra định dạng biển số/số liệu, bắt trùng biển số và ghi LogService.
    /// </summary>
    public class VehicleService
    {
        public const string TrangThaiSanSang = "SanSang";
        public const string TrangThaiDangThue = "DangThue";
        public const string TrangThaiBaoTri = "BaoTri";
        public const string TrangThaiNgungHoatDong = "NgungHoatDong";

        // Định dạng biển số ô tô chuẩn Việt Nam: 2 số tỉnh + 1-2 chữ cái + '-' + 3 số + '.' + 2 số
        // Ví dụ hợp lệ: 51H-999.88, 51F-123.45, 30A-667.67, 71AH-036.11
        public static readonly Regex RegexBienSoXe = new(@"^\d{2}[A-Z]{1,2}-\d{3}\.\d{2}$", RegexOptions.Compiled);
        private static readonly Regex RegexDungTichLit = new(@"^\s*(\d+(?:[.,]\d{1,2})?)\s*(?:l|lít|lit)?\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RegexDungTichPin = new(@"^\s*(\d+(?:[.,]\d{1,2})?)\s*(?:kwh)?\s*$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RegexTrichKwh = new(@"(\d+(?:[.,]\d{1,2})?)\s*kwh", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RegexTrichLit = new(@"(\d+(?:[.,]\d{1,2})?)\s*l\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly string[] TrangThaiDonActive =
        {
            "ChoDuyet", "ChoCoc", "DaCoc", "DangThue"
        };

        private static readonly object _seedExtraLock = new();
        private static bool _daBoSungXeMau;

        private static void DamBaoDuLieuXeBoSung()
        {
            if (_daBoSungXeMau) return;

            lock (_seedExtraLock)
            {
                if (_daBoSungXeMau) return;

                try
                {
                    const string urlMazdaCx5 = "https://encrypted-tbn0.gstatic.com/images?q=tbn:ANd9GcTsJlqjYxbm9kA62P48SmwlYoeuvNfFaAOc12fQ6Fx9uQ&s=10";
                    const string urlVf6Plus = "https://vinfastquangninh.com.vn/wp-content/uploads/2023/10/z5563076680315_20cc2d1649bda452c85db3f1af42a2b2-min.jpg";

                    using var context = new AppDbContext();
                    var danhSachXeBoSung = new[]
                    {
                        new Xe
                        {
                            BienSo = "51H-999.88",
                            TenXe = "Mazda CX-5 2.0 Premium",
                            HangXe = "Mazda",
                            PhanKhuc = "SUV",
                            NamSanXuat = 2023,
                            SoChoNgoi = 5,
                            HopSo = "Tự động 6 cấp",
                            LoaiNhienLieu = "Xăng",
                            MaLuc = 156,
                            DungTichDongCo = "2.0L",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 1200000m,
                            SoKmHienTai = 8500,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = urlMazdaCx5
                        },
                        new Xe
                        {
                            BienSo = "30A-667.67",
                            TenXe = "VinFast VF 6 Plus",
                            HangXe = "VinFast",
                            PhanKhuc = "SUV",
                            NamSanXuat = 2024,
                            SoChoNgoi = 5,
                            HopSo = "Tự động (Điện)",
                            LoaiNhienLieu = "Điện",
                            MaLuc = 201,
                            DungTichDongCo = "59.6 kWh",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 950000m,
                            SoKmHienTai = 4100,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = urlVf6Plus
                        },
                        new Xe
                        {
                            BienSo = "51G-888.99",
                            TenXe = "Honda Civic RS",
                            HangXe = "Honda",
                            PhanKhuc = "Sedan",
                            NamSanXuat = 2024,
                            SoChoNgoi = 5,
                            HopSo = "Tự động CVT",
                            LoaiNhienLieu = "Xăng",
                            MaLuc = 176,
                            DungTichDongCo = "1.5L",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 1100000m,
                            SoKmHienTai = 6200,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = "https://otohondaquan2.vn/wp-content/uploads/2024/11/honda-civic-rs-2025-102.jpg"
                        },
                        new Xe
                        {
                            BienSo = "51L-234.56",
                            TenXe = "Hyundai Accent 1.5 AT",
                            HangXe = "Hyundai",
                            PhanKhuc = "Sedan",
                            NamSanXuat = 2024,
                            SoChoNgoi = 5,
                            HopSo = "Tự động CVT",
                            LoaiNhienLieu = "Xăng",
                            MaLuc = 113,
                            DungTichDongCo = "1.5L",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 680000m,
                            SoKmHienTai = 9400,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = "https://drive.gianhangvn.com/image/accent-2024-1-2633564j23807.jpg"
                        },
                        new Xe
                        {
                            BienSo = "51K-777.88",
                            TenXe = "Kia Carnival Signature",
                            HangXe = "Kia",
                            PhanKhuc = "MPV",
                            NamSanXuat = 2024,
                            SoChoNgoi = 7,
                            HopSo = "Tự động 8 cấp",
                            LoaiNhienLieu = "Dầu",
                            MaLuc = 199,
                            DungTichDongCo = "2.2L",
                            GioiHanKmNgay = 350,
                            GiaThueNgay = 1850000m,
                            SoKmHienTai = 7800,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = "https://xehay.vn/uploads/images/2022/2/04/xehay-carnival-230222-1.jpeg"
                        },
                        new Xe
                        {
                            BienSo = "30K-889.99",
                            TenXe = "VinFast VF 8 Plus",
                            HangXe = "VinFast",
                            PhanKhuc = "SUV",
                            NamSanXuat = 2024,
                            SoChoNgoi = 5,
                            HopSo = "Tự động (Điện)",
                            LoaiNhienLieu = "Điện",
                            MaLuc = 402,
                            DungTichDongCo = "87.7 kWh",
                            GioiHanKmNgay = 350,
                            GiaThueNgay = 1350000m,
                            SoKmHienTai = 3500,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = "https://i.postimg.cc/ncms223T/image-2048x-6a14fef69c3e4.jpg"
                        },
                        new Xe
                        {
                            BienSo = "51H-345.67",
                            TenXe = "Toyota Innova Cross Hybrid",
                            HangXe = "Toyota",
                            PhanKhuc = "MPV",
                            NamSanXuat = 2024,
                            SoChoNgoi = 7,
                            HopSo = "Tự động CVT",
                            LoaiNhienLieu = "Hybrid",
                            MaLuc = 183,
                            DungTichDongCo = "2.0L",
                            GioiHanKmNgay = 350,
                            GiaThueNgay = 1450000m,
                            SoKmHienTai = 5100,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = "https://drive.gianhangvn.com/image/ngoai-that-xe-toyota-innova-cross-1-2520996j22961.jpg"
                        },
                        new Xe
                        {
                            BienSo = "71AH-036.11",
                            TenXe = "VinFast VF8",
                            HangXe = "VinFast",
                            PhanKhuc = "SUV",
                            NamSanXuat = 2024,
                            SoChoNgoi = 5,
                            HopSo = "Tự động (Điện)",
                            LoaiNhienLieu = "Điện",
                            MaLuc = 349,
                            DungTichDongCo = "87.7 kWh",
                            GioiHanKmNgay = 350,
                            GiaThueNgay = 2500000m,
                            SoKmHienTai = 2800,
                            TrangThaiVatLy = TrangThaiSanSang,
                            HinhAnh = "https://vinfastquangninh.com.vn/wp-content/uploads/2023/10/z5563076680315_20cc2d1649bda452c85db3f1af42a2b2-min.jpg"
                        }
                    };

                    var xeHienCo = context.Xes
                        .ToList()
                        .ToDictionary(x => x.BienSo.ToUpperInvariant(), x => x);

                    bool coThayDoi = false;
                    foreach (var xe in danhSachXeBoSung)
                    {
                        string key = xe.BienSo.ToUpperInvariant();
                        if (!xeHienCo.TryGetValue(key, out var existing))
                        {
                            context.Xes.Add(xe);
                            coThayDoi = true;
                        }
                        else if (string.IsNullOrWhiteSpace(existing.HinhAnh) && !string.IsNullOrWhiteSpace(xe.HinhAnh))
                        {
                            existing.HinhAnh = xe.HinhAnh;
                            coThayDoi = true;
                        }
                    }

                    if (xeHienCo.TryGetValue("51H-999.88", out var mazdaCx5)
                        && (string.IsNullOrWhiteSpace(mazdaCx5.HinhAnh)
                            || mazdaCx5.HinhAnh.EndsWith(".avif", StringComparison.OrdinalIgnoreCase)
                            || mazdaCx5.HinhAnh.Contains("vcdn1-vnexpress.vnecdn.net", StringComparison.OrdinalIgnoreCase)))
                    {
                        mazdaCx5.HinhAnh = urlMazdaCx5;
                        coThayDoi = true;
                    }

                    if (xeHienCo.TryGetValue("30A-667.67", out var vf6Plus)
                        && (string.IsNullOrWhiteSpace(vf6Plus.HinhAnh)
                            || vf6Plus.HinhAnh.Contains("i.postimg.cc", StringComparison.OrdinalIgnoreCase)))
                    {
                        vf6Plus.HinhAnh = urlVf6Plus;
                        coThayDoi = true;
                    }

                    if (coThayDoi)
                    {
                        context.SaveChanges();
                    }

                    _daBoSungXeMau = true;
                }
                catch (Exception ex)
                {
                    LogService.GhiLoi(ex, "VehicleService.DamBaoDuLieuXeBoSung");
                }
            }
        }

        public static string LayTenTrangThaiHienThi(string? trangThaiVatLy)
        {
            return trangThaiVatLy switch
            {
                TrangThaiSanSang => "Sẵn sàng",
                TrangThaiDangThue => "Đang thuê",
                TrangThaiBaoTri => "Bảo trì",
                TrangThaiNgungHoatDong => "Ngưng hoạt động",
                _ => trangThaiVatLy ?? "Không rõ"
            };
        }

        public static bool BienSoHopLe(string? bienSo)
        {
            if (string.IsNullOrWhiteSpace(bienSo))
                return false;
            return RegexBienSoXe.IsMatch(bienSo.Trim().ToUpperInvariant());
        }

        public static bool LaXeDien(string? loaiNhienLieu)
        {
            return !string.IsNullOrWhiteSpace(loaiNhienLieu)
                && loaiNhienLieu.Contains("Điện", StringComparison.OrdinalIgnoreCase);
        }

        public static bool ThuChuanHoaDungTich(string? raw, string? loaiNhienLieu, out string ketQua, out string thongBaoLoi)
        {
            ketQua = string.Empty;
            thongBaoLoi = string.Empty;

            if (string.IsNullOrWhiteSpace(raw))
                return true;

            string trimmed = raw.Trim();
            bool laDien = LaXeDien(loaiNhienLieu);

            if (trimmed.Contains('-'))
            {
                thongBaoLoi = laDien
                    ? "Dung tích pin không được là số âm, vui lòng nhập lại, ví dụ: 59.6 kWh."
                    : "Dung tích động cơ không được là số âm, vui lòng nhập lại, ví dụ: 1.5L.";
                return false;
            }

            if (laDien)
            {
                var match = RegexDungTichPin.Match(trimmed);
                if (!match.Success)
                {
                    thongBaoLoi = "Dung tích pin phải lớn hơn 0 (10–300 kWh), vui lòng nhập lại, ví dụ: 59.6 kWh.";
                    return false;
                }

                string numStr = match.Groups[1].Value.Replace(',', '.');
                if (!decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal kwh)
                    || kwh < 10m || kwh > 300m)
                {
                    thongBaoLoi = "Dung tích pin phải lớn hơn 0 (từ 10 đến 300 kWh), vui lòng nhập lại, ví dụ: 59.6 kWh.";
                    return false;
                }

                ketQua = $"{kwh.ToString("0.##", CultureInfo.InvariantCulture)} kWh";
                return true;
            }
            else
            {
                var match = RegexDungTichLit.Match(trimmed);
                if (!match.Success)
                {
                    thongBaoLoi = "Dung tích động cơ phải lớn hơn 0 (0.5–10.0L), vui lòng nhập lại, ví dụ: 1.5L.";
                    return false;
                }

                string numStr = match.Groups[1].Value.Replace(',', '.');
                if (!decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal lit)
                    || lit < 0.5m || lit > 10.0m)
                {
                    thongBaoLoi = "Dung tích động cơ phải lớn hơn 0 (từ 0.5 đến 10.0L), vui lòng nhập lại, ví dụ: 1.5L.";
                    return false;
                }

                ketQua = $"{lit.ToString("0.0#", CultureInfo.InvariantCulture)}L";
                return true;
            }
        }

        public static string RutGonDungTichHienThi(string? raw, string? loaiNhienLieu = null)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            string trimmed = raw.Trim();

            if (ThuChuanHoaDungTich(trimmed, loaiNhienLieu, out string chuan, out _))
                return chuan;

            var kwhMatch = RegexTrichKwh.Match(trimmed);
            if (kwhMatch.Success)
            {
                string numStr = kwhMatch.Groups[1].Value.Replace(',', '.');
                if (decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal kwh))
                    return $"{kwh.ToString("0.##", CultureInfo.InvariantCulture)} kWh";
            }

            var litMatch = RegexTrichLit.Match(trimmed);
            if (litMatch.Success)
            {
                string numStr = litMatch.Groups[1].Value.Replace(',', '.');
                if (decimal.TryParse(numStr, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal lit))
                    return $"{lit.ToString("0.0#", CultureInfo.InvariantCulture)}L";
            }

            return trimmed;
        }

        public List<Xe> LayTatCaXe()
        {
            try
            {
                DamBaoDuLieuXeBoSung();

                using var context = new AppDbContext();
                var list = context.Xes
                    .AsNoTracking()
                    .OrderByDescending(x => x.MaXe)
                    .ToList();
                foreach (var xe in list)
                {
                    xe.DungTichDongCo = RutGonDungTichHienThi(xe.DungTichDongCo, xe.LoaiNhienLieu);
                }
                return list;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.LayTatCaXe");
                return new List<Xe>();
            }
        }

        public List<Xe> LayXeSanSang()
        {
            try
            {
                DamBaoDuLieuXeBoSung();

                using var context = new AppDbContext();
                var list = context.Xes
                    .AsNoTracking()
                    .Where(x => x.TrangThaiVatLy == TrangThaiSanSang)
                    .OrderBy(x => x.TenXe)
                    .ToList();
                foreach (var xe in list)
                {
                    xe.DungTichDongCo = RutGonDungTichHienThi(xe.DungTichDongCo, xe.LoaiNhienLieu);
                }
                return list;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.LayXeSanSang");
                return new List<Xe>();
            }
        }

        public bool KiemTraTrungBienSo(string bienSo, int? excludeMaXe = null)
        {
            if (string.IsNullOrWhiteSpace(bienSo))
                return false;

            try
            {
                string normalized = bienSo.Trim().ToUpperInvariant();
                using var context = new AppDbContext();
                return context.Xes.Any(x =>
                    x.BienSo.ToUpper() == normalized &&
                    (!excludeMaXe.HasValue || x.MaXe != excludeMaXe.Value));
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.KiemTraTrungBienSo");
                return false;
            }
        }

        private static bool KiemTraDuLieuXeHopLe(Xe xe, out string thongBao)
        {
            thongBao = string.Empty;

            if (!BienSoHopLe(xe.BienSo))
            {
                thongBao = "Nhập sai định dạng, vui lòng nhập lại, ví dụ: 71AH-036.11.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(xe.TenXe))
            {
                thongBao = "Tên xe không được để trống.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(xe.HangXe))
            {
                thongBao = "Hãng xe không được để trống.";
                return false;
            }

            int maxYear = DateTime.Now.Year + 1;
            if (xe.NamSanXuat < 1990 || xe.NamSanXuat > maxYear)
            {
                thongBao = $"Năm sản xuất phải lớn hơn 0 (từ 1990 đến {maxYear}), vui lòng nhập lại, ví dụ: 2024.";
                return false;
            }

            if (xe.SoChoNgoi < 2 || xe.SoChoNgoi > 50)
            {
                thongBao = "Số chỗ ngồi phải lớn hơn 0 (từ 2 đến 50 chỗ), vui lòng nhập lại, ví dụ: 5.";
                return false;
            }

            if (xe.SoKmHienTai < 0)
            {
                thongBao = "Số km không được là số âm, vui lòng nhập lại, ví dụ: 15000.";
                return false;
            }

            if (xe.MaLuc < 30 || xe.MaLuc > 2000)
            {
                thongBao = "Mã lực phải lớn hơn 0 (từ 30 đến 2000 HP), vui lòng nhập lại, ví dụ: 156.";
                return false;
            }

            if (xe.GioiHanKmNgay < 50 || xe.GioiHanKmNgay > 2000)
            {
                thongBao = "Giới hạn km/ngày phải lớn hơn 0 (từ 50 đến 2000 km), vui lòng nhập lại, ví dụ: 300.";
                return false;
            }

            if (xe.GiaThueNgay <= 0)
            {
                thongBao = "Giá thuê phải lớn hơn 0, vui lòng nhập lại, ví dụ: 1200000.";
                return false;
            }

            if (!ThuChuanHoaDungTich(xe.DungTichDongCo, xe.LoaiNhienLieu, out string dungTichChuan, out string loiDungTich))
            {
                thongBao = loiDungTich;
                return false;
            }
            xe.DungTichDongCo = dungTichChuan;

            return true;
        }

        public bool ThemXe(Xe xe, out string thongBao)
        {
            thongBao = string.Empty;
            if (xe == null)
            {
                thongBao = "Dữ liệu phương tiện không hợp lệ.";
                return false;
            }

            try
            {
                xe.BienSo = (xe.BienSo ?? string.Empty).Trim().ToUpperInvariant();
                xe.TenXe = (xe.TenXe ?? string.Empty).Trim();
                xe.HangXe = (xe.HangXe ?? string.Empty).Trim();
                xe.PhanKhuc = string.IsNullOrWhiteSpace(xe.PhanKhuc) ? "Sedan" : xe.PhanKhuc.Trim();
                xe.HopSo = string.IsNullOrWhiteSpace(xe.HopSo) ? "Tự động" : xe.HopSo.Trim();
                xe.LoaiNhienLieu = string.IsNullOrWhiteSpace(xe.LoaiNhienLieu) ? "Xăng" : xe.LoaiNhienLieu.Trim();
                xe.DungTichDongCo = (xe.DungTichDongCo ?? string.Empty).Trim();
                xe.HinhAnh = (xe.HinhAnh ?? string.Empty).Trim();
                xe.TrangThaiVatLy = string.IsNullOrWhiteSpace(xe.TrangThaiVatLy)
                    ? TrangThaiSanSang
                    : xe.TrangThaiVatLy.Trim();

                if (!KiemTraDuLieuXeHopLe(xe, out thongBao))
                {
                    return false;
                }

                using var context = new AppDbContext();
                if (context.Xes.Any(x => x.BienSo.ToUpper() == xe.BienSo))
                {
                    thongBao = $"Biển số '{xe.BienSo}' đã tồn tại trong hệ thống.";
                    return false;
                }

                context.Xes.Add(xe);
                context.SaveChanges();

                LogService.GhiNhatKy(
                    "ThemXe",
                    $"Xe #{xe.MaXe}",
                    $"Thêm xe {xe.TenXe} ({xe.BienSo}) · {xe.PhanKhuc} · {xe.MaLuc} HP · {xe.GiaThueNgay:N0}đ/ngày");

                thongBao = $"Đã thêm phương tiện {xe.TenXe} ({xe.BienSo}) thành công.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.ThemXe");
                thongBao = $"Lỗi khi thêm phương tiện: {ex.Message}";
                return false;
            }
        }

        public bool CapNhatXe(Xe xe, out string thongBao)
        {
            thongBao = string.Empty;
            if (xe == null)
            {
                thongBao = "Dữ liệu phương tiện không hợp lệ.";
                return false;
            }

            try
            {
                xe.BienSo = (xe.BienSo ?? string.Empty).Trim().ToUpperInvariant();
                xe.TenXe = (xe.TenXe ?? string.Empty).Trim();
                xe.HangXe = (xe.HangXe ?? string.Empty).Trim();

                if (!KiemTraDuLieuXeHopLe(xe, out thongBao))
                {
                    return false;
                }

                using var context = new AppDbContext();
                var existing = context.Xes.FirstOrDefault(x => x.MaXe == xe.MaXe);
                if (existing == null)
                {
                    thongBao = "Không tìm thấy phương tiện cần cập nhật.";
                    return false;
                }

                string bienSoMoi = xe.BienSo;
                if (context.Xes.Any(x => x.BienSo.ToUpper() == bienSoMoi && x.MaXe != xe.MaXe))
                {
                    thongBao = $"Biển số '{bienSoMoi}' đã được sử dụng cho phương tiện khác.";
                    return false;
                }

                string trangThaiMoi = string.IsNullOrWhiteSpace(xe.TrangThaiVatLy)
                    ? existing.TrangThaiVatLy
                    : xe.TrangThaiVatLy.Trim();

                // BR-01: Chặn tự ý đổi trạng thái vật lý nếu xe đang thuê hoặc đang có đơn thuê/đặt hoạt động
                if (trangThaiMoi != existing.TrangThaiVatLy
                    && (existing.TrangThaiVatLy == TrangThaiDangThue || CoDonThueDangHoatDong(context, xe.MaXe)))
                {
                    thongBao = $"Vi phạm BR-01: Xe {existing.BienSo} đang có đơn thuê/đặt hoạt động, không thể đổi trạng thái trực tiếp.";
                    return false;
                }

                existing.BienSo = bienSoMoi;
                existing.TenXe = xe.TenXe;
                existing.HangXe = xe.HangXe;
                existing.PhanKhuc = string.IsNullOrWhiteSpace(xe.PhanKhuc) ? existing.PhanKhuc : xe.PhanKhuc.Trim();
                existing.NamSanXuat = xe.NamSanXuat;
                existing.SoChoNgoi = xe.SoChoNgoi;
                existing.HopSo = (xe.HopSo ?? string.Empty).Trim();
                existing.LoaiNhienLieu = (xe.LoaiNhienLieu ?? string.Empty).Trim();
                existing.MaLuc = xe.MaLuc;
                existing.DungTichDongCo = (xe.DungTichDongCo ?? string.Empty).Trim();
                existing.GioiHanKmNgay = xe.GioiHanKmNgay;
                existing.GiaThueNgay = xe.GiaThueNgay;
                existing.SoKmHienTai = xe.SoKmHienTai;
                existing.TrangThaiVatLy = trangThaiMoi;
                existing.HinhAnh = (xe.HinhAnh ?? string.Empty).Trim();

                context.SaveChanges();

                LogService.GhiNhatKy(
                    "CapNhatXe",
                    $"Xe #{existing.MaXe}",
                    $"Cập nhật xe {existing.TenXe} ({existing.BienSo}) · {existing.MaLuc} HP · {existing.GiaThueNgay:N0}đ/ngày · {existing.TrangThaiVatLy}");

                thongBao = $"Đã cập nhật thông tin xe {existing.TenXe} ({existing.BienSo}).";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.CapNhatXe");
                thongBao = $"Lỗi khi cập nhật phương tiện: {ex.Message}";
                return false;
            }
        }

        /// <summary>
        /// Bật / tắt trạng thái Bảo trì theo quy tắc BR-01.
        /// </summary>
        public bool ChuyenTrangThaiBaoTri(int maXe, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                var xe = context.Xes.FirstOrDefault(x => x.MaXe == maXe);
                if (xe == null)
                {
                    thongBao = "Không tìm thấy phương tiện trong CSDL.";
                    return false;
                }

                if (xe.TrangThaiVatLy == TrangThaiDangThue || CoDonThueDangHoatDong(context, maXe))
                {
                    thongBao = $"Vi phạm BR-01: Không thể chuyển bảo trì xe {xe.BienSo} vì xe đang có đơn thuê/đặt hoạt động.";
                    return false;
                }

                if (xe.TrangThaiVatLy == TrangThaiNgungHoatDong)
                {
                    thongBao = $"Xe {xe.BienSo} đang ở trạng thái Ngưng hoạt động. Hãy khôi phục xe trước khi đưa đi bảo trì.";
                    return false;
                }

                if (xe.TrangThaiVatLy == TrangThaiBaoTri)
                {
                    xe.TrangThaiVatLy = TrangThaiSanSang;
                    thongBao = $"Xe {xe.TenXe} ({xe.BienSo}) đã hoàn tất bảo trì và quay lại trạng thái Sẵn sàng.";
                }
                else
                {
                    xe.TrangThaiVatLy = TrangThaiBaoTri;
                    thongBao = $"Đã chuyển xe {xe.TenXe} ({xe.BienSo}) sang trạng thái Bảo trì.";
                }

                context.SaveChanges();
                LogService.GhiNhatKy(
                    "DoiTrangThaiBaoTri",
                    $"Xe #{maXe}",
                    $"Chuyển trạng thái bảo trì xe {xe.BienSo} -> {xe.TrangThaiVatLy}");
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.ChuyenTrangThaiBaoTri");
                thongBao = $"Lỗi cập nhật trạng thái bảo trì: {ex.Message}";
                return false;
            }
        }

        /// <summary>
        /// Xóa mềm (BR-01): chuyển sang Ngưng hoạt động hoặc khôi phục về Sẵn sàng.
        /// </summary>
        public bool XoaMemXe(int maXe, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                var xe = context.Xes.FirstOrDefault(x => x.MaXe == maXe);
                if (xe == null)
                {
                    thongBao = "Không tìm thấy phương tiện trong CSDL.";
                    return false;
                }

                if (xe.TrangThaiVatLy == TrangThaiNgungHoatDong)
                {
                    xe.TrangThaiVatLy = TrangThaiSanSang;
                    context.SaveChanges();
                    LogService.GhiNhatKy("KhoiPhucXe", $"Xe #{maXe}", $"Khôi phục xe {xe.BienSo} -> {TrangThaiSanSang}");
                    thongBao = $"Đã khôi phục xe {xe.TenXe} ({xe.BienSo}) về trạng thái Sẵn sàng.";
                    return true;
                }

                if (xe.TrangThaiVatLy == TrangThaiDangThue || CoDonThueDangHoatDong(context, maXe))
                {
                    thongBao = $"Vi phạm BR-01: Không thể ngưng hoạt động xe {xe.BienSo} vì xe đang có đơn thuê/đặt hoạt động.";
                    return false;
                }

                xe.TrangThaiVatLy = TrangThaiNgungHoatDong;
                context.SaveChanges();
                LogService.GhiNhatKy("NgungHoatDongXe", $"Xe #{maXe}", $"Chuyển xe {xe.BienSo} -> {TrangThaiNgungHoatDong}");
                thongBao = $"Đã chuyển xe {xe.TenXe} ({xe.BienSo}) sang trạng thái Ngưng hoạt động.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.XoaMemXe");
                thongBao = $"Lỗi thao tác xe: {ex.Message}";
                return false;
            }
        }

        /// <summary>
        /// Xóa cứng phương tiện (chặn tuyệt đối theo BR-01 nếu xe đang có đơn thuê hoặc đã từng phát sinh hợp đồng).
        /// </summary>
        public bool XoaXeVinhVien(int maXe, out string thongBao)
        {
            thongBao = string.Empty;
            try
            {
                using var context = new AppDbContext();
                var xe = context.Xes.FirstOrDefault(x => x.MaXe == maXe);
                if (xe == null)
                {
                    thongBao = "Không tìm thấy phương tiện cần xóa.";
                    return false;
                }

                if (xe.TrangThaiVatLy == TrangThaiDangThue || CoDonThueDangHoatDong(context, maXe))
                {
                    thongBao = $"Vi phạm BR-01: Không thể xóa xe {xe.BienSo} vì xe đang có đơn thuê/đặt hoạt động.";
                    return false;
                }

                if (context.DonThues.Any(d => d.MaXe == maXe))
                {
                    thongBao = $"Vi phạm BR-01: Xe {xe.TenXe} ({xe.BienSo}) đã có lịch sử đơn thuê nên không được phép xóa cứng. Vui lòng dùng nút Ngưng hoạt động để giữ toàn vẹn dữ liệu.";
                    return false;
                }

                string info = $"{xe.TenXe} ({xe.BienSo})";
                context.Xes.Remove(xe);
                context.SaveChanges();

                LogService.GhiNhatKy("XoaXeVinhVien", $"Xe #{maXe}", $"Xóa vĩnh viễn xe {info} (chưa có lịch sử đơn thuê)");
                thongBao = $"Đã xóa vĩnh viễn phương tiện {info}.";
                return true;
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "VehicleService.XoaXeVinhVien");
                thongBao = $"Lỗi khi xóa phương tiện: {ex.Message}";
                return false;
            }
        }

        private static bool CoDonThueDangHoatDong(AppDbContext context, int maXe)
        {
            return context.DonThues.Any(d =>
                d.MaXe == maXe &&
                TrangThaiDonActive.Contains(d.TrangThai));
        }
    }
}
