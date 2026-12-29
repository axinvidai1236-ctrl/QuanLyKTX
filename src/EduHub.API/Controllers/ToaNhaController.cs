using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.Facility;
using EduHub.Domain.Entities;
using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/toa-nha")]
[Produces("application/json")]
public class ToaNhaController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public ToaNhaController(EduHubDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType<List<ToaNhaResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ToaNhaResponse>>> GetAll(CancellationToken ct)
    {
        var items = await _db.ToaNhas
            .AsNoTracking()
            .OrderBy(x => x.MaToaNha)
            .Select(x => new ToaNhaResponse(
                x.Id, x.MaToaNha, x.TenToaNha, x.DiaChi, x.DangHoatDong, x.NgayTao, x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ToaNhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ToaNhaResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _db.ToaNhas
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new ToaNhaResponse(
                x.Id, x.MaToaNha, x.TenToaNha, x.DiaChi, x.DangHoatDong, x.NgayTao, x.NgayCapNhat))
            .FirstOrDefaultAsync(ct);

        if (item is null)
            throw new KeyNotFoundException($"Không tìm thấy tòa nhà có id '{id}'.");

        return Ok(item);
    }

    [HttpPost]
    [ProducesResponseType<ToaNhaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ToaNhaResponse>> Create([FromBody] CreateToaNhaRequest request, CancellationToken ct)
    {
        var ma = request.MaToaNha.Trim();
        var ten = request.TenToaNha.Trim();
        if (string.IsNullOrWhiteSpace(ma) || string.IsNullOrWhiteSpace(ten))
            throw new ArgumentException("Mã tòa nhà và tên tòa nhà không được để trống.");

        var duplicated = await _db.ToaNhas
            .AnyAsync(x => x.MaToaNha.ToLower() == ma.ToLower(), ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Mã tòa nhà '{ma}' đã tồn tại.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var entity = new ToaNha
        {
            MaToaNha = ma,
            TenToaNha = ten,
            DiaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim(),
            DangHoatDong = request.DangHoatDong
        };

        _db.ToaNhas.Add(entity);
        await _db.SaveChangesAsync(ct);

        var response = new ToaNhaResponse(
            entity.Id, entity.MaToaNha, entity.TenToaNha, entity.DiaChi, entity.DangHoatDong, entity.NgayTao, entity.NgayCapNhat);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ToaNhaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ToaNhaResponse>> Update(Guid id, [FromBody] UpdateToaNhaRequest request, CancellationToken ct)
    {
        var entity = await _db.ToaNhas.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy tòa nhà có id '{id}'.");

        var ma = request.MaToaNha.Trim();
        var ten = request.TenToaNha.Trim();
        if (string.IsNullOrWhiteSpace(ma) || string.IsNullOrWhiteSpace(ten))
            throw new ArgumentException("Mã tòa nhà và tên tòa nhà không được để trống.");

        var duplicated = await _db.ToaNhas
            .AnyAsync(x => x.Id != id && x.MaToaNha.ToLower() == ma.ToLower(), ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Mã tòa nhà '{ma}' đã tồn tại.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        entity.MaToaNha = ma;
        entity.TenToaNha = ten;
        entity.DiaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim();
        entity.DangHoatDong = request.DangHoatDong;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(new ToaNhaResponse(
            entity.Id, entity.MaToaNha, entity.TenToaNha, entity.DiaChi, entity.DangHoatDong, entity.NgayTao, entity.NgayCapNhat));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.ToaNhas.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy tòa nhà có id '{id}'.");

        var hasActiveOccupancy = await _db.PhanBoOs.AnyAsync(
            p => p.TrangThai == FacilityConstants.ActiveOccupancyStatus
                 && p.Giuong != null
                 && p.Giuong.Phong != null
                 && p.Giuong.Phong.Tang != null
                 && p.Giuong.Phong.Tang.ToaNhaId == id,
            ct);

        if (hasActiveOccupancy)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa tòa nhà",
                "Tòa nhà đang có sinh viên phân bổ ở hoạt động.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var hasFloors = await _db.Tangs.AnyAsync(t => t.ToaNhaId == id, ct);
        if (hasFloors)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa tòa nhà",
                "Vui lòng xóa hết tầng thuộc tòa nhà trước khi xóa tòa nhà.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        _db.ToaNhas.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
