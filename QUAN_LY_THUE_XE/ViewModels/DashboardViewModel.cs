using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using QUAN_LY_THUE_XE.Helpers;
using QUAN_LY_THUE_XE.Services;
using SkiaSharp;

namespace QUAN_LY_THUE_XE.ViewModels
{
    public class DashboardViewModel : BaseViewModel
    {
        private readonly DashboardService _dashboardService = new();
        private static readonly SKTypeface VietnameseTypeface = SKTypeface.FromFamilyName("Segoe UI");

        static DashboardViewModel()
        {
            try
            {
                LiveCharts.Configure(config =>
                    config.HasGlobalSKTypeface(VietnameseTypeface));
            }
            catch
            {
            }
        }

        public string TieuDe => "Tổng quan Hệ thống (KPI & Thống kê)";
        public string MoTa => "Theo dõi doanh thu, tỷ lệ lấp đầy đội xe và hiệu suất khai thác phương tiện";

        public SolidColorPaint ChartLegendPaint { get; } = new(SKColor.Parse("#334155"))
        {
            SKTypeface = VietnameseTypeface
        };

        public SolidColorPaint ChartTooltipPaint { get; } = new(SKColor.Parse("#0F172A"))
        {
            SKTypeface = VietnameseTypeface
        };

        private string _selectedRangeKey = "6Thang";
        public string SelectedRangeKey
        {
            get => _selectedRangeKey;
            set
            {
                if (SetProperty(ref _selectedRangeKey, value))
                {
                    OnPropertyChanged(nameof(TieuDeBieuDoDoanhThu));
                    TaiDuLieu();
                }
            }
        }

        public string TieuDeBieuDoDoanhThu => _selectedRangeKey switch
        {
            "30Ngay" => "Biểu đồ Doanh thu — 30 ngày gần nhất",
            "CaNam" => $"Biểu đồ Doanh thu — Năm {DateTime.Today.Year}",
            _ => "Biểu đồ Doanh thu — 6 tháng gần nhất"
        };

        private string _thoiGianCapNhat = string.Empty;
        public string ThoiGianCapNhat
        {
            get => _thoiGianCapNhat;
            set => SetProperty(ref _thoiGianCapNhat, value);
        }

        private decimal _tongDoanhThuThucTe;
        public decimal TongDoanhThuThucTe
        {
            get => _tongDoanhThuThucTe;
            set => SetProperty(ref _tongDoanhThuThucTe, value);
        }

        private decimal _doanhThuDuKien;
        public decimal DoanhThuDuKien
        {
            get => _doanhThuDuKien;
            set => SetProperty(ref _doanhThuDuKien, value);
        }

        private decimal _tongPhuPhi;
        public decimal TongPhuPhi
        {
            get => _tongPhuPhi;
            set => SetProperty(ref _tongPhuPhi, value);
        }

        private int _tongSoXe;
        public int TongSoXe
        {
            get => _tongSoXe;
            set => SetProperty(ref _tongSoXe, value);
        }

