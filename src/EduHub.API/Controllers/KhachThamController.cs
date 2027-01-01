using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.KhachTham;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/khach-tham")]
[Authorize]
[Produces("application/json")]
public sealed class KhachThamController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public KhachThamController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên xem lịch sử khách đến thăm mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<List<KhachThamDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<KhachThamDetailDto>>> GetMyVisitors(
        [FromQuery] bool? dangCoMat,
        [FromQuery] DateTimeOffset? tuNgay,
        [FromQuery] DateTimeOffset? denNgay,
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

        return await QueryAsync(userId.Value, null, dangCoMat, tuNgay, denNgay, ct);
    }

    /// <summary>Danh sách khách thăm (Nhân viên/Quản trị viên).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<KhachThamDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<KhachThamDetailDto>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] bool? dangCoMat,
        [FromQuery] DateTimeOffset? tuNgay,
        [FromQuery] DateTimeOffset? denNgay,
        CancellationToken ct)
    {
        return await QueryAsync(null, sinhVienId, dangCoMat, tuNgay, denNgay, ct);
    }

    /// <summary>Xem chi tiết lượt khách thăm (Sinh viên chỉ xem được của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<KhachThamDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KhachThamDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var visit = await LoadAsync(id, ct);
        if (visit is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy lượt khách thăm",
                $"Không tìm thấy lượt khách với Id '{id}'."));
        }

        var forbidden = CheckOwnership(visit.SinhVienId);
        if (forbidden is not null)
        {
            return forbidden;
        }

        return Ok(MapToDto(visit));
    }

    /// <summary>Nhân viên/Quản trị viên ghi nhận check-in khách thăm.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<KhachThamDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KhachThamDetailDto>> CheckIn(
        [FromBody] CreateKhachThamRequest request,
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

        var student = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == request.SinhVienId, ct);

        if (student is null || student.VaiTro != AppRoles.SinhVien)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy sinh viên",
                $"Không tìm thấy tài khoản sinh viên với Id '{request.SinhVienId}'."));
        }

        var now = DateTimeOffset.UtcNow;
        var visit = new KhachTham
        {
            SinhVienId = student.Id,
            HoTenKhach = request.HoTenKhach.Trim(),
            SoDienThoaiKhach = request.SoDienThoaiKhach?.Trim(),
            SoCccd = request.SoCccd?.Trim(),
            MucDich = request.MucDich.Trim(),
            ThoiGianVao = request.ThoiGianVao ?? now,
            NguoiGhiNhanId = userId.Value,
            NgayTao = now
        };

        _db.KhachThams.Add(visit);
        await _db.SaveChangesAsync(ct);

        visit.SinhVien = student;
        visit.NguoiGhiNhan = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        return CreatedAtAction(nameof(GetById), new { id = visit.Id }, MapToDto(visit));
    }

    /// <summary>Nhân viên/Quản trị viên ghi nhận check-out khách thăm.</summary>
    [HttpPatch("{id:guid}/check-out")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<KhachThamDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<KhachThamDetailDto>> CheckOut(
        Guid id,
        [FromBody] CheckOutKhachThamRequest? request,
        CancellationToken ct)
    {
        var visit = await LoadAsync(id, ct);
        if (visit is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy lượt khách thăm",
                $"Không tìm thấy lượt khách với Id '{id}'."));
        }

        if (visit.ThoiGianRa.HasValue)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Khách đã check-out",
                $"Lượt khách này đã ra lúc {visit.ThoiGianRa:yyyy-MM-dd HH:mm:ss}."));
        }

        var thoiGianRa = request?.ThoiGianRa ?? DateTimeOffset.UtcNow;
        if (thoiGianRa < visit.ThoiGianVao)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Thời gian không hợp lệ",
                "Thời gian ra không được nhỏ hơn thời gian vào."));
        }

        visit.ThoiGianRa = thoiGianRa;
        visit.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        visit.NguoiGhiNhan = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == visit.NguoiGhiNhanId, ct);

        return Ok(MapToDto(visit));
    }

    private async Task<ActionResult<List<KhachThamDetailDto>>> QueryAsync(
        Guid? ownerId,
        Guid? sinhVienIdFilter,
        bool? dangCoMat,
        DateTimeOffset? tuNgay,
        DateTimeOffset? denNgay,
        CancellationToken ct)
    {
        var query = _db.KhachThams
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.NguoiGhiNhan)
            .AsQueryable();

        if (ownerId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == ownerId.Value);
        }

        var studentId = sinhVienIdFilter ?? ownerId;
        if (sinhVienIdFilter.HasValue && ownerId.HasValue && sinhVienIdFilter.Value != ownerId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem khách thăm của chính mình."));
        }

        if (studentId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == studentId.Value);
        }

        if (dangCoMat.HasValue)
        {
            query = dangCoMat.Value
                ? query.Where(x => x.ThoiGianRa == null)
                : query.Where(x => x.ThoiGianRa != null);
        }

        if (tuNgay.HasValue)
        {
            query = query.Where(x => x.ThoiGianVao >= tuNgay.Value);
        }

        if (denNgay.HasValue)
        {
            var end = NormalizeEndOfDay(denNgay.Value);
            query = query.Where(x => x.ThoiGianVao <= end);
        }

        var items = await query
            .OrderByDescending(x => x.ThoiGianVao)
            .ToListAsync(ct);

        return Ok(items.Select(MapToDto).ToList());
    }

    private Task<KhachTham?> LoadAsync(Guid id, CancellationToken ct) =>
        _db.KhachThams
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.NguoiGhiNhan)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    private ObjectResult? CheckOwnership(Guid sinhVienId)
    {
        if (User.IsManager() || sinhVienId == User.GetUserId())
        {
            return null;
        }

        return StatusCode(StatusCodes.Status403Forbidden, CreateError(
            StatusCodes.Status403Forbidden,
            "Không có quyền truy cập",
            "Bạn chỉ có thể xem thông tin khách thăm của chính mình."));
    }

    private static DateTimeOffset NormalizeEndOfDay(DateTimeOffset value)
    {
        var time = value.TimeOfDay;
        if (time == TimeSpan.Zero && value.Offset == TimeSpan.Zero)
        {
            return value.AddDays(1).AddTicks(-1);
        }

        return value;
    }

    private static KhachThamDetailDto MapToDto(KhachTham x) => new(
        x.Id,
        x.SinhVienId,
        x.SinhVien?.HoSoSinhVien?.MaSinhVien,
        x.SinhVien?.HoTen ?? string.Empty,
        x.HoTenKhach,
        x.SoDienThoaiKhach,
        x.SoCccd,
        x.MucDich,
        x.ThoiGianVao,
        x.ThoiGianRa,
        x.NguoiGhiNhanId,
        x.NguoiGhiNhan?.HoTen,
        x.NgayTao,
        x.NgayCapNhat);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
