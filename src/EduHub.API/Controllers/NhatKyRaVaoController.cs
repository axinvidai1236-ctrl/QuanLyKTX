using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.NhatKyRaVao;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/nhat-ky-ra-vao")]
[Authorize]
[Produces("application/json")]
public sealed class NhatKyRaVaoController : ControllerBase
{
    private const string KetQuaMacDinh = "Thành công";

    private readonly IEduHubDbContext _db;

    public NhatKyRaVaoController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên xem lịch sử ra/vào của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<List<NhatKyRaVaoDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<NhatKyRaVaoDetailDto>>> GetMyLogs(
        [FromQuery] string? loai,
        [FromQuery] string? cong,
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

        return await QueryAsync(userId.Value, null, loai, cong, tuNgay, denNgay, ct);
    }

    /// <summary>Danh sách nhật ký ra/vào (Nhân viên/Quản trị viên).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<NhatKyRaVaoDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<NhatKyRaVaoDetailDto>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] string? loai,
        [FromQuery] string? cong,
        [FromQuery] DateTimeOffset? tuNgay,
        [FromQuery] DateTimeOffset? denNgay,
        CancellationToken ct)
    {
        return await QueryAsync(null, sinhVienId, loai, cong, tuNgay, denNgay, ct);
    }

    /// <summary>Xem chi tiết bản ghi ra/vào (Sinh viên chỉ xem được của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<NhatKyRaVaoDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NhatKyRaVaoDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var entry = await _db.NhatKyRaVaos
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entry is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy bản ghi ra/vào",
                $"Không tìm thấy bản ghi với Id '{id}'."));
        }

        var forbidden = CheckOwnership(entry.SinhVienId);
        if (forbidden is not null)
        {
            return forbidden;
        }

        return Ok(MapToDto(entry));
    }

    /// <summary>Nhân viên/Quản trị viên ghi nhận sinh viên vào/ra cổng ký túc xá.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<NhatKyRaVaoDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NhatKyRaVaoDetailDto>> Create(
        [FromBody] CreateNhatKyRaVaoRequest request,
        CancellationToken ct)
    {
        if (!NhatKyRaVaoLoai.TryNormalize(request.Loai, out var loai))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Loại ra/vào không hợp lệ",
                $"Loại phải thuộc danh sách: {string.Join(", ", NhatKyRaVaoLoai.All)}."));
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

        var entry = new NhatKyRaVao
        {
            SinhVienId = student.Id,
            Loai = loai,
            Cong = request.Cong.Trim(),
            KetQua = string.IsNullOrWhiteSpace(request.KetQua)
                ? KetQuaMacDinh
                : request.KetQua.Trim(),
            DuLieuGoc = request.DuLieuGoc?.Trim(),
            ThoiGian = request.ThoiGian ?? DateTimeOffset.UtcNow
        };

        _db.NhatKyRaVaos.Add(entry);
        await _db.SaveChangesAsync(ct);

        entry.SinhVien = student;
        return CreatedAtAction(nameof(GetById), new { id = entry.Id }, MapToDto(entry));
    }

    private async Task<ActionResult<List<NhatKyRaVaoDetailDto>>> QueryAsync(
        Guid? ownerId,
        Guid? sinhVienIdFilter,
        string? loai,
        string? cong,
        DateTimeOffset? tuNgay,
        DateTimeOffset? denNgay,
        CancellationToken ct)
    {
        if (!NhatKyRaVaoLoai.TryNormalize(loai, out var normalizedLoai) &&
            !string.IsNullOrWhiteSpace(loai))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Loại ra/vào không hợp lệ",
                $"Loại phải thuộc danh sách: {string.Join(", ", NhatKyRaVaoLoai.All)}."));
        }

        var query = _db.NhatKyRaVaos
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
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
                "Bạn chỉ có thể xem nhật ký ra/vào của chính mình."));
        }

        if (studentId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == studentId.Value);
        }

        if (!string.IsNullOrWhiteSpace(loai))
        {
            query = query.Where(x => x.Loai == normalizedLoai);
        }

        if (!string.IsNullOrWhiteSpace(cong))
        {
            var congFilter = cong.Trim();
            query = query.Where(x => x.Cong == congFilter);
        }

        if (tuNgay.HasValue)
        {
            query = query.Where(x => x.ThoiGian >= tuNgay.Value);
        }

        if (denNgay.HasValue)
        {
            var end = NormalizeEndOfDay(denNgay.Value);
            query = query.Where(x => x.ThoiGian <= end);
        }

        var items = await query
            .OrderByDescending(x => x.ThoiGian)
            .ToListAsync(ct);

        return Ok(items.Select(MapToDto).ToList());
    }

    private ObjectResult? CheckOwnership(Guid sinhVienId)
    {
        if (User.IsManager() || sinhVienId == User.GetUserId())
        {
            return null;
        }

        return StatusCode(StatusCodes.Status403Forbidden, CreateError(
            StatusCodes.Status403Forbidden,
            "Không có quyền truy cập",
            "Bạn chỉ có thể xem nhật ký ra/vào của chính mình."));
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

    private static NhatKyRaVaoDetailDto MapToDto(NhatKyRaVao x) => new(
        x.Id,
        x.SinhVienId,
        x.SinhVien?.HoSoSinhVien?.MaSinhVien,
        x.SinhVien?.HoTen ?? string.Empty,
        x.ThoiGian,
        x.Loai,
        x.Cong,
        x.KetQua,
        x.DuLieuGoc,
        x.NgayTao);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
