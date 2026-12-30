using EduHub.Application.DTOs.Catalog;
using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CatalogController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public CatalogController(EduHubDbContext db)
    {
        _db = db;
    }

    [HttpGet("cau-hinh-he-thong")]
    [ProducesResponseType<List<CauHinhHeThongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CauHinhHeThongDto>>> GetSystemSettings(CancellationToken ct)
    {
        var items = await _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new CauHinhHeThongDto(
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
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("nguoi-dung")]
    [ProducesResponseType<List<NguoiDungDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<NguoiDungDto>>> GetUsers(CancellationToken ct)
    {
        var items = await _db.NguoiDungs
            .AsNoTracking()
            .OrderBy(x => x.HoTen)
            .Select(x => new NguoiDungDto(
                x.Id,
                x.Email,
                x.HoTen,
                x.VaiTro,
                x.DangHoatDong,
                x.NgayTao,
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("ho-so-sinh-vien")]
    [ProducesResponseType<List<HoSoSinhVienDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HoSoSinhVienDto>>> GetStudentProfiles(CancellationToken ct)
    {
        var items = await _db.HoSoSinhViens
            .AsNoTracking()
            .OrderBy(x => x.MaSinhVien)
            .Select(x => new HoSoSinhVienDto(
                x.Id,
                x.NguoiDungId,
                x.NguoiDung != null ? x.NguoiDung.HoTen : null,
                x.NguoiDung != null ? x.NguoiDung.Email : null,
                x.MaSinhVien,
                x.NgaySinh,
                x.GioiTinh,
                x.SoDienThoai,
                x.Khoa,
                x.Lop,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("toa-nha")]
    [ProducesResponseType<List<ToaNhaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ToaNhaDto>>> GetBuildings(CancellationToken ct)
    {
        var items = await _db.ToaNhas
            .AsNoTracking()
            .OrderBy(x => x.MaToaNha)
            .Select(x => new ToaNhaDto(
                x.Id,
                x.MaToaNha,
                x.TenToaNha,
                x.DiaChi,
                x.DangHoatDong))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("tang")]
    [ProducesResponseType<List<TangDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TangDto>>> GetFloors(CancellationToken ct)
    {
        var items = await _db.Tangs
            .AsNoTracking()
            .OrderBy(x => x.ToaNha != null ? x.ToaNha.MaToaNha : "")
            .ThenBy(x => x.SoTang)
            .Select(x => new TangDto(
                x.Id,
                x.ToaNhaId,
                x.ToaNha != null ? x.ToaNha.MaToaNha : null,
                x.ToaNha != null ? x.ToaNha.TenToaNha : null,
                x.SoTang,
                x.TenTang))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("phong")]
    [ProducesResponseType<List<PhongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PhongDto>>> GetRooms(CancellationToken ct)
    {
        var items = await _db.Phongs
            .AsNoTracking()
            .OrderBy(x => x.MaPhong)
            .Select(x => new PhongDto(
                x.Id,
                x.MaPhong,
                x.LoaiPhong,
                x.SucChua,
                x.GiaThueThang,
                x.TrangThai,
                x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.TenToaNha : null,
                x.Tang != null ? x.Tang.SoTang : null))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("phong-trong")]
    [ProducesResponseType<List<PhongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PhongDto>>> GetAvailableRooms(CancellationToken ct)
    {
        var items = await _db.Phongs
            .AsNoTracking()
            .Where(x => x.TrangThai == "Còn trống")
            .OrderBy(x => x.MaPhong)
            .Select(x => new PhongDto(
                x.Id,
                x.MaPhong,
                x.LoaiPhong,
                x.SucChua,
                x.GiaThueThang,
                x.TrangThai,
                x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.TenToaNha : null,
                x.Tang != null ? x.Tang.SoTang : null))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("giuong")]
    [ProducesResponseType<List<GiuongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GiuongDto>>> GetBeds(CancellationToken ct)
    {
        var items = await _db.Giuongs
            .AsNoTracking()
            .OrderBy(x => x.Phong != null ? x.Phong.MaPhong : "")
            .ThenBy(x => x.MaGiuong)
            .Select(x => new GiuongDto(
                x.Id,
                x.PhongId,
                x.Phong != null ? x.Phong.MaPhong : null,
                x.MaGiuong,
                x.TrangThai))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("don-dang-ky")]
    [ProducesResponseType<List<DonDangKyDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DonDangKyDto>>> GetApplications(CancellationToken ct)
    {
        var items = await _db.DonDangKys
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new DonDangKyDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.PhongMongMuonId,
                x.PhongMongMuon != null ? x.PhongMongMuon.MaPhong : null,
                x.GiuongMongMuonId,
                x.GiuongMongMuon != null ? x.GiuongMongMuon.MaGiuong : null,
                x.TrangThai,
                x.GhiChu,
                x.LyDoTuChoi,
                x.NguoiDuyetId,
                x.ThoiGianDuyet,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("phan-bo-o")]
    [ProducesResponseType<List<PhanBoODto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PhanBoODto>>> GetOccupancies(CancellationToken ct)
    {
        var items = await _db.PhanBoOs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayBatDau)
            .Select(x => new PhanBoODto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.GiuongId,
                x.Giuong != null ? x.Giuong.MaGiuong : null,
                x.Giuong != null && x.Giuong.Phong != null ? x.Giuong.Phong.MaPhong : null,
                x.NgayBatDau,
                x.NgayKetThuc,
                x.TrangThai))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("hop-dong")]
    [ProducesResponseType<List<HopDongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HopDongDto>>> GetContracts(CancellationToken ct)
    {
        var items = await _db.HopDongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new HopDongDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.PhanBoOId,
                x.SoHopDong,
                x.NgayBatDau,
                x.NgayKetThuc,
                x.TienPhongThang,
                x.TienCoc,
                x.TrangThai))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("chi-so-dien-nuoc")]
    [ProducesResponseType<List<ChiSoDienNuocDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ChiSoDienNuocDto>>> GetUtilityReadings(CancellationToken ct)
    {
        var items = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .OrderByDescending(x => x.KyTinhTien)
            .ThenBy(x => x.Phong != null ? x.Phong.MaPhong : "")
            .Select(x => new ChiSoDienNuocDto(
                x.Id,
                x.PhongId,
                x.Phong != null ? x.Phong.MaPhong : null,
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
                x.NguoiGhi != null ? x.NguoiGhi.HoTen : null,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("hoa-don")]
    [ProducesResponseType<List<HoaDonDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HoaDonDto>>> GetInvoices(CancellationToken ct)
    {
        var items = await _db.HoaDons
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new HoaDonDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.HopDongId,
                x.ChiSoDienNuocId,
                x.KyHoaDon,
                x.TienPhong,
                x.TienDien,
                x.TienNuoc,
                x.PhiDichVu,
                x.TongTien,
                x.HanThanhToan,
                x.TrangThai))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("thanh-toan")]
    [ProducesResponseType<List<ThanhToanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ThanhToanDto>>> GetPayments(CancellationToken ct)
    {
        var items = await _db.ThanhToans
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new ThanhToanDto(
                x.Id,
                x.HoaDonId,
                x.SoTien,
                x.PhuongThuc,
                x.TrangThai,
                x.MaGiaoDich,
                x.GhiChu,
                x.ThoiGianThanhToan,
                x.NguoiXacNhanId,
                x.NguoiXacNhan != null ? x.NguoiXacNhan.HoTen : null))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("yeu-cau-sua-chua")]
    [ProducesResponseType<List<YeuCauSuaChuaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<YeuCauSuaChuaDto>>> GetMaintenanceRequests(CancellationToken ct)
    {
        var items = await _db.YeuCauSuaChuas
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new YeuCauSuaChuaDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.PhongId,
                x.Phong != null ? x.Phong.MaPhong : null,
                x.TieuDe,
                x.MoTa,
                x.MucDoUuTien,
                x.TrangThai,
                x.NguoiPhuTrach != null ? x.NguoiPhuTrach.HoTen : null,
                x.GhiChuXuLy,
                x.ChiPhi,
                x.ThoiGianHoanThanh,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("yeu-cau-chuyen-phong")]
    [ProducesResponseType<List<YeuCauChuyenPhongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<YeuCauChuyenPhongDto>>> GetRoomChangeRequests(CancellationToken ct)
    {
        var items = await _db.YeuCauChuyenPhongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new YeuCauChuyenPhongDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.PhanBoHienTaiId,
                x.LoaiYeuCau,
                x.PhongMongMuon != null ? x.PhongMongMuon.MaPhong : null,
                x.GiuongMongMuon != null ? x.GiuongMongMuon.MaGiuong : null,
                x.NgayMongMuon,
                x.LyDo,
                x.TrangThai,
                x.GhiChuDuyet,
                x.NguoiDuyet != null ? x.NguoiDuyet.HoTen : null,
                x.ThoiGianDuyet,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("thong-bao")]
    [ProducesResponseType<List<ThongBaoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ThongBaoDto>>> GetNotifications(CancellationToken ct)
    {
        var items = await _db.ThongBaos
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new ThongBaoDto(
                x.Id,
                x.NguoiDungId,
                x.NguoiDung != null ? x.NguoiDung.HoTen : null,
                x.TieuDe,
                x.NoiDung,
                x.Loai,
                x.DaDoc,
                x.DuongDan,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("khach-tham")]
    [ProducesResponseType<List<KhachThamDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<KhachThamDto>>> GetVisitorLogs(CancellationToken ct)
    {
        var items = await _db.KhachThams
            .AsNoTracking()
            .OrderByDescending(x => x.ThoiGianVao)
            .Select(x => new KhachThamDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.HoTenKhach,
                x.SoDienThoaiKhach,
                x.SoCccd,
                x.MucDich,
                x.ThoiGianVao,
                x.ThoiGianRa,
                x.NguoiGhiNhan != null ? x.NguoiGhiNhan.HoTen : null))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("nhat-ky-ra-vao")]
    [ProducesResponseType<List<NhatKyRaVaoDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<NhatKyRaVaoDto>>> GetAccessLogs(CancellationToken ct)
    {
        var items = await _db.NhatKyRaVaos
            .AsNoTracking()
            .OrderByDescending(x => x.ThoiGian)
            .Select(x => new NhatKyRaVaoDto(
                x.Id,
                x.SinhVienId,
                x.SinhVien != null && x.SinhVien.HoSoSinhVien != null ? x.SinhVien.HoSoSinhVien.MaSinhVien : null,
                x.ThoiGian,
                x.Loai,
                x.Cong,
                x.KetQua))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("nhat-ky-he-thong")]
    [ProducesResponseType<List<NhatKyHeThongDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<NhatKyHeThongDto>>> GetSystemLogs(CancellationToken ct)
    {
        var items = await _db.NhatKyHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new NhatKyHeThongDto(
                x.Id,
                x.NguoiThucHienId,
                x.HanhDong,
                x.TenBang,
                x.MaBanGhi,
                x.ChiTiet ?? string.Empty,
                x.NgayTao))
            .ToListAsync(ct);

        return Ok(items);
    }
}