        private int _soXeHoatDong;
        public int SoXeHoatDong
        {
            get => _soXeHoatDong;
            set => SetProperty(ref _soXeHoatDong, value);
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

        private int _soXeDangKhaiThac;
        public int SoXeDangKhaiThac
        {
            get => _soXeDangKhaiThac;
            set => SetProperty(ref _soXeDangKhaiThac, value);
        }

        private double _tyLeLapDayPhanTram;
        public double TyLeLapDayPhanTram
        {
            get => _tyLeLapDayPhanTram;
            set
            {
                if (SetProperty(ref _tyLeLapDayPhanTram, value))
                {
                    OnPropertyChanged(nameof(TyLeLapDayHienThi));
                }
            }
        }

        public string TyLeLapDayHienThi => $"{TyLeLapDayPhanTram:0.#}%";

        private int _tongDonThue;
        public int TongDonThue
        {
            get => _tongDonThue;
            set => SetProperty(ref _tongDonThue, value);
        }

        private int _soDonChoDuyet;
        public int SoDonChoDuyet
        {
            get => _soDonChoDuyet;
            set => SetProperty(ref _soDonChoDuyet, value);
        }

        private int _soDonDangChay;
        public int SoDonDangChay
        {
            get => _soDonDangChay;
            set => SetProperty(ref _soDonDangChay, value);
        }

        private int _soDonHoanThanh;
        public int SoDonHoanThanh
        {
            get => _soDonHoanThanh;
            set => SetProperty(ref _soDonHoanThanh, value);
        }

        private int _tongKhachHang;
        public int TongKhachHang
        {
            get => _tongKhachHang;
            set => SetProperty(ref _tongKhachHang, value);
        }

        private string _tomTatDoiXe = string.Empty;
        public string TomTatDoiXe
        {
            get => _tomTatDoiXe;
            set => SetProperty(ref _tomTatDoiXe, value);
        }

        private string _tomTatHopDong = string.Empty;
        public string TomTatHopDong
        {
            get => _tomTatHopDong;
            set => SetProperty(ref _tomTatHopDong, value);
        }

        private string _tomTatKhachHang = string.Empty;
        public string TomTatKhachHang
        {
            get => _tomTatKhachHang;
            set => SetProperty(ref _tomTatKhachHang, value);
        }

        private string _tomTatDoanhThu = string.Empty;
        public string TomTatDoanhThu
        {
            get => _tomTatDoanhThu;
            set => SetProperty(ref _tomTatDoanhThu, value);
        }

        private ISeries[] _doanhThuSeries = Array.Empty<ISeries>();
        public ISeries[] DoanhThuSeries
        {
            get => _doanhThuSeries;
            set => SetProperty(ref _doanhThuSeries, value);
        }

        private Axis[] _doanhThuXAxes = Array.Empty<Axis>();
        public Axis[] DoanhThuXAxes
        {
            get => _doanhThuXAxes;
            set => SetProperty(ref _doanhThuXAxes, value);
        }

        private Axis[] _doanhThuYAxes = Array.Empty<Axis>();
        public Axis[] DoanhThuYAxes
        {
            get => _doanhThuYAxes;
            set => SetProperty(ref _doanhThuYAxes, value);
        }

        private ISeries[] _trangThaiXeSeries = Array.Empty<ISeries>();
        public ISeries[] TrangThaiXeSeries
        {
            get => _trangThaiXeSeries;
            set => SetProperty(ref _trangThaiXeSeries, value);
        }

        private ISeries[] _phanKhucSeries = Array.Empty<ISeries>();
        public ISeries[] PhanKhucSeries
        {
            get => _phanKhucSeries;
            set => SetProperty(ref _phanKhucSeries, value);
        }

        private Axis[] _phanKhucXAxes = Array.Empty<Axis>();
        public Axis[] PhanKhucXAxes
        {
            get => _phanKhucXAxes;
            set => SetProperty(ref _phanKhucXAxes, value);
        }

        private Axis[] _phanKhucYAxes = Array.Empty<Axis>();
        public Axis[] PhanKhucYAxes
        {
            get => _phanKhucYAxes;
            set => SetProperty(ref _phanKhucYAxes, value);
        }

        public ObservableCollection<FleetStatusItemDto> CoCauTrangThaiXe { get; } = new();
        public ObservableCollection<SegmentStatDto> ThongKePhanKhuc { get; } = new();
        public ObservableCollection<TopVehicleStatDto> TopXeHieuSuat { get; } = new();
        public ObservableCollection<RecentOrderStatDto> HopDongGanNhat { get; } = new();

        public ICommand LamMoiCommand { get; }
        public ICommand ChonKhoangThoiGianCommand { get; }

        public DashboardViewModel()
        {
            LamMoiCommand = new RelayCommand(_ => TaiDuLieu());
            ChonKhoangThoiGianCommand = new RelayCommand(p =>
            {
                if (p is string key && !string.IsNullOrWhiteSpace(key))
                {
                    SelectedRangeKey = key;
                }
            });

            TaiDuLieu();
        }

        public void TaiDuLieu()
        {
            try
            {
                var range = _selectedRangeKey switch
                {
                    "30Ngay" => DashboardTimeRange.Last30Days,
                    "CaNam" => DashboardTimeRange.ThisYear,
                    _ => DashboardTimeRange.Last6Months
                };

                var data = _dashboardService.LayDuLieuTongQuan(range);

                TongDoanhThuThucTe = data.TongDoanhThuThucTe;
                DoanhThuDuKien = data.DoanhThuDuKien;
                TongPhuPhi = data.TongPhuPhi;

                TongSoXe = data.TongSoXe;
                SoXeHoatDong = data.SoXeHoatDong;
                SoXeSanSang = data.SoXeSanSang;
                SoXeDangThue = data.SoXeDangThue;
                SoXeBaoTri = data.SoXeBaoTri;
                SoXeDangKhaiThac = data.SoXeDangKhaiThac;
                TyLeLapDayPhanTram = data.TyLeLapDayPhanTram;

                TongDonThue = data.TongDonThue;
                SoDonChoDuyet = data.SoDonChoDuyet;
                SoDonDangChay = data.SoDonDangChay;
                SoDonHoanThanh = data.SoDonHoanThanh;
                TongKhachHang = data.TongKhachHang;

                TomTatDoanhThu = $"Dự kiến / chờ duyệt: {data.DoanhThuDuKien:N0} đ";
                TomTatDoiXe = $"{data.SoXeSanSang} sẵn sàng · {data.SoXeDangThue} đang thuê · {data.SoXeBaoTri} bảo trì";
                TomTatHopDong = $"{data.SoDonChoDuyet} chờ duyệt · {data.SoDonDangChay} đang chạy · {data.SoDonHoanThanh} hoàn thành";
                TomTatKhachHang = $"{data.TongSoXe} xe đội hình · {data.SoKhachCanhBao} cảnh báo · {data.SoKhachBlacklist} hạn chế";

                CoCauTrangThaiXe.Clear();
                foreach (var item in data.CoCauTrangThaiXe)
                    CoCauTrangThaiXe.Add(item);

                ThongKePhanKhuc.Clear();
                foreach (var item in data.ThongKePhanKhuc)
                    ThongKePhanKhuc.Add(item);

                TopXeHieuSuat.Clear();
                foreach (var item in data.TopXeHieuSuat)
                    TopXeHieuSuat.Add(item);

                HopDongGanNhat.Clear();
                foreach (var item in data.HopDongGanNhat)
                    HopDongGanNhat.Add(item);

                CapNhatBieuDoDoanhThu(data);
                CapNhatBieuDoTrangThaiXe(data);
                CapNhatBieuDoPhanKhuc(data);

                ThoiGianCapNhat = $"Cập nhật lúc {DateTime.Now:HH:mm:ss}";
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "DashboardViewModel.TaiDuLieu");
            }
        }

