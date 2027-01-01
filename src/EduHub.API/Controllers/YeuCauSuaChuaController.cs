using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.YeuCauSuaChua;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/yeu-cau-sua-chua")]
[Authorize]
[Produces("application/json")]
public sealed class YeuCauSuaChuaController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public YeuCauSuaChuaController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên xem yêu cầu sửa chữa của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<List<YeuCauSuaChuaDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<YeuCauSuaChuaDetailDto>>> GetMyRequests(
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(CreateError(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                "Token không chứa định danh người dùng hợp lệ."));
        }

        return await QueryRequestsAsync(userId.Value, null, null, trangThai, ct);
    }

    /// <summary>Danh sách yêu cầu sửa chữa (Nhân viên/Quản trị viên).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<YeuCauSuaChuaDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<YeuCauSuaChuaDetailDto>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] Guid? phongId,
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        return await QueryRequestsAsync(sinhVienId, phongId, null, trangThai, ct);
    }

    /// <summary>Xem chi tiết yêu cầu (Sinh viên chỉ xem được yêu cầu của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<YeuCauSuaChuaDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<YeuCauSuaChuaDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var request = await LoadRequestAsync(id, ct);
        if (request is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu sửa chữa",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        if (!User.IsManager() && request.SinhVienId != User.GetUserId())
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem yêu cầu sửa chữa của chính mình."));
        }

        return Ok(MapToDto(request));
    }

    /// <summary>Sinh viên tạo yêu cầu sửa chữa cho phòng mình đang ở.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<YeuCauSuaChuaDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<YeuCauSuaChuaDetailDto>> Create(
        [FromBody] CreateYeuCauSuaChuaRequest request,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(CreateError(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                "Token không chứa định danh người dùng hợp lệ."));
        }

        if (!YeuCauSuaChuaMucDo.TryNormalize(request.MucDoUuTien, out var priority))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Mức độ ưu tiên không hợp lệ",
                $"Mức độ ưu tiên phải thuộc danh sách: {string.Join(", ", YeuCauSuaChuaMucDo.All)}."));
        }

        var room = await _db.Phongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.PhongId, ct);

        if (room is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy phòng",
                $"Không tìm thấy phòng với Id '{request.PhongId}'."));
        }

        var isOccupant = await _db.PhanBoOs
            .AsNoTracking()
            .AnyAsync(x =>
                x.SinhVienId == userId.Value &&
                x.TrangThai == "Đang ở" &&
                x.Giuong != null &&
                x.Giuong.PhongId == room.Id, ct);

        if (!isOccupant)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Phòng không hợp lệ",
                "Bạn chỉ có thể gửi yêu cầu sửa chữa cho phòng mình đang ở."));
        }

        var entity = new YeuCauSuaChua
        {
            SinhVienId = userId.Value,
            PhongId = room.Id,
            TieuDe = request.TieuDe.Trim(),
            MoTa = request.MoTa.Trim(),
            MucDoUuTien = priority,
            TrangThai = YeuCauSuaChuaTrangThai.ChoXuLy,
            ChiPhi = 0m,
            DanhSachAnhJson = request.DanhSachAnhJson?.Trim(),
            NgayTao = DateTimeOffset.UtcNow
        };

        _db.YeuCauSuaChuas.Add(entity);
        await _db.SaveChangesAsync(ct);

        var student = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstAsync(x => x.Id == userId.Value, ct);

        entity.SinhVien = student;
        entity.Phong = room;

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, MapToDto(entity));
    }

    /// <summary>Nhân viên/Quản trị viên cập nhật trạng thái, chi phí, ghi chú xử lý và người phụ trách.</summary>
    [HttpPatch("{id:guid}/xu-ly")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<YeuCauSuaChuaDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<YeuCauSuaChuaDetailDto>> Process(
        Guid id,
        [FromBody] XuLyYeuCauSuaChuaRequest request,
        CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(CreateError(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                "Token không chứa định danh người dùng hợp lệ."));
        }

        if (!YeuCauSuaChuaTrangThai.TryNormalize(request.TrangThai, out var status))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Trạng thái không hợp lệ",
                $"Trạng thái phải thuộc danh sách: {string.Join(", ", YeuCauSuaChuaTrangThai.All)}."));
        }

        var entity = await LoadRequestAsync(id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu sửa chữa",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        var now = DateTimeOffset.UtcNow;
        entity.TrangThai = status;
        entity.NguoiPhuTrachId = userId.Value;
        if (request.ChiPhi.HasValue)
        {
            entity.ChiPhi = Math.Round(request.ChiPhi.Value, 2, MidpointRounding.AwayFromZero);
        }

        if (!string.IsNullOrWhiteSpace(request.GhiChuXuLy))
        {
            entity.GhiChuXuLy = request.GhiChuXuLy.Trim();
        }

        entity.ThoiGianHoanThanh = status == YeuCauSuaChuaTrangThai.HoanThanh
            ? entity.ThoiGianHoanThanh ?? now
            : null;
        entity.NgayCapNhat = now;

        await _db.SaveChangesAsync(ct);

        entity.NguoiPhuTrach = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        return Ok(MapToDto(entity));
    }

    /// <summary>Xóa yêu cầu sửa chưa xử lý (chỉ Quản trị viên).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanTriVien)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.YeuCauSuaChuas.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu sửa chữa",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        if (entity.TrangThai == YeuCauSuaChuaTrangThai.HoanThanh)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Không thể xóa yêu cầu",
                "Yêu cầu đã hoàn thành và cần giữ lại để tra cứu."));
        }

        _db.YeuCauSuaChuas.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private async Task<ActionResult<List<YeuCauSuaChuaDetailDto>>> QueryRequestsAsync(
        Guid? sinhVienId,
        Guid? phongId,
        Guid? sinhVienIdForStudent,
        string? trangThai,
        CancellationToken ct)
    {
        var query = _db.YeuCauSuaChuas
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.Phong)
            .Include(x => x.NguoiPhuTrach)
            .AsQueryable();

        var ownerId = sinhVienId ?? sinhVienIdForStudent;
        if (ownerId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == ownerId.Value);
        }

        if (phongId.HasValue)
        {
            query = query.Where(x => x.PhongId == phongId.Value);
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            if (!YeuCauSuaChuaTrangThai.TryNormalize(trangThai, out var normalized))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Trạng thái không hợp lệ",
                    $"Trạng thái phải thuộc danh sách: {string.Join(", ", YeuCauSuaChuaTrangThai.All)}."));
            }

            query = query.Where(x => x.TrangThai == normalized);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Ok(items.Select(MapToDto).ToList());
    }

    private Task<YeuCauSuaChua?> LoadRequestAsync(Guid id, CancellationToken ct) =>
        _db.YeuCauSuaChuas
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.Phong)
            .Include(x => x.NguoiPhuTrach)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    private static YeuCauSuaChuaDetailDto MapToDto(YeuCauSuaChua x) => new(
        x.Id,
        x.SinhVienId,
        x.SinhVien?.HoSoSinhVien?.MaSinhVien,
        x.SinhVien?.HoTen ?? string.Empty,
        x.PhongId,
        x.Phong?.MaPhong,
        x.TieuDe,
        x.MoTa,
        x.MucDoUuTien,
        x.TrangThai,
        x.NguoiPhuTrachId,
        x.NguoiPhuTrach?.HoTen,
        x.GhiChuXuLy,
        x.ChiPhi,
        x.ThoiGianHoanThanh,
        x.DanhSachAnhJson,
        x.NgayTao,
        x.NgayCapNhat);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
