using System;
using System.Linq;
using QUAN_LY_THUE_XE.Models;
using QUAN_LY_THUE_XE.Services;

namespace QUAN_LY_THUE_XE.Data
{
    public static class DbInitializer
    {
        public static void SeedData(AppDbContext context)
        {
            try
            {
                context.Database.EnsureCreated();

                // 1. Seed 3 tài khoản mẫu (Admin, NhanVien, KhachHang)
                TaiKhoan? tkKhach1 = null;
                if (!context.TaiKhoans.Any())
                {
                    var tkAdmin = new TaiKhoan
                    {
                        TenDangNhap = "admin",
                        MatKhau = "123456",
                        VaiTro = "Admin",
                        TrangThaiHoatDong = true,
                        NgayTao = DateTime.Now
                    };
                    var tkNhanVien = new TaiKhoan
                    {
                        TenDangNhap = "nhanvien",
                        MatKhau = "123456",
                        VaiTro = "NhanVien",
                        TrangThaiHoatDong = true,
                        NgayTao = DateTime.Now
                    };
                    tkKhach1 = new TaiKhoan
                    {
                        TenDangNhap = "khach1",
                        MatKhau = "123456",
                        VaiTro = "KhachHang",
                        TrangThaiHoatDong = true,
                        NgayTao = DateTime.Now
                    };

                    context.TaiKhoans.AddRange(tkAdmin, tkNhanVien, tkKhach1);
                    context.SaveChanges();
                }
                else
                {
                    tkKhach1 = context.TaiKhoans.FirstOrDefault(t => t.TenDangNhap == "khach1");
                }

                // 2. Seed 3 khách hàng mẫu (1 khách gắn tài khoản khach1, 2 khách tại quầy)
                if (!context.KhachHangs.Any())
                {
                    context.KhachHangs.AddRange(
                        new KhachHang
                        {
                            MaTK = tkKhach1?.MaTK,
                            HoTen = "Nguyễn Văn A",
                            CCCD = "079201001234",
                            SoDienThoai = "0901234567",
                            GPLX = "790123456789",
                            HanGPLX = DateTime.Today.AddYears(6),
                            DiaChi = "TP. Thủ Đức, TP. Hồ Chí Minh",
                            GhiChu = "Khách hàng thành viên (tài khoản khach1)"
                        },
                        new KhachHang
                        {
                            MaTK = null,
                            HoTen = "Trần Hoàng Nam",
                            CCCD = "079198005678",
                            SoDienThoai = "0912345678",
                            GPLX = "790987654321",
                            HanGPLX = DateTime.Today.AddYears(4),
                            DiaChi = "Quận 1, TP. Hồ Chí Minh",
                            GhiChu = "[CANH_BAO] Từng trả xe trễ 4 giờ ở lần thuê trước, cần nhắc kỹ lịch trả."
                        },
                        new KhachHang
                        {
                            MaTK = null,
                            HoTen = "Lê Thảo Vy",
                            CCCD = "048300009999",
                            SoDienThoai = "0987654321",
                            GPLX = "480112233445",
                            HanGPLX = DateTime.Today.AddYears(5),
                            DiaChi = "Quận Bình Thạnh, TP. Hồ Chí Minh",
                            GhiChu = "[BLACKLIST] Gây hư hỏng xe và chậm bồi thường ở hợp đồng trước."
                        }
                    );
                    context.SaveChanges();
                }
                else
                {
                    // Cập nhật tên khách hàng mặc định của tài khoản khach1 sang Nguyễn Văn A trên DB đã tạo sẵn
                    var khMacDinh = context.KhachHangs.FirstOrDefault(k => k.CCCD == "079201001234");
                    if (khMacDinh != null && (khMacDinh.HoTen == "Nguyễn Minh Anh" || khMacDinh.HoTen == "Võ Nguyễn Thế Phú"))
                    {
                        khMacDinh.HoTen = "Nguyễn Văn A";
                    }

                    // Đảm bảo trên DB đã tạo sẵn vẫn có đủ nhãn [CANH_BAO] và [BLACKLIST] để test màn hình Duyệt đơn
                    var khCanhBao = context.KhachHangs.FirstOrDefault(k => k.CCCD == "079198005678");
                    if (khCanhBao != null && !khCanhBao.GhiChu.Contains("[CANH_BAO]", StringComparison.OrdinalIgnoreCase))
                    {
                        khCanhBao.GhiChu = "[CANH_BAO] Từng trả xe trễ 4 giờ ở lần thuê trước, cần nhắc kỹ lịch trả.";
                    }

                    var khBlacklist = context.KhachHangs.FirstOrDefault(k => k.CCCD == "048300009999");
                    if (khBlacklist != null && !khBlacklist.GhiChu.Contains("[BLACKLIST]", StringComparison.OrdinalIgnoreCase))
                    {
                        khBlacklist.GhiChu = "[BLACKLIST] Gây hư hỏng xe và chậm bồi thường ở hợp đồng trước.";
                    }

                    context.SaveChanges();
                }

                // 3. Seed 5 mẫu xe đa dạng phân khúc, thông số kỹ thuật & mã lực (HP)
                if (!context.Xes.Any())
                {
                    context.Xes.AddRange(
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
                            DungTichDongCo = "2.0L SkyActiv-G",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 1200000m,
                            SoKmHienTai = 8500,
                            TrangThaiVatLy = "SanSang",
                            HinhAnh = "https://i.postimg.cc/QdT44Lxc/2022-mazda-cx-5-2p5-turbo-signature-123-1657559083.avif"
                        },
                        new Xe
                        {
                            BienSo = "51F-123.45",
                            TenXe = "Toyota Vios 1.5G",
                            HangXe = "Toyota",
                            PhanKhuc = "Sedan",
                            NamSanXuat = 2022,
                            SoChoNgoi = 5,
                            HopSo = "Tự động CVT",
                            LoaiNhienLieu = "Xăng",
                            MaLuc = 107,
                            DungTichDongCo = "1.5L Dual VVT-i",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 750000m,
                            SoKmHienTai = 15200,
                            TrangThaiVatLy = "SanSang",
                            HinhAnh = "https://i.postimg.cc/HW72tK0P/images.jpg"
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
                            DungTichDongCo = "Pin 59.6 kWh",
                            GioiHanKmNgay = 300,
                            GiaThueNgay = 950000m,
                            SoKmHienTai = 4100,
                            TrangThaiVatLy = "SanSang",
                            HinhAnh = "https://i.postimg.cc/ncms223T/image-2048x-6a14fef69c3e4.jpg"
                        },
                        new Xe
                        {
                            BienSo = "51K-456.78",
                            TenXe = "Mitsubishi Xpander Cross",
                            HangXe = "Mitsubishi",
                            PhanKhuc = "MPV",
                            NamSanXuat = 2023,
                            SoChoNgoi = 7,
                            HopSo = "Tự động 4 cấp",
                            LoaiNhienLieu = "Xăng",
                            MaLuc = 104,
                            DungTichDongCo = "1.5L MIVEC",
                            GioiHanKmNgay = 350,
                            GiaThueNgay = 1050000m,
                            SoKmHienTai = 11300,
                            TrangThaiVatLy = "SanSang",
                            HinhAnh = "https://i.postimg.cc/JhxHJhpG/images-(1).jpg"
                        },
                        new Xe
                        {
                            BienSo = "59A-678.90",
                            TenXe = "Ford Everest Titanium",
                            HangXe = "Ford",
                            PhanKhuc = "SUV",
                            NamSanXuat = 2023,
                            SoChoNgoi = 7,
                            HopSo = "Tự động 10 cấp",
                            LoaiNhienLieu = "Dầu",
                            MaLuc = 209,
                            DungTichDongCo = "2.0L Bi-Turbo",
                            GioiHanKmNgay = 350,
                            GiaThueNgay = 1600000m,
                            SoKmHienTai = 19800,
                            TrangThaiVatLy = "BaoTri",
                            HinhAnh = "https://i.postimg.cc/XNzFQp47/image-1200x-6221935e5b1da.jpg"
                        }
                    );
                    context.SaveChanges();
                }

                // 4. Seed 3 đơn mẫu ở trạng thái ChoDuyet (còn hạn giữ chỗ 30p) + đơn lịch sử cũ để test màn hình Duyệt đơn
                if (!context.DonThues.Any(d => d.TrangThai == "ChoDuyet"))
                {
                    var khBinhThuong = context.KhachHangs.FirstOrDefault(k => k.CCCD == "079201001234");
                    var khCanhBao = context.KhachHangs.FirstOrDefault(k => k.CCCD == "079198005678");
                    var khBlacklist = context.KhachHangs.FirstOrDefault(k => k.CCCD == "048300009999");

                    var xe1 = context.Xes.FirstOrDefault(x => x.BienSo == "51H-999.88");
                    var xe2 = context.Xes.FirstOrDefault(x => x.BienSo == "51F-123.45");
                    var xe3 = context.Xes.FirstOrDefault(x => x.BienSo == "30A-667.67");

                    if (khBinhThuong != null && khCanhBao != null && khBlacklist != null
                        && xe1 != null && xe2 != null && xe3 != null)
                    {
                        DateTime now = DateTime.Now;

                        // Đơn lịch sử cũ của 3 khách (chỉ thêm khi bảng DonThues đang trống) để test bảng Lịch sử bên phải
                        if (!context.DonThues.Any())
                        {
                            context.DonThues.AddRange(
                                new DonThue
                                {
                                    MaKH = khBinhThuong.MaKH,
                                    MaXe = xe1.MaXe,
                                    NgayBatDau = DateTime.Today.AddDays(-25).AddHours(8),
                                    NgayKetThuc = DateTime.Today.AddDays(-23).AddHours(8),
                                    TuyenDuongDuKien = "TP.HCM - Vũng Tàu",
                                    QuangDuongDuKienKm = 240,
                                    TienThueDuKien = 2640000m,
                                    TienVAT = 240000m,
                                    TienCocGiuCho = 792000m,
                                    TienCocNhanXe = 0m,
                                    TrangThai = "HoanThanh",
                                    NgayTao = now.AddDays(-26)
                                },
                                new DonThue
                                {
                                    MaKH = khCanhBao.MaKH,
                                    MaXe = xe2.MaXe,
                                    NgayBatDau = DateTime.Today.AddDays(-18).AddHours(9),
                                    NgayKetThuc = DateTime.Today.AddDays(-16).AddHours(9),
                                    TuyenDuongDuKien = "TP.HCM - Phan Thiết",
                                    QuangDuongDuKienKm = 420,
                                    TienThueDuKien = 1650000m,
                                    TienVAT = 150000m,
                                    TienCocGiuCho = 495000m,
                                    TienCocNhanXe = 0m,
                                    TrangThai = "HoanThanh",
                                    NgayTao = now.AddDays(-19)
                                },
                                new DonThue
                                {
                                    MaKH = khBlacklist.MaKH,
                                    MaXe = xe3.MaXe,
                                    NgayBatDau = DateTime.Today.AddDays(-14).AddHours(8),
                                    NgayKetThuc = DateTime.Today.AddDays(-12).AddHours(8),
                                    TuyenDuongDuKien = "TP.HCM - Đà Lạt",
                                    QuangDuongDuKienKm = 650,
                                    TienThueDuKien = 2090000m,
                                    TienVAT = 190000m,
                                    TienCocGiuCho = 627000m,
                                    TienCocNhanXe = 0m,
                                    TrangThai = "DaHuy",
                                    LyDoHuyHoacTuChoi = "Vi phạm quy định bàn giao và gây trầy xước xe.",
                                    NgayTao = now.AddDays(-15)
                                }
                            );
                        }

                        // 3 đơn ChoDuyet còn hạn giữ chỗ (HanGiuCho = +30 phút) cho 3 nhóm khách
                        context.DonThues.AddRange(
                            new DonThue
                            {
                                MaKH = khBinhThuong.MaKH,
                                MaXe = xe1.MaXe,
                                NgayBatDau = DateTime.Today.AddDays(1).AddHours(8),
                                NgayKetThuc = DateTime.Today.AddDays(3).AddHours(8),
                                TuyenDuongDuKien = "TP.HCM - Hồ Tràm",
                                QuangDuongDuKienKm = 260,
                                TienThueDuKien = 2640000m,
                                TienVAT = 240000m,
                                TienCocGiuCho = 792000m,
                                TienCocNhanXe = 0m,
                                HanGiuCho = now.AddMinutes(30),
                                TrangThai = "ChoDuyet",
                                NgayTao = now.AddMinutes(-5)
                            },
                            new DonThue
                            {
                                MaKH = khCanhBao.MaKH,
                                MaXe = xe2.MaXe,
                                NgayBatDau = DateTime.Today.AddDays(2).AddHours(9),
                                NgayKetThuc = DateTime.Today.AddDays(4).AddHours(9),
                                TuyenDuongDuKien = "TP.HCM - Cần Thơ",
                                QuangDuongDuKienKm = 360,
                                TienThueDuKien = 1650000m,
                                TienVAT = 150000m,
                                TienCocGiuCho = 495000m,
                                TienCocNhanXe = 0m,
                                HanGiuCho = now.AddMinutes(30),
                                TrangThai = "ChoDuyet",
                                NgayTao = now.AddMinutes(-3)
                            },
                            new DonThue
                            {
                                MaKH = khBlacklist.MaKH,
                                MaXe = xe3.MaXe,
                                NgayBatDau = DateTime.Today.AddDays(3).AddHours(8),
                                NgayKetThuc = DateTime.Today.AddDays(6).AddHours(8),
                                TuyenDuongDuKien = "TP.HCM - Nha Trang",
                                QuangDuongDuKienKm = 880,
                                TienThueDuKien = 3135000m,
                                TienVAT = 285000m,
                                TienCocGiuCho = 940500m,
                                TienCocNhanXe = 0m,
                                HanGiuCho = now.AddMinutes(30),
                                TrangThai = "ChoDuyet",
                                NgayTao = now.AddMinutes(-1)
                            }
                        );

                        context.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "DbInitializer.SeedData");
                throw;
            }
        }
    }
}