        private void CapNhatBieuDoDoanhThu(DashboardSnapshotDto data)
        {
            var labels = data.BieuDoDoanhThu.Select(b => b.Nhan).ToArray();
            var thucTe = data.BieuDoDoanhThu.Select(b => (double)b.DoanhThuThucTe).ToArray();
            var duKien = data.BieuDoDoanhThu.Select(b => (double)b.DoanhThuDuKien).ToArray();

            DoanhThuSeries = new ISeries[]
            {
                new ColumnSeries<double>
                {
                    Name = "Doanh thu thực thu",
                    Values = thucTe,
                    Fill = new SolidColorPaint(SKColor.Parse("#1E604A")),
                    MaxBarWidth = 28,
                    Padding = 4
                },
                new ColumnSeries<double>
                {
                    Name = "Dự kiến / Chờ duyệt",
                    Values = duKien,
                    Fill = new SolidColorPaint(SKColor.Parse("#93C5FD")),
                    MaxBarWidth = 28,
                    Padding = 4
                }
            };

            DoanhThuXAxes = new[]
            {
                new Axis
                {
                    Labels = labels,
                    LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")) { SKTypeface = VietnameseTypeface },
                    TextSize = 11.5,
                    SeparatorsPaint = null
                }
            };

            DoanhThuYAxes = new[]
            {
                new Axis
                {
                    MinLimit = 0,
                    LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")) { SKTypeface = VietnameseTypeface },
                    TextSize = 11,
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")) { StrokeThickness = 1 },
                    Labeler = DinhDangTrucTien
                }
            };
        }

