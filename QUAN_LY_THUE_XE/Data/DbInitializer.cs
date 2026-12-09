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
                            HoTen = "Võ Nguyễn Thế Phú",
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
                            GhiChu = "Khách hàng thân thiết tại quầy"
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
                            GhiChu = "Khách thuê dài hạn cuối tuần"
                        }
                    );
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
            }
            catch (Exception ex)
            {
                LogService.GhiLoi(ex, "DbInitializer.SeedData");
                throw;
            }
        }
    }
}
