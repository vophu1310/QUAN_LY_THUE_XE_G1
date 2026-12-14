using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using QUAN_LY_THUE_XE.Data;
using QUAN_LY_THUE_XE.Models;

namespace QUAN_LY_THUE_XE.Services
{
    public enum DashboardTimeRange
    {
        Last30Days,
        Last6Months,
        ThisYear
    }

    public class RevenueBucketDto
    {
        public string Nhan { get; set; } = string.Empty;
        public decimal DoanhThuThucTe { get; set; }
        public decimal DoanhThuDuKien { get; set; }
        public int SoHopDong { get; set; }
    }

    public class FleetStatusItemDto
    {
        public string TenTrangThai { get; set; } = string.Empty;
        public string MaMau { get; set; } = "#1E604A";
        public int SoLuong { get; set; }
        public double TyLePhanTram { get; set; }
        public string TyLeText => $"{TyLePhanTram:0.#}%";
    }

    public class SegmentStatDto
    {
        public string PhanKhuc { get; set; } = string.Empty;
        public string MaMau { get; set; } = "#1E604A";
        public int SoLuongXe { get; set; }
        public int SoLuotThue { get; set; }
        public decimal DoanhThu { get; set; }
    }

    public class TopVehicleStatDto
    {
        public int Hang { get; set; }
        public string TenXe { get; set; } = string.Empty;
        public string BienSo { get; set; } = string.Empty;
        public string PhanKhuc { get; set; } = string.Empty;
        public int SoLuotThue { get; set; }
        public decimal TongDoanhThu { get; set; }
        public string TrangThaiHienThi { get; set; } = string.Empty;
    }

    public class RecentOrderStatDto
    {
        public int MaDon { get; set; }
        public string MaDonHienThi => $"#DH{MaDon:D4}";
        public string TenKhachHang { get; set; } = string.Empty;
        public string ThongTinXe { get; set; } = string.Empty;
        public string ThoiGianThue { get; set; } = string.Empty;
        public string TrangThaiMa { get; set; } = string.Empty;
        public string TrangThaiHienThi { get; set; } = string.Empty;
        public string MauNenBadge { get; set; } = "#F1F5F9";
        public string MauChuBadge { get; set; } = "#334155";
        public decimal GiaTriDon { get; set; }
    }

    public class DashboardSnapshotDto
    {
        public decimal TongDoanhThuThucTe { get; set; }
        public decimal DoanhThuDuKien { get; set; }
        public decimal TongPhuPhi { get; set; }

        public int TongSoXe { get; set; }
        public int SoXeHoatDong { get; set; }
        public int SoXeSanSang { get; set; }
        public int SoXeDangThue { get; set; }
        public int SoXeBaoTri { get; set; }
        public int SoXeNgungHoatDong { get; set; }
        public int SoXeDangKhaiThac { get; set; }
        public double TyLeLapDayPhanTram { get; set; }

        public int TongDonThue { get; set; }
        public int SoDonChoDuyet { get; set; }
        public int SoDonDangChay { get; set; }
        public int SoDonHoanThanh { get; set; }
        public int SoDonHuyHoacHetHan { get; set; }

        public int TongKhachHang { get; set; }
        public int SoKhachCanhBao { get; set; }
        public int SoKhachBlacklist { get; set; }

        public List<RevenueBucketDto> BieuDoDoanhThu { get; set; } = new();
        public List<FleetStatusItemDto> CoCauTrangThaiXe { get; set; } = new();
        public List<SegmentStatDto> ThongKePhanKhuc { get; set; } = new();
        public List<TopVehicleStatDto> TopXeHieuSuat { get; set; } = new();
        public List<RecentOrderStatDto> HopDongGanNhat { get; set; } = new();
    }

    public class DashboardService
    {
        private static readonly string[] TrangThaiDuKien = { "ChoDuyet", "ChoCoc", "DaCoc", "DangThue" };
        private static readonly string[] TrangThaiDangChay = { "ChoCoc", "DaCoc", "DangThue" };
        private static readonly string[] TrangThaiHuy = { "DaHuy", "HetHan" };

        public DashboardSnapshotDto LayDuLieuTongQuan(DashboardTimeRange range)
        {
            var result = new DashboardSnapshotDto();

            try
            {
                var vehicleService = new VehicleService();
                var danhSachXe = vehicleService.LayTatCaXe();

                using var context = new AppDbContext();
                var danhSachDon = context.DonThues
                    .AsNoTracking()
                    .Include(d => d.Xe)
                    .Include(d => d.KhachHang)
                    .Include(d => d.HoaDon)
                    .Include(d => d.DanhSachPhuPhi)
                    .ToList();

                var danhSachKhach = context.KhachHangs
                    .AsNoTracking()
                    .ToList();

                DateTime today = DateTime.Today;

                result.TongSoXe = danhSachXe.Count;
                result.SoXeSanSang = danhSachXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiSanSang);
                result.SoXeDangThue = danhSachXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiDangThue);
                result.SoXeBaoTri = danhSachXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiBaoTri);
                result.SoXeNgungHoatDong = danhSachXe.Count(x => x.TrangThaiVatLy == VehicleService.TrangThaiNgungHoatDong);
                result.SoXeHoatDong = result.TongSoXe - result.SoXeNgungHoatDong;