        private void CapNhatBieuDoTrangThaiXe(DashboardSnapshotDto data)
        {
            var activeItems = data.CoCauTrangThaiXe.Where(x => x.SoLuong > 0).ToList();
            if (activeItems.Count == 0)
            {
                TrangThaiXeSeries = new ISeries[]
                {
                    new PieSeries<double>
                    {
                        Name = "Chưa có xe",
                        Values = new double[] { 1 },
                        Fill = new SolidColorPaint(SKColor.Parse("#E2E8F0")),
                        InnerRadius = 48
                    }
                };
                return;
            }

            TrangThaiXeSeries = activeItems
                .Select(item => (ISeries)new PieSeries<double>
                {
                    Name = item.TenTrangThai,
                    Values = new double[] { item.SoLuong },
                    Fill = new SolidColorPaint(SKColor.Parse(item.MaMau)),
                    InnerRadius = 48
                })
                .ToArray();
        }

        private void CapNhatBieuDoPhanKhuc(DashboardSnapshotDto data)
        {
            var labels = data.ThongKePhanKhuc.Select(s => s.PhanKhuc).ToArray();
            var soXe = data.ThongKePhanKhuc.Select(s => (double)s.SoLuongXe).ToArray();
            var soLuot = data.ThongKePhanKhuc.Select(s => (double)s.SoLuotThue).ToArray();

            PhanKhucSeries = new ISeries[]
            {
                new ColumnSeries<double>
                {
                    Name = "Số xe",
                    Values = soXe,
                    Fill = new SolidColorPaint(SKColor.Parse("#1E604A")),
                    MaxBarWidth = 26,
                    Padding = 4
                },
                new ColumnSeries<double>
                {
                    Name = "Lượt thuê",
                    Values = soLuot,
                    Fill = new SolidColorPaint(SKColor.Parse("#F59E0B")),
                    MaxBarWidth = 26,
                    Padding = 4
                }
            };

            PhanKhucXAxes = new[]
            {
                new Axis
                {
                    Labels = labels,
                    LabelsPaint = new SolidColorPaint(SKColor.Parse("#334155")) { SKTypeface = VietnameseTypeface },
                    TextSize = 12,
                    SeparatorsPaint = null
                }
            };

            PhanKhucYAxes = new[]
            {
                new Axis
                {
                    MinLimit = 0,
                    MinStep = 1,
                    LabelsPaint = new SolidColorPaint(SKColor.Parse("#64748B")) { SKTypeface = VietnameseTypeface },
                    TextSize = 11,
                    SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")) { StrokeThickness = 1 },
                    Labeler = v => v >= 0 ? $"{v:0}" : string.Empty
                }
            };
        }

        private static string DinhDangTrucTien(double value)
        {
            if (value <= 0) return "0 đ";
            if (value >= 1_000_000_000) return $"{value / 1_000_000_000:0.##} tỷ";
            if (value >= 1_000_000) return $"{value / 1_000_000:0.#} tr";
            if (value >= 1_000) return $"{value / 1_000:0}k";
            return $"{value:0} đ";
        }
    }
}
