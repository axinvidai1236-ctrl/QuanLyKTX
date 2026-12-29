using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.Facility;
using EduHub.Domain.Entities;
using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/giuong")]
[Produces("application/json")]
public class GiuongController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public GiuongController(EduHubDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType<List<GiuongResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GiuongResponse>>> GetAll(
        [FromQuery] Guid? phongId,
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        var query = _db.Giuongs.AsNoTracking();

        if (phongId.HasValue)
            query = query.Where(x => x.PhongId == phongId.Value);
        if (!string.IsNullOrWhiteSpace(trangThai))
            query = query.Where(x => x.TrangThai == trangThai.Trim());

        var items = await query
            .OrderBy(x => x.Phong != null ? x.Phong.MaPhong : "")
            .ThenBy(x => x.MaGiuong)
            .Select(x => new GiuongResponse(
                x.Id,
                x.PhongId,
                x.Phong != null ? x.Phong.MaPhong : null,
                x.MaGiuong,
                x.TrangThai,
                x.NgayTao,
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<GiuongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GiuongResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _db.Giuongs
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new GiuongResponse(
                x.Id,
                x.PhongId,
                x.Phong != null ? x.Phong.MaPhong : null,
                x.MaGiuong,
                x.TrangThai,
                x.NgayTao,
                x.NgayCapNhat))
            .FirstOrDefaultAsync(ct);

        if (item is null)
            throw new KeyNotFoundException($"Không tìm thấy giường có id '{id}'.");

        return Ok(item);
    }

    [HttpPost]
    [ProducesResponseType<GiuongResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GiuongResponse>> Create([FromBody] CreateGiuongRequest request, CancellationToken ct)
    {
        var maGiuong = request.MaGiuong.Trim();
        var trangThai = request.TrangThai.Trim();

        ValidateBedFields(maGiuong, trangThai);

        var phong = await _db.Phongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.PhongId, ct);
        if (phong is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{request.PhongId}'.");

        var duplicated = await _db.Giuongs
            .AnyAsync(x => x.PhongId == request.PhongId && x.MaGiuong.ToLower() == maGiuong.ToLower(), ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Mã giường '{maGiuong}' đã tồn tại trong phòng '{phong.MaPhong}'.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var entity = new Giuong
        {
            PhongId = request.PhongId,
            MaGiuong = maGiuong,
            TrangThai = trangThai
        };

        _db.Giuongs.Add(entity);
        await _db.SaveChangesAsync(ct);

        var response = new GiuongResponse(
            entity.Id, entity.PhongId, phong.MaPhong, entity.MaGiuong, entity.TrangThai, entity.NgayTao, entity.NgayCapNhat);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<GiuongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GiuongResponse>> Update(Guid id, [FromBody] UpdateGiuongRequest request, CancellationToken ct)
    {
        var entity = await _db.Giuongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy giường có id '{id}'.");

        var maGiuong = request.MaGiuong.Trim();
        var trangThai = request.TrangThai.Trim();

        ValidateBedFields(maGiuong, trangThai);

        var phong = await _db.Phongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.PhongId, ct);
        if (phong is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{request.PhongId}'.");

        var duplicated = await _db.Giuongs
            .AnyAsync(x => x.Id != id && x.PhongId == request.PhongId && x.MaGiuong.ToLower() == maGiuong.ToLower(), ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Mã giường '{maGiuong}' đã tồn tại trong phòng '{phong.MaPhong}'.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        entity.PhongId = request.PhongId;
        entity.MaGiuong = maGiuong;
        entity.TrangThai = trangThai;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(new GiuongResponse(
            entity.Id, entity.PhongId, phong.MaPhong, entity.MaGiuong, entity.TrangThai, entity.NgayTao, entity.NgayCapNhat));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.Giuongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy giường có id '{id}'.");

        var hasActiveOccupancy = await _db.PhanBoOs.AnyAsync(
            p => p.GiuongId == id && p.TrangThai == FacilityConstants.ActiveOccupancyStatus,
            ct);

        if (hasActiveOccupancy)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa giường",
                "Giường đang có sinh viên phân bổ ở hoạt động.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        _db.Giuongs.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private static void ValidateBedFields(string maGiuong, string trangThai)
    {
        if (string.IsNullOrWhiteSpace(maGiuong))
            throw new ArgumentException("Mã giường không được để trống.");

        if (!FacilityConstants.AllowedBedStatuses.Contains(trangThai))
            throw new ArgumentException($"Trạng thái giường phải là một trong: {string.Join(", ", FacilityConstants.AllowedBedStatuses)}.");
    }
}
