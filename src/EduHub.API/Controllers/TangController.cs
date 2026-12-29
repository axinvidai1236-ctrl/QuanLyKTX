using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.Facility;
using EduHub.Domain.Entities;
using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/tang")]
[Produces("application/json")]
public class TangController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public TangController(EduHubDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType<List<TangResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TangResponse>>> GetAll([FromQuery] Guid? toaNhaId, CancellationToken ct)
    {
        var query = _db.Tangs.AsNoTracking();
        if (toaNhaId.HasValue)
            query = query.Where(x => x.ToaNhaId == toaNhaId.Value);

        var items = await query
            .OrderBy(x => x.ToaNha != null ? x.ToaNha.MaToaNha : "")
            .ThenBy(x => x.SoTang)
            .Select(x => new TangResponse(
                x.Id,
                x.ToaNhaId,
                x.ToaNha != null ? x.ToaNha.MaToaNha : null,
                x.ToaNha != null ? x.ToaNha.TenToaNha : null,
                x.SoTang,
                x.TenTang,
                x.NgayTao,
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TangResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TangResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _db.Tangs
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new TangResponse(
                x.Id,
                x.ToaNhaId,
                x.ToaNha != null ? x.ToaNha.MaToaNha : null,
                x.ToaNha != null ? x.ToaNha.TenToaNha : null,
                x.SoTang,
                x.TenTang,
                x.NgayTao,
                x.NgayCapNhat))
            .FirstOrDefaultAsync(ct);

        if (item is null)
            throw new KeyNotFoundException($"Không tìm thấy tầng có id '{id}'.");

        return Ok(item);
    }

    [HttpPost]
    [ProducesResponseType<TangResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TangResponse>> Create([FromBody] CreateTangRequest request, CancellationToken ct)
    {
        var toaNha = await _db.ToaNhas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.ToaNhaId, ct);
        if (toaNha is null)
            throw new KeyNotFoundException($"Không tìm thấy tòa nhà có id '{request.ToaNhaId}'.");

        var duplicated = await _db.Tangs
            .AnyAsync(x => x.ToaNhaId == request.ToaNhaId && x.SoTang == request.SoTang, ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Tầng số {request.SoTang} đã tồn tại trong tòa '{toaNha.MaToaNha}'.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var entity = new Tang
        {
            ToaNhaId = request.ToaNhaId,
            SoTang = request.SoTang,
            TenTang = string.IsNullOrWhiteSpace(request.TenTang) ? $"Tầng {request.SoTang}" : request.TenTang.Trim()
        };

        _db.Tangs.Add(entity);
        await _db.SaveChangesAsync(ct);

        var response = new TangResponse(
            entity.Id, entity.ToaNhaId, toaNha.MaToaNha, toaNha.TenToaNha, entity.SoTang, entity.TenTang, entity.NgayTao, entity.NgayCapNhat);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<TangResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TangResponse>> Update(Guid id, [FromBody] UpdateTangRequest request, CancellationToken ct)
    {
        var entity = await _db.Tangs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy tầng có id '{id}'.");

        var toaNha = await _db.ToaNhas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.ToaNhaId, ct);
        if (toaNha is null)
            throw new KeyNotFoundException($"Không tìm thấy tòa nhà có id '{request.ToaNhaId}'.");

        var duplicated = await _db.Tangs
            .AnyAsync(x => x.Id != id && x.ToaNhaId == request.ToaNhaId && x.SoTang == request.SoTang, ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Tầng số {request.SoTang} đã tồn tại trong tòa '{toaNha.MaToaNha}'.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        entity.ToaNhaId = request.ToaNhaId;
        entity.SoTang = request.SoTang;
        entity.TenTang = string.IsNullOrWhiteSpace(request.TenTang) ? $"Tầng {request.SoTang}" : request.TenTang.Trim();
        entity.NgayCapNhat = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(new TangResponse(
            entity.Id, entity.ToaNhaId, toaNha.MaToaNha, toaNha.TenToaNha, entity.SoTang, entity.TenTang, entity.NgayTao, entity.NgayCapNhat));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.Tangs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy tầng có id '{id}'.");

        var hasActiveOccupancy = await _db.PhanBoOs.AnyAsync(
            p => p.TrangThai == FacilityConstants.ActiveOccupancyStatus
                 && p.Giuong != null
                 && p.Giuong.Phong != null
                 && p.Giuong.Phong.TangId == id,
            ct);

        if (hasActiveOccupancy)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa tầng",
                "Tầng đang có sinh viên phân bổ ở hoạt động.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var hasRooms = await _db.Phongs.AnyAsync(p => p.TangId == id, ct);
        if (hasRooms)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa tầng",
                "Vui lòng xóa hết phòng thuộc tầng trước khi xóa tầng.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        _db.Tangs.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