                var xeCoDonHomNay = danhSachDon
                    .Where(d => (d.TrangThai == "DangThue" || d.TrangThai == "DaCoc")
                                && d.NgayBatDau.Date <= today
                                && today <= d.NgayKetThuc.Date)
                    .Select(d => d.MaXe)
                    .ToHashSet();

                result.SoXeDangKhaiThac = danhSachXe.Count(x =>
                    x.TrangThaiVatLy != VehicleService.TrangThaiNgungHoatDong &&
                    (x.TrangThaiVatLy == VehicleService.TrangThaiDangThue || xeCoDonHomNay.Contains(x.MaXe)));

                result.TyLeLapDayPhanTram = result.SoXeHoatDong > 0
                    ? Math.Round((double)result.SoXeDangKhaiThac * 100.0 / result.SoXeHoatDong, 1)
                    : 0;

                result.TongKhachHang = danhSachKhach.Count;
                result.SoKhachCanhBao = danhSachKhach.Count(k =>
                    !string.IsNullOrWhiteSpace(k.GhiChu) &&
                    k.GhiChu.Contains("[CANH_BAO]", StringComparison.OrdinalIgnoreCase));
                result.SoKhachBlacklist = danhSachKhach.Count(k =>
                    !string.IsNullOrWhiteSpace(k.GhiChu) &&
                    k.GhiChu.Contains("[BLACKLIST]", StringComparison.OrdinalIgnoreCase));

                result.TongDonThue = danhSachDon.Count;
                result.SoDonChoDuyet = danhSachDon.Count(d => d.TrangThai == "ChoDuyet");
                result.SoDonDangChay = danhSachDon.Count(d => TrangThaiDangChay.Contains(d.TrangThai));
                result.SoDonHoanThanh = danhSachDon.Count(d => d.TrangThai == "HoanThanh" || d.HoaDon != null);
                result.SoDonHuyHoacHetHan = danhSachDon.Count(d => TrangThaiHuy.Contains(d.TrangThai));

                foreach (var don in danhSachDon)
                {
                    if (LaDonThucThu(don))
                    {
                        result.TongDoanhThuThucTe += TinhDoanhThuThucTe(don);
                        result.TongPhuPhi += TinhPhuPhi(don);
                    }
                    else if (TrangThaiDuKien.Contains(don.TrangThai))
                    {
                        result.DoanhThuDuKien += don.TienThueDuKien;
                    }
                }

