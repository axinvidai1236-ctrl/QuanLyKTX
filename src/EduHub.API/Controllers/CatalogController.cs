using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CatalogController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public CatalogController(EduHubDbContext db)
    {
        _db = db;
    }

    [HttpGet("cau-hinh-he-thong")]
    public async Task<IActionResult> GetSystemSettings()
    {
        var items = await _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.DonGiaDien,
                x.DonGiaNuoc,
                x.PhiDichVuMoiSv,
                x.SoThangDatCoc,
                x.SoThangHopDong,
                x.SoNgayHanHoaDon,
                x.TenNganHang,
                x.SoTaiKhoan,
                x.TenChuTaiKhoan,
                x.SoDienThoaiHoTro,
                x.NgayTao,
                x.NgayCapNhat
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("nguoi-dung")]
    public async Task<IActionResult> GetUsers()
    {
        var items = await _db.NguoiDungs
            .AsNoTracking()
            .OrderBy(x => x.HoTen)
            .Select(x => new
            {
                x.Id,
                x.Email,
                x.HoTen,
                x.VaiTro,
                x.DangHoatDong,
                x.NgayTao,
                x.NgayCapNhat
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("ho-so-sinh-vien")]
    public async Task<IActionResult> GetStudentProfiles()
    {
        var items = await _db.HoSoSinhViens
            .AsNoTracking()
            .OrderBy(x => x.MaSinhVien)
            .Select(x => new
            {
                x.Id,
                x.NguoiDungId,
                HoTen = x.NguoiDung != null ? x.NguoiDung.HoTen : null,
                Email = x.NguoiDung != null ? x.NguoiDung.Email : null,
                x.MaSinhVien,
                x.NgaySinh,
                x.GioiTinh,
                x.SoDienThoai,
                x.Khoa,
                x.Lop,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("toa-nha")]
    public async Task<IActionResult> GetBuildings()
    {
        var items = await _db.ToaNhas
            .AsNoTracking()
            .OrderBy(x => x.MaToaNha)
            .Select(x => new
            {
                x.Id,
                x.MaToaNha,
                x.TenToaNha,
                x.DiaChi,
                x.DangHoatDong
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("tang")]
    public async Task<IActionResult> GetFloors()
    {
        var items = await _db.Tangs
            .AsNoTracking()
            .OrderBy(x => x.ToaNha != null ? x.ToaNha.MaToaNha : "")
            .ThenBy(x => x.SoTang)
            .Select(x => new
            {
                x.Id,
                x.ToaNhaId,
                MaToaNha = x.ToaNha != null ? x.ToaNha.MaToaNha : null,
                TenToaNha = x.ToaNha != null ? x.ToaNha.TenToaNha : null,
                x.SoTang,
                x.TenTang
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("phong")]
    public async Task<IActionResult> GetRooms()
    {
        var items = await _db.Phongs
            .AsNoTracking()
            .OrderBy(x => x.MaPhong)
            .Select(x => new
            {
                x.Id,
                x.MaPhong,
                x.LoaiPhong,
                x.SucChua,
                x.GiaThueThang,
                x.TrangThai,
                ToaNha = x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.TenToaNha : null,
                SoTang = x.Tang != null ? x.Tang.SoTang : (int?)null
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("phong-trong")]
    public async Task<IActionResult> GetAvailableRooms()
    {
        var items = await _db.Phongs
            .AsNoTracking()
            .Where(x => x.TrangThai == "Còn trống")
            .OrderBy(x => x.MaPhong)
            .Select(x => new
            {
                x.Id,
                x.MaPhong,
                x.LoaiPhong,
                x.SucChua,
                x.GiaThueThang,
                x.TrangThai,
                ToaNha = x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.TenToaNha : null,
                SoTang = x.Tang != null ? x.Tang.SoTang : (int?)null
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("giuong")]
    public async Task<IActionResult> GetBeds()
    {
        var items = await _db.Giuongs
            .AsNoTracking()
            .OrderBy(x => x.Phong != null ? x.Phong.MaPhong : "")
            .ThenBy(x => x.MaGiuong)
            .Select(x => new
            {
                x.Id,
                x.PhongId,
                MaPhong = x.Phong != null ? x.Phong.MaPhong : null,
                x.MaGiuong,
                x.TrangThai
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("don-dang-ky")]
    public async Task<IActionResult> GetApplications()
    {
        var items = await _db.DonDangKys
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.PhongMongMuonId,
                PhongMongMuon = x.PhongMongMuon != null ? x.PhongMongMuon.MaPhong : null,
                x.GiuongMongMuonId,
                GiuongMongMuon = x.GiuongMongMuon != null ? x.GiuongMongMuon.MaGiuong : null,
                x.TrangThai,
                x.GhiChu,
                x.LyDoTuChoi,
                x.NguoiDuyetId,
                x.ThoiGianDuyet,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("phan-bo-o")]
    public async Task<IActionResult> GetOccupancies()
    {
        var items = await _db.PhanBoOs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayBatDau)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.GiuongId,
                MaGiuong = x.Giuong != null ? x.Giuong.MaGiuong : null,
                MaPhong = x.Giuong != null && x.Giuong.Phong != null ? x.Giuong.Phong.MaPhong : null,
                x.NgayBatDau,
                x.NgayKetThuc,
                x.TrangThai
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("hop-dong")]
    public async Task<IActionResult> GetContracts()
    {
        var items = await _db.HopDongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.PhanBoOId,
                x.SoHopDong,
                x.NgayBatDau,
                x.NgayKetThuc,
                x.TienPhongThang,
                x.TienCoc,
                x.TrangThai
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("chi-so-dien-nuoc")]
    public async Task<IActionResult> GetUtilityReadings()
    {
        var items = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .OrderByDescending(x => x.KyTinhTien)
            .ThenBy(x => x.Phong != null ? x.Phong.MaPhong : "")
            .Select(x => new
            {
                x.Id,
                x.PhongId,
                MaPhong = x.Phong != null ? x.Phong.MaPhong : null,
                x.KyTinhTien,
                x.ChiSoDienCu,
                x.ChiSoDienMoi,
                x.SoDienTieuThu,
                x.DonGiaDien,
                x.ChiSoNuocCu,
                x.ChiSoNuocMoi,
                x.SoNuocTieuThu,
                x.DonGiaNuoc,
                x.NguoiGhiId,
                NguoiGhi = x.NguoiGhi != null ? x.NguoiGhi.HoTen : null,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("hoa-don")]
    public async Task<IActionResult> GetInvoices()
    {
        var items = await _db.HoaDons
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.HopDongId,
                x.ChiSoDienNuocId,
                x.KyHoaDon,
                x.TienPhong,
                x.TienDien,
                x.TienNuoc,
                x.PhiDichVu,
                x.TongTien,
                x.HanThanhToan,
                x.TrangThai
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("thanh-toan")]
    public async Task<IActionResult> GetPayments()
    {
        var items = await _db.ThanhToans
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.HoaDonId,
                x.SoTien,
                x.PhuongThuc,
                x.TrangThai,
                x.MaGiaoDich,
                x.GhiChu,
                x.ThoiGianThanhToan,
                x.NguoiXacNhanId,
                NguoiXacNhan = x.NguoiXacNhan != null ? x.NguoiXacNhan.HoTen : null
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("yeu-cau-sua-chua")]
    public async Task<IActionResult> GetMaintenanceRequests()
    {
        var items = await _db.YeuCauSuaChuas
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.PhongId,
                MaPhong = x.Phong != null ? x.Phong.MaPhong : null,
                x.TieuDe,
                x.MoTa,
                x.MucDoUuTien,
                x.TrangThai,
                NguoiPhuTrach = x.NguoiPhuTrach != null ? x.NguoiPhuTrach.HoTen : null,
                x.GhiChuXuLy,
                x.ChiPhi,
                x.ThoiGianHoanThanh,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("yeu-cau-chuyen-phong")]
    public async Task<IActionResult> GetRoomChangeRequests()
    {
        var items = await _db.YeuCauChuyenPhongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.PhanBoHienTaiId,
                x.LoaiYeuCau,
                PhongMongMuon = x.PhongMongMuon != null ? x.PhongMongMuon.MaPhong : null,
                GiuongMongMuon = x.GiuongMongMuon != null ? x.GiuongMongMuon.MaGiuong : null,
                x.NgayMongMuon,
                x.LyDo,
                x.TrangThai,
                x.GhiChuDuyet,
                NguoiDuyet = x.NguoiDuyet != null ? x.NguoiDuyet.HoTen : null,
                x.ThoiGianDuyet,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("thong-bao")]
    public async Task<IActionResult> GetNotifications()
    {
        var items = await _db.ThongBaos
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.NguoiDungId,
                NguoiNhan = x.NguoiDung != null ? x.NguoiDung.HoTen : null,
                x.TieuDe,
                x.NoiDung,
                x.Loai,
                x.DaDoc,
                x.DuongDan,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("khach-tham")]
    public async Task<IActionResult> GetVisitorLogs()
    {
        var items = await _db.KhachThams
            .AsNoTracking()
            .OrderByDescending(x => x.ThoiGianVao)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.HoTenKhach,
                x.SoDienThoaiKhach,
                x.SoCccd,
                x.MucDich,
                x.ThoiGianVao,
                x.ThoiGianRa,
                NguoiGhiNhan = x.NguoiGhiNhan != null ? x.NguoiGhiNhan.HoTen : null
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("nhat-ky-ra-vao")]
    public async Task<IActionResult> GetAccessLogs()
    {
        var items = await _db.NhatKyRaVaos
            .AsNoTracking()
            .OrderByDescending(x => x.ThoiGian)
            .Select(x => new
            {
                x.Id,
                x.SinhVienId,
                MaSinhVien = x.SinhVien != null ? x.SinhVien.MaSinhVien : null,
                x.ThoiGian,
                x.Loai,
                x.Cong,
                x.KetQua
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("nhat-ky-he-thong")]
    public async Task<IActionResult> GetSystemLogs()
    {
        var items = await _db.NhatKyHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new
            {
                x.Id,
                x.NguoiThucHienId,
                x.HanhDong,
                x.TenBang,
                x.MaBanGhi,
                x.ChiTiet,
                x.NgayTao
            })
            .ToListAsync();

        return Ok(items);
    }
}
