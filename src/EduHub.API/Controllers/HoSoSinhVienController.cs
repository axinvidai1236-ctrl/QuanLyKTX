using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.HoSoSinhVien;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/ho-so-sinh-vien")]
[Authorize]
[Produces("application/json")]
public sealed class HoSoSinhVienController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public HoSoSinhVienController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên xem hồ sơ cá nhân của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<HoSoSinhVienDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HoSoSinhVienDetailDto>> GetMyProfile(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(CreateError(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                "Token không chứa định danh người dùng hợp lệ."));
        }

        var profile = await _db.HoSoSinhViens
            .AsNoTracking()
            .Include(x => x.NguoiDung)
            .FirstOrDefaultAsync(x => x.NguoiDungId == userId.Value, ct);

        if (profile is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Chưa có hồ sơ sinh viên",
                "Tài khoản của bạn chưa được gắn hồ sơ sinh viên."));
        }

        return Ok(MapToDto(profile, profile.NguoiDung!));
    }

    /// <summary>Danh sách hồ sơ sinh viên (hỗ trợ lọc theo từ khóa, khoa, lớp, giới tính).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<HoSoSinhVienDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HoSoSinhVienDetailDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? khoa,
        [FromQuery] string? lop,
        [FromQuery] string? gioiTinh,
        CancellationToken ct)
    {
        var query = _db.HoSoSinhViens
            .AsNoTracking()
            .Include(x => x.NguoiDung)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.MaSinhVien.ToLower().Contains(term) ||
                x.SoDienThoai.ToLower().Contains(term) ||
                (x.NguoiDung != null && (
                    x.NguoiDung.HoTen.ToLower().Contains(term) ||
                    x.NguoiDung.Email.ToLower().Contains(term))));
        }

        if (!string.IsNullOrWhiteSpace(khoa))
        {
            var term = khoa.Trim().ToLowerInvariant();
            query = query.Where(x => x.Khoa.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(lop))
        {
            var term = lop.Trim().ToLowerInvariant();
            query = query.Where(x => x.Lop.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(gioiTinh))
        {
            var term = gioiTinh.Trim().ToLowerInvariant();
            query = query.Where(x => x.GioiTinh.ToLower() == term);
        }

        var items = await query
            .OrderBy(x => x.MaSinhVien)
            .Select(x => new HoSoSinhVienDetailDto(
                x.Id,
                x.NguoiDungId,
                x.NguoiDung != null ? x.NguoiDung.Email : string.Empty,
                x.NguoiDung != null ? x.NguoiDung.HoTen : string.Empty,
                x.NguoiDung != null ? x.NguoiDung.VaiTro : string.Empty,
                x.NguoiDung != null && x.NguoiDung.DangHoatDong,
                x.MaSinhVien,
                x.NgaySinh,
                x.GioiTinh,
                x.SoDienThoai,
                x.Khoa,
                x.Lop,
                x.NgayTao,
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    /// <summary>Xem chi tiết hồ sơ sinh viên (Sinh viên chỉ xem được hồ sơ của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<HoSoSinhVienDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HoSoSinhVienDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var profile = await _db.HoSoSinhViens
            .AsNoTracking()
            .Include(x => x.NguoiDung)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (profile is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hồ sơ sinh viên",
                $"Không tìm thấy hồ sơ sinh viên với Id '{id}'."));
        }

        if (!User.IsManager() && profile.NguoiDungId != User.GetUserId())
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem hồ sơ sinh viên của chính mình."));
        }

        return Ok(MapToDto(profile, profile.NguoiDung!));
    }

    /// <summary>Tạo mới hồ sơ sinh viên cho một tài khoản có vai trò 'Sinh viên'.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<HoSoSinhVienDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HoSoSinhVienDetailDto>> Create(
        [FromBody] CreateHoSoSinhVienRequest request,
        CancellationToken ct)
    {
        var user = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.NguoiDungId, ct);

        if (user is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy tài khoản",
                $"Không tìm thấy tài khoản người dùng với Id '{request.NguoiDungId}'."));
        }

        if (user.VaiTro != AppRoles.SinhVien)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Vai trò không hợp lệ",
                "Chỉ có thể tạo hồ sơ sinh viên cho tài khoản có vai trò 'Sinh viên'."));
        }

        var userHasProfile = await _db.HoSoSinhViens
            .AsNoTracking()
            .AnyAsync(x => x.NguoiDungId == request.NguoiDungId, ct);

        if (userHasProfile)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Hồ sơ đã tồn tại",
                "Tài khoản người dùng này đã có hồ sơ sinh viên."));
        }

        var normalizedCode = request.MaSinhVien.Trim();
        var codeExists = await _db.HoSoSinhViens
            .AsNoTracking()
            .AnyAsync(x => x.MaSinhVien.ToLower() == normalizedCode.ToLower(), ct);

        if (codeExists)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Mã sinh viên bị trùng",
                $"Mã sinh viên '{normalizedCode}' đã tồn tại."));
        }

        var profile = new HoSoSinhVien
        {
            NguoiDungId = user.Id,
            MaSinhVien = normalizedCode,
            NgaySinh = request.NgaySinh,
            GioiTinh = request.GioiTinh.Trim(),
            SoDienThoai = request.SoDienThoai.Trim(),
            Khoa = request.Khoa.Trim(),
            Lop = request.Lop.Trim(),
            NgayTao = DateTimeOffset.UtcNow
        };

        _db.HoSoSinhViens.Add(profile);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(
            nameof(GetById),
            new { id = profile.Id },
            MapToDto(profile, user));
    }

    /// <summary>Cập nhật thông tin hồ sơ sinh viên.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<HoSoSinhVienDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HoSoSinhVienDetailDto>> Update(
        Guid id,
        [FromBody] UpdateHoSoSinhVienRequest request,
        CancellationToken ct)
    {
        var profile = await _db.HoSoSinhViens
            .Include(x => x.NguoiDung)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (profile is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hồ sơ sinh viên",
                $"Không tìm thấy hồ sơ sinh viên với Id '{id}'."));
        }

        var normalizedCode = request.MaSinhVien.Trim();
        var duplicateCode = await _db.HoSoSinhViens
            .AsNoTracking()
            .AnyAsync(x => x.Id != id && x.MaSinhVien.ToLower() == normalizedCode.ToLower(), ct);

        if (duplicateCode)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Mã sinh viên bị trùng",
                $"Mã sinh viên '{normalizedCode}' đã được sử dụng bởi hồ sơ khác."));
        }

        profile.MaSinhVien = normalizedCode;
        profile.NgaySinh = request.NgaySinh;
        profile.GioiTinh = request.GioiTinh.Trim();
        profile.SoDienThoai = request.SoDienThoai.Trim();
        profile.Khoa = request.Khoa.Trim();
        profile.Lop = request.Lop.Trim();
        profile.NgayCapNhat = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(MapToDto(profile, profile.NguoiDung!));
    }

    /// <summary>Xóa hồ sơ sinh viên (chỉ Quản trị viên; không xóa được nếu đã phát sinh dữ liệu liên quan).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanTriVien)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var profile = await _db.HoSoSinhViens
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (profile is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hồ sơ sinh viên",
                $"Không tìm thấy hồ sơ sinh viên với Id '{id}'."));
        }

        var studentUserId = profile.NguoiDungId;
        var hasRelatedData =
            await _db.DonDangKys.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.PhanBoOs.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.HopDongs.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.HoaDons.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.YeuCauSuaChuas.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.YeuCauChuyenPhongs.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.KhachThams.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct) ||
            await _db.NhatKyRaVaos.AsNoTracking().AnyAsync(x => x.SinhVienId == studentUserId, ct);

        if (hasRelatedData)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Không thể xóa hồ sơ",
                "Hồ sơ sinh viên đã phát sinh dữ liệu liên quan (đơn, phân bổ ở, hợp đồng, hóa đơn, yêu cầu hoặc nhật ký). Hãy khóa tài khoản thay vì xóa."));
        }

        _db.HoSoSinhViens.Remove(profile);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private static HoSoSinhVienDetailDto MapToDto(HoSoSinhVien profile, NguoiDung user) => new(
        profile.Id,
        profile.NguoiDungId,
        user.Email,
        user.HoTen,
        user.VaiTro,
        user.DangHoatDong,
        profile.MaSinhVien,
        profile.NgaySinh,
        profile.GioiTinh,
        profile.SoDienThoai,
        profile.Khoa,
        profile.Lop,
        profile.NgayTao,
        profile.NgayCapNhat);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
