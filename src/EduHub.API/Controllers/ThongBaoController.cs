using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.ThongBao;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/thong-bao")]
[Authorize]
[Produces("application/json")]
public sealed class ThongBaoController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public ThongBaoController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên/Nhân viên/Admin xem thông báo của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<List<ThongBaoDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<ThongBaoDetailDto>>> GetMyNotifications(
        [FromQuery] bool? daDoc,
        [FromQuery] string? loai,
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

        return await QueryAsync(userId.Value, null, daDoc, loai, ct);
    }

    /// <summary>Danh sách toàn bộ thông báo (Nhân viên/Quản trị viên).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<ThongBaoDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ThongBaoDetailDto>>> GetAll(
        [FromQuery] Guid? nguoiDungId,
        [FromQuery] bool? daDoc,
        [FromQuery] string? loai,
        CancellationToken ct)
    {
        return await QueryAsync(null, nguoiDungId, daDoc, loai, ct);
    }

    /// <summary>Xem chi tiết thông báo (Sinh viên chỉ xem được thông báo của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<ThongBaoDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThongBaoDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var notification = await LoadAsync(id, ct);
        if (notification is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy thông báo",
                $"Không tìm thấy thông báo với Id '{id}'."));
        }

        var forbidden = CheckOwnership(notification.NguoiDungId);
        if (forbidden is not null)
        {
            return forbidden;
        }

        return Ok(MapToDto(notification));
    }

    /// <summary>Nhân viên/Quản trị viên gửi thông báo cho một người dùng cụ thể.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<ThongBaoDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThongBaoDetailDto>> Create(
        [FromBody] CreateThongBaoRequest request,
        CancellationToken ct)
    {
        if (!ThongBaoLoai.TryNormalize(request.Loai, out var loai))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Loại thông báo không hợp lệ",
                $"Loại phải thuộc danh sách: {string.Join(", ", ThongBaoLoai.All)}."));
        }

        var recipient = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == request.NguoiDungId, ct);

        if (recipient is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người nhận",
                $"Không tìm thấy người dùng với Id '{request.NguoiDungId}'."));
        }

        var notification = new ThongBao
        {
            NguoiDungId = recipient.Id,
            TieuDe = request.TieuDe.Trim(),
            NoiDung = request.NoiDung.Trim(),
            Loai = loai,
            DuongDan = request.DuongDan?.Trim(),
            DaDoc = false
        };

        _db.ThongBaos.Add(notification);
        await _db.SaveChangesAsync(ct);

        notification.NguoiDung = recipient;
        return CreatedAtAction(nameof(GetById), new { id = notification.Id }, MapToDto(notification));
    }

    /// <summary>Nhân viên/Quản trị viên gửi cùng một thông báo cho nhiều người dùng.</summary>
    [HttpPost("nhieu")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<ThongBaoDetailDto>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ThongBaoDetailDto>>> CreateMany(
        [FromBody] CreateManyThongBaoRequest request,
        CancellationToken ct)
    {
        if (!ThongBaoLoai.TryNormalize(request.Loai, out var loai))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Loại thông báo không hợp lệ",
                $"Loại phải thuộc danh sách: {string.Join(", ", ThongBaoLoai.All)}."));
        }

        var ids = request.NguoiDungIds.Distinct().ToList();
        var recipients = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync(ct);

        if (recipients.Count != ids.Count)
        {
            var missing = ids.Except(recipients.Select(x => x.Id)).ToList();
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người nhận",
                $"Không tìm thấy người dùng: {string.Join(", ", missing)}."));
        }

        var now = DateTimeOffset.UtcNow;
        var created = recipients.Select(recipient => new ThongBao
        {
            NguoiDungId = recipient.Id,
            TieuDe = request.TieuDe.Trim(),
            NoiDung = request.NoiDung.Trim(),
            Loai = loai,
            DuongDan = request.DuongDan?.Trim(),
            DaDoc = false,
            NgayTao = now
        }).ToList();

        _db.ThongBaos.AddRange(created);
        await _db.SaveChangesAsync(ct);

        var recipientById = recipients.ToDictionary(x => x.Id);
        foreach (var item in created)
        {
            item.NguoiDung = recipientById[item.NguoiDungId];
        }

        return StatusCode(StatusCodes.Status201Created, created.Select(MapToDto).ToList());
    }

    /// <summary>Đánh dấu một thông báo là đã đọc (Sinh viên chỉ thao tác trên thông báo của mình).</summary>
    [HttpPatch("{id:guid}/da-doc")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<ThongBaoDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThongBaoDetailDto>> MarkAsRead(Guid id, CancellationToken ct)
    {
        var notification = await LoadAsync(id, ct);
        if (notification is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy thông báo",
                $"Không tìm thấy thông báo với Id '{id}'."));
        }

        var forbidden = CheckOwnership(notification.NguoiDungId);
        if (forbidden is not null)
        {
            return forbidden;
        }

        if (!notification.DaDoc)
        {
            notification.DaDoc = true;
            notification.NgayCapNhat = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        return Ok(MapToDto(notification));
    }

    /// <summary>Đánh dấu tất cả thông báo của người dùng hiện tại là đã đọc.</summary>
    [HttpPatch("me/doc-tat-ca")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(CreateError(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                "Token không chứa định danh người dùng hợp lệ."));
        }

        var unread = await _db.ThongBaos
            .Where(x => x.NguoiDungId == userId.Value && !x.DaDoc)
            .ToListAsync(ct);

        if (unread.Count == 0)
        {
            return Ok(new { daCapNhat = 0 });
        }

        var now = DateTimeOffset.UtcNow;
        foreach (var item in unread)
        {
            item.DaDoc = true;
            item.NgayCapNhat = now;
        }

        await _db.SaveChangesAsync(ct);
        return Ok(new { daCapNhat = unread.Count });
    }

    /// <summary>Quản trị viên xóa thông báo.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanTriVien)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var notification = await _db.ThongBaos.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (notification is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy thông báo",
                $"Không tìm thấy thông báo với Id '{id}'."));
        }

        _db.ThongBaos.Remove(notification);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private async Task<ActionResult<List<ThongBaoDetailDto>>> QueryAsync(
        Guid? ownerId,
        Guid? nguoiDungIdFilter,
        bool? daDoc,
        string? loai,
        CancellationToken ct)
    {
        if (!ThongBaoLoai.TryNormalize(loai, out var normalizedLoai) &&
            !string.IsNullOrWhiteSpace(loai))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Loại thông báo không hợp lệ",
                $"Loại phải thuộc danh sách: {string.Join(", ", ThongBaoLoai.All)}."));
        }

        var query = _db.ThongBaos
            .AsNoTracking()
            .Include(x => x.NguoiDung).ThenInclude(u => u!.HoSoSinhVien)
            .AsQueryable();

        if (ownerId.HasValue)
        {
            query = query.Where(x => x.NguoiDungId == ownerId.Value);
        }

        var recipientId = nguoiDungIdFilter ?? ownerId;
        if (ownerId.HasValue && nguoiDungIdFilter.HasValue && nguoiDungIdFilter.Value != ownerId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem thông báo của chính mình."));
        }

        if (recipientId.HasValue)
        {
            query = query.Where(x => x.NguoiDungId == recipientId.Value);
        }

        if (daDoc.HasValue)
        {
            query = query.Where(x => x.DaDoc == daDoc.Value);
        }

        if (!string.IsNullOrWhiteSpace(loai))
        {
            query = query.Where(x => x.Loai == normalizedLoai);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Ok(items.Select(MapToDto).ToList());
    }

    private Task<ThongBao?> LoadAsync(Guid id, CancellationToken ct) =>
        _db.ThongBaos
            .Include(x => x.NguoiDung).ThenInclude(u => u!.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    private ObjectResult? CheckOwnership(Guid nguoiDungId)
    {
        if (User.IsManager() || nguoiDungId == User.GetUserId())
        {
            return null;
        }

        return StatusCode(StatusCodes.Status403Forbidden, CreateError(
            StatusCodes.Status403Forbidden,
            "Không có quyền truy cập",
            "Bạn chỉ có thể xem hoặc đánh dấu đã đọc thông báo của chính mình."));
    }

    private static ThongBaoDetailDto MapToDto(ThongBao x) => new(
        x.Id,
        x.NguoiDungId,
        x.NguoiDung?.HoSoSinhVien?.MaSinhVien,
        x.NguoiDung?.HoTen ?? string.Empty,
        x.NguoiDung?.Email ?? string.Empty,
        x.TieuDe,
        x.NoiDung,
        x.Loai,
        x.DaDoc,
        x.DuongDan,
        x.NgayTao,
        x.NgayCapNhat);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
