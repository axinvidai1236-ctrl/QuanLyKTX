using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduHub.Infrastructure.Persistence;

/// <summary>
/// Khởi tạo dữ liệu mẫu idempotent cho môi trường phát triển/demo.
/// Mật khẩu mặc định của các tài khoản mẫu là: 123
/// Chuẩn hash: BCrypt (khớp với ktx.sql) — B dùng BCrypt.Net.BCrypt.Verify khi làm B1 đăng nhập.
/// </summary>
public static class DbInitializer
{
    public const string DefaultPasswordPlain = "123";
    public const string DefaultPasswordBcryptHash = "$2a$11$ZWVbuWdhrvDX1CLRCck.Xed5IKtP7wIU35yQA3.zXCEGwTVDeaIC6";

    public static async Task SeedAsync(
        EduHubDbContext db,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        var changed = false;

        // 1. Cấu hình hệ thống mặc định
        if (!await db.CauHinhHeThongs.AnyAsync(cancellationToken))
        {
            db.CauHinhHeThongs.Add(new CauHinhHeThong
            {
                Id = Guid.Parse("e96f2f67-c46f-52b6-5bf5-714176634fab"),
                DonGiaDien = 3500.00m,
                DonGiaNuoc = 15000.00m,
                PhiDichVuMoiSv = 50000.00m,
                SoThangDatCoc = 1.00m,
                SoThangHopDong = 6,
                SoNgayHanHoaDon = 7,
                TenNganHang = "Vietcombank",
                SoTaiKhoan = "0123456789",
                TenChuTaiKhoan = "TRUNG TAM QUAN LY KY TUC XA",
                SoDienThoaiHoTro = "1900 1234"
            });
            changed = true;
            logger?.LogInformation("Seeded default CauHinhHeThong.");
        }

        // 2. Tài khoản mẫu: Quản trị viên / Nhân viên / Sinh viên (mật khẩu: 123)
        var seedUsers = new (Guid Id, string Email, string HoTen, string VaiTro)[]
        {
            (Guid.Parse("628a7a6f-fcb2-6869-109a-e97d6cda8795"), "admin@a.com", "Quản trị viên", "Quản trị viên"),
            (Guid.Parse("289edc14-64ae-ff2a-78a7-a0451a99edaf"), "nv@a.com", "Nhân viên KTX", "Nhân viên"),
            (Guid.Parse("e97494c9-59a6-4489-d9a5-84505a513633"), "sv@a.com", "Nguyễn Văn A", "Sinh viên")
        };

        var existingEmails = await db.NguoiDungs
            .AsNoTracking()
            .Select(x => x.Email)
            .ToHashSetAsync(StringComparer.OrdinalIgnoreCase, cancellationToken);

        foreach (var u in seedUsers)
        {
            if (existingEmails.Contains(u.Email))
            {
                continue;
            }

            db.NguoiDungs.Add(new NguoiDung
            {
                Id = u.Id,
                Email = u.Email,
                MatKhauHash = DefaultPasswordBcryptHash,
                HoTen = u.HoTen,
                VaiTro = u.VaiTro,
                DangHoatDong = true
            });
            changed = true;
            logger?.LogInformation("Seeded user {Email} ({VaiTro}).", u.Email, u.VaiTro);
        }

        // 3. Hồ sơ sinh viên mẫu cho sv@a.com
        var studentUserId = Guid.Parse("e97494c9-59a6-4489-d9a5-84505a513633");
        if (!await db.HoSoSinhViens.AnyAsync(x => x.MaSinhVien == "SV001" || x.NguoiDungId == studentUserId, cancellationToken))
        {
            var studentUserExists = await db.NguoiDungs.AnyAsync(x => x.Id == studentUserId, cancellationToken)
                || db.NguoiDungs.Local.Any(x => x.Id == studentUserId);

            if (studentUserExists)
            {
                db.HoSoSinhViens.Add(new HoSoSinhVien
                {
                    Id = Guid.Parse("f5143236-1a97-5e3b-61dd-6eda78dab49b"),
                    NguoiDungId = studentUserId,
                    MaSinhVien = "SV001",
                    NgaySinh = new DateOnly(2003, 5, 12),
                    GioiTinh = "Nam",
                    SoDienThoai = "0900000001",
                    Khoa = "Công nghệ thông tin",
                    Lop = "DH21IT"
                });
                changed = true;
                logger?.LogInformation("Seeded sample HoSoSinhVien SV001.");
            }
        }

        // 4. Tòa nhà / Tầng / Phòng / Giường mẫu (chỉ seed khi chưa có dữ liệu tòa nhà)
        if (!await db.ToaNhas.AnyAsync(cancellationToken))
        {
            var toaA = new ToaNha
            {
                Id = Guid.Parse("673adb8a-8b62-2682-acd6-b6214b2dba3f"),
                MaToaNha = "A",
                TenToaNha = "Khu A - Nam",
                DiaChi = "Số 1, Khu đô thị Đại học",
                DangHoatDong = true
            };
            var tang1 = new Tang
            {
                Id = Guid.Parse("fec3eb5d-90ff-abaa-4ef0-aacb440d6153"),
                ToaNhaId = toaA.Id,
                SoTang = 1,
                TenTang = "Tầng 1"
            };
            var phong101 = new Phong
            {
                Id = Guid.Parse("e5becd24-8eb8-5215-cb57-6ecb3b128641"),
                TangId = tang1.Id,
                MaPhong = "A-101",
                LoaiPhong = "4 giường",
                SucChua = 4,
                GiaThueThang = 700000.00m,
                TrangThai = "Còn trống"
            };

            db.ToaNhas.Add(toaA);
            db.Tangs.Add(tang1);
            db.Phongs.Add(phong101);
            db.Giuongs.AddRange(
                new Giuong { PhongId = phong101.Id, MaGiuong = "G01", TrangThai = "Trống" },
                new Giuong { PhongId = phong101.Id, MaGiuong = "G02", TrangThai = "Trống" },
                new Giuong { PhongId = phong101.Id, MaGiuong = "G03", TrangThai = "Trống" },
                new Giuong { PhongId = phong101.Id, MaGiuong = "G04", TrangThai = "Trống" });

            changed = true;
            logger?.LogInformation("Seeded sample building A, floor 1, room A-101, and 4 beds.");
        }

        if (changed)
        {
            await db.SaveChangesAsync(cancellationToken);
            logger?.LogInformation("Seed data saved successfully.");
        }
        else
        {
            logger?.LogInformation("Database already contains required seed data. Skipping seed.");
        }
    }
}