                result.CoCauTrangThaiXe = TaoCoCauTrangThaiXe(result);
                result.BieuDoDoanhThu = TaoDuLieuBieuDoDoanhThu(danhSachDon, range, today);
                result.ThongKePhanKhuc = TaoThongKePhanKhuc(danhSachXe, danhSachDon);
                result.TopXeHieuSuat = TaoTopXeHieuSuat(danhSachXe, danhSachDon);
                result.HopDongGanNhat = TaoDanhSachHopDongGanNhat(danhSachDon);
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "DashboardService.LayDuLieuTongQuan");
            }

            return result;
        }

        private static bool LaDonThucThu(DonThue don)
        {
            return don.HoaDon != null || don.TrangThai == "HoanThanh";
        }

        private static decimal TinhPhuPhi(DonThue don)
        {
            if (don.HoaDon != null)
                return don.HoaDon.TongPhuPhi;
            return don.DanhSachPhuPhi?.Sum(p => p.SoTien) ?? 0m;
        }

        private static decimal TinhDoanhThuThucTe(DonThue don)
        {
            if (don.HoaDon != null)
                return don.HoaDon.TienThueThucTe + don.HoaDon.TongPhuPhi;

            decimal phuPhi = don.DanhSachPhuPhi?.Sum(p => p.SoTien) ?? 0m;
            return don.TienThueDuKien + phuPhi;
        }

        private static DateTime LayNgayGhiNhanDoanhThu(DonThue don)
        {
            if (don.HoaDon != null)
                return don.HoaDon.NgayThanhToan;
            if (don.TrangThai == "HoanThanh")
                return don.NgayKetThuc;
            return don.NgayBatDau;
        }

        private static List<FleetStatusItemDto> TaoCoCauTrangThaiXe(DashboardSnapshotDto s)
        {
            double total = Math.Max(1, s.TongSoXe);
            return new List<FleetStatusItemDto>
            {
                new()
                {
                    TenTrangThai = "Sẵn sàng",
                    MaMau = "#16A34A",
                    SoLuong = s.SoXeSanSang,
                    TyLePhanTram = Math.Round(s.SoXeSanSang * 100.0 / total, 1)
                },
                new()
                {
                    TenTrangThai = "Đang thuê",
                    MaMau = "#EA580C",
                    SoLuong = s.SoXeDangThue,
                    TyLePhanTram = Math.Round(s.SoXeDangThue * 100.0 / total, 1)
                },
                new()
                {
                    TenTrangThai = "Bảo trì",
                    MaMau = "#DC2626",
                    SoLuong = s.SoXeBaoTri,
                    TyLePhanTram = Math.Round(s.SoXeBaoTri * 100.0 / total, 1)
                },
                new()
                {
                    TenTrangThai = "Ngưng hoạt động",
                    MaMau = "#94A3B8",
                    SoLuong = s.SoXeNgungHoatDong,
                    TyLePhanTram = Math.Round(s.SoXeNgungHoatDong * 100.0 / total, 1)
                }
            };
        }

        private static List<RevenueBucketDto> TaoDuLieuBieuDoDoanhThu(
            List<DonThue> danhSachDon,
            DashboardTimeRange range,
            DateTime today)
        {
            var buckets = new List<RevenueBucketDto>();

            if (range == DashboardTimeRange.Last30Days)
            {
                DateTime start = today.AddDays(-29);
                for (int i = 0; i < 5; i++)
                {
                    DateTime from = start.AddDays(i * 6);
                    DateTime to = i == 4 ? today.AddDays(7) : from.AddDays(5);
                    string label = i == 4 ? $"{from:dd/MM}–Nay" : $"{from:dd/MM}–{to:dd/MM}";

                    var donTrongKy = danhSachDon.Where(d =>
                    {
                        DateTime dt = LayNgayGhiNhanDoanhThu(d).Date;
                        return dt >= from && dt <= to;
                    }).ToList();

                    buckets.Add(new RevenueBucketDto
                    {
                        Nhan = label,
                        DoanhThuThucTe = donTrongKy.Where(LaDonThucThu).Sum(TinhDoanhThuThucTe),
                        DoanhThuDuKien = donTrongKy.Where(d => !LaDonThucThu(d) && TrangThaiDuKien.Contains(d.TrangThai)).Sum(d => d.TienThueDuKien),
                        SoHopDong = donTrongKy.Count(d => !TrangThaiHuy.Contains(d.TrangThai))
                    });
                }
                return buckets;
            }

            if (range == DashboardTimeRange.ThisYear)
            {
                int year = today.Year;
                for (int month = 1; month <= 12; month++)
                {
                    var donTrongThang = danhSachDon.Where(d =>
                    {
                        DateTime dt = LayNgayGhiNhanDoanhThu(d);
                        return dt.Year == year && dt.Month == month;
                    }).ToList();

                    buckets.Add(new RevenueBucketDto
                    {
                        Nhan = $"T{month}",
                        DoanhThuThucTe = donTrongThang.Where(LaDonThucThu).Sum(TinhDoanhThuThucTe),
                        DoanhThuDuKien = donTrongThang.Where(d => !LaDonThucThu(d) && TrangThaiDuKien.Contains(d.TrangThai)).Sum(d => d.TienThueDuKien),
                        SoHopDong = donTrongThang.Count(d => !TrangThaiHuy.Contains(d.TrangThai))
                    });
                }
                return buckets;
            }

            DateTime firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
            for (int i = 0; i < 6; i++)
            {
                DateTime m = firstMonth.AddMonths(i);
                var donTrongThang = danhSachDon.Where(d =>
                {
                    DateTime dt = LayNgayGhiNhanDoanhThu(d);
                    return dt.Year == m.Year && dt.Month == m.Month;
                }).ToList();

                buckets.Add(new RevenueBucketDto
                {
                    Nhan = $"T{m.Month:D2}/{m:yy}",
                    DoanhThuThucTe = donTrongThang.Where(LaDonThucThu).Sum(TinhDoanhThuThucTe),
                    DoanhThuDuKien = donTrongThang.Where(d => !LaDonThucThu(d) && TrangThaiDuKien.Contains(d.TrangThai)).Sum(d => d.TienThueDuKien),
                    SoHopDong = donTrongThang.Count(d => !TrangThaiHuy.Contains(d.TrangThai))
                });
            }

            return buckets;
        }

        private static List<SegmentStatDto> TaoThongKePhanKhuc(List<Xe> danhSachXe, List<DonThue> danhSachDon)
        {
            var segments = new (string Ten, string Mau)[]
            {
                ("Sedan", "#0EA5E9"),
                ("SUV", "#1E604A"),
                ("MPV", "#F59E0B")
            };

            var list = new List<SegmentStatDto>();
            foreach (var (ten, mau) in segments)
            {
                var xeCungPhanKhuc = danhSachXe
                    .Where(x => string.Equals(x.PhanKhuc, ten, StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.MaXe)
                    .ToHashSet();

                var donHopLe = danhSachDon
                    .Where(d => xeCungPhanKhuc.Contains(d.MaXe) && !TrangThaiHuy.Contains(d.TrangThai))
                    .ToList();

                decimal doanhThu = donHopLe.Sum(d => LaDonThucThu(d) ? TinhDoanhThuThucTe(d) : d.TienThueDuKien);

                list.Add(new SegmentStatDto
                {
                    PhanKhuc = ten,
                    MaMau = mau,
                    SoLuongXe = xeCungPhanKhuc.Count,
                    SoLuotThue = donHopLe.Count,
                    DoanhThu = doanhThu
                });
            }

            return list;
        }

        private static List<TopVehicleStatDto> TaoTopXeHieuSuat(List<Xe> danhSachXe, List<DonThue> danhSachDon)
        {
            var grouped = danhSachXe.Select(xe =>
            {
                var donHopLe = danhSachDon
                    .Where(d => d.MaXe == xe.MaXe && !TrangThaiHuy.Contains(d.TrangThai))
                    .ToList();

                decimal doanhThu = donHopLe.Sum(d => LaDonThucThu(d) ? TinhDoanhThuThucTe(d) : d.TienThueDuKien);

                return new TopVehicleStatDto
                {
                    TenXe = xe.TenXe,
                    BienSo = xe.BienSo,
                    PhanKhuc = xe.PhanKhuc,
                    SoLuotThue = donHopLe.Count,
                    TongDoanhThu = doanhThu,
                    TrangThaiHienThi = VehicleService.LayTenTrangThaiHienThi(xe.TrangThaiVatLy)
                };
            })
            .OrderByDescending(x => x.TongDoanhThu)
            .ThenByDescending(x => x.SoLuotThue)
            .ThenBy(x => x.TenXe)
            .Take(5)
            .ToList();

            for (int i = 0; i < grouped.Count; i++)
            {
                grouped[i].Hang = i + 1;
            }

            return grouped;
        }

        private static List<RecentOrderStatDto> TaoDanhSachHopDongGanNhat(List<DonThue> danhSachDon)
        {
            return danhSachDon
                .OrderByDescending(d => d.NgayTao)
                .Take(6)
                .Select(d =>
                {
                    var (ten, bg, fg) = LayHienThiTrangThaiDon(d.TrangThai);
                    decimal giaTri = LaDonThucThu(d) ? TinhDoanhThuThucTe(d) : d.TienThueDuKien;
                    return new RecentOrderStatDto
                    {
                        MaDon = d.MaDon,
                        TenKhachHang = d.KhachHang?.HoTen ?? $"Khách #{d.MaKH}",
                        ThongTinXe = d.Xe != null ? $"{d.Xe.TenXe} ({d.Xe.BienSo})" : $"Xe #{d.MaXe}",
                        ThoiGianThue = $"{d.NgayBatDau:dd/MM} → {d.NgayKetThuc:dd/MM}",
                        TrangThaiMa = d.TrangThai,
                        TrangThaiHienThi = ten,
                        MauNenBadge = bg,
                        MauChuBadge = fg,
                        GiaTriDon = giaTri
                    };
                })
                .ToList();
        }

        public static (string Ten, string MauNen, string MauChu) LayHienThiTrangThaiDon(string? trangThai)
        {
            return trangThai switch
            {
                "ChoDuyet" => ("Chờ duyệt", "#FEF3C7", "#B45309"),
                "ChoCoc" => ("Chờ cọc", "#E0F2FE", "#0369A1"),
                "DaCoc" => ("Đã cọc", "#DBEAFE", "#1D4ED8"),
                "DangThue" => ("Đang thuê", "#FFEDD5", "#C2410C"),
                "HoanThanh" => ("Hoàn thành", "#DCFCE7", "#166534"),
                "DaHuy" => ("Đã hủy", "#FEE2E2", "#B91C1C"),
                "HetHan" => ("Hết hạn", "#F1F5F9", "#475569"),
                _ => (trangThai ?? "Không rõ", "#F1F5F9", "#334155")
            };
        }
    }
}

