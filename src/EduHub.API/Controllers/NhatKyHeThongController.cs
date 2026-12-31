using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.NhatKyHeThong;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/nhat-ky-he-thong")]
[Authorize(Roles = AppRoles.QuanTriVien)]
[Produces("application/json")]
public sealed class NhatKyHeThongController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public NhatKyHeThongController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Quản trị viên xem nhật ký thao tác quan trọng của toàn hệ thống.</summary>
    [HttpGet]
    [ProducesResponseType<List<NhatKyHeThongDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<NhatKyHeThongDetailDto>>> GetAll(
        [FromQuery] string? hanhDong,
        [FromQuery] string? tenBang,
        [FromQuery] string? maBanGhi,
        [FromQuery] Guid? nguoiThucHienId,
        [FromQuery] DateTimeOffset? tuNgay,
        [FromQuery] DateTimeOffset? denNgay,
        [FromQuery] int? limit,
        CancellationToken ct)
    {
        var query = _db.NhatKyHeThongs
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(hanhDong))
        {
            var keyword = hanhDong.Trim();
            query = query.Where(x => x.HanhDong.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(tenBang))
        {
            var table = tenBang.Trim();
            query = query.Where(x => x.TenBang == table);
        }

        if (!string.IsNullOrWhiteSpace(maBanGhi))
        {
            var recordId = maBanGhi.Trim();
            query = query.Where(x => x.MaBanGhi == recordId);
        }

        if (nguoiThucHienId.HasValue)
        {
            query = query.Where(x => x.NguoiThucHienId == nguoiThucHienId.Value);
        }

        if (tuNgay.HasValue)
        {
            query = query.Where(x => x.NgayTao >= tuNgay.Value);
        }

        if (denNgay.HasValue)
        {
            var end = denNgay.Value.TimeOfDay == TimeSpan.Zero && denNgay.Value.Offset == TimeSpan.Zero
                ? denNgay.Value.AddDays(1).AddTicks(-1)
                : denNgay.Value;
            query = query.Where(x => x.NgayTao <= end);
        }

        var take = Math.Clamp(limit ?? 200, 1, 1000);
        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .Take(take)
            .ToListAsync(ct);

        var actorIds = items
            .Where(x => x.NguoiThucHienId.HasValue)
            .Select(x => x.NguoiThucHienId!.Value)
            .Distinct()
            .ToList();

        var actors = actorIds.Count == 0
            ? new Dictionary<Guid, NguoiDung>()
            : await _db.NguoiDungs
                .AsNoTracking()
                .Where(x => actorIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, ct);

        return Ok(items.Select(x => MapToDto(x, actors)).ToList());
    }

    /// <summary>Quản trị viên xem chi tiết một bản ghi nhật ký hệ thống.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<NhatKyHeThongDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NhatKyHeThongDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var entry = await _db.NhatKyHeThongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entry is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy nhật ký hệ thống",
                $"Không tìm thấy bản ghi với Id '{id}'."));
        }

        NguoiDung? actor = entry.NguoiThucHienId.HasValue
            ? await _db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(x => x.Id == entry.NguoiThucHienId.Value, ct)
            : null;

        return Ok(MapToDto(entry, actor is null
            ? new Dictionary<Guid, NguoiDung>()
            : new Dictionary<Guid, NguoiDung> { [actor.Id] = actor }));
    }

    private static NhatKyHeThongDetailDto MapToDto(
        NhatKyHeThong x,
        IReadOnlyDictionary<Guid, NguoiDung> actors)
    {
        NguoiDung? actor = x.NguoiThucHienId.HasValue && actors.TryGetValue(x.NguoiThucHienId.Value, out var found)
            ? found
            : null;

        return new NhatKyHeThongDetailDto(
            x.Id,
            x.NguoiThucHienId,
            actor?.HoTen,
            actor?.Email,
            x.HanhDong,
            x.TenBang,
            x.MaBanGhi,
            x.ChiTiet,
            x.NgayTao);
    }

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
