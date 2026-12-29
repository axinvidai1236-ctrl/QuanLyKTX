using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.Facility;
using EduHub.Domain.Entities;
using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/phong")]
[Produces("application/json")]
public class PhongController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public PhongController(EduHubDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    [ProducesResponseType<List<PhongResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PhongResponse>>> GetAll(
        [FromQuery] Guid? toaNhaId,
        [FromQuery] Guid? tangId,
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        var query = _db.Phongs.AsNoTracking();

        if (tangId.HasValue)
            query = query.Where(x => x.TangId == tangId.Value);
        if (toaNhaId.HasValue)
            query = query.Where(x => x.Tang != null && x.Tang.ToaNhaId == toaNhaId.Value);
        if (!string.IsNullOrWhiteSpace(trangThai))
            query = query.Where(x => x.TrangThai == trangThai.Trim());

        var items = await query
            .OrderBy(x => x.MaPhong)
            .Select(x => new PhongResponse(
                x.Id,
                x.TangId,
                x.Tang != null ? x.Tang.ToaNhaId : null,
                x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.MaToaNha : null,
                x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.TenToaNha : null,
                x.Tang != null ? x.Tang.SoTang : null,
                x.MaPhong,
                x.LoaiPhong,
                x.SucChua,
                x.GiaThueThang,
                x.TrangThai,
                x.NgayTao,
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PhongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PhongResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _db.Phongs
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new PhongResponse(
                x.Id,
                x.TangId,
                x.Tang != null ? x.Tang.ToaNhaId : null,
                x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.MaToaNha : null,
                x.Tang != null && x.Tang.ToaNha != null ? x.Tang.ToaNha.TenToaNha : null,
                x.Tang != null ? x.Tang.SoTang : null,
                x.MaPhong,
                x.LoaiPhong,
                x.SucChua,
                x.GiaThueThang,
                x.TrangThai,
                x.NgayTao,
                x.NgayCapNhat))
            .FirstOrDefaultAsync(ct);

        if (item is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{id}'.");

        return Ok(item);
    }

    [HttpPost]
    [ProducesResponseType<PhongResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PhongResponse>> Create([FromBody] CreatePhongRequest request, CancellationToken ct)
    {
        var maPhong = request.MaPhong.Trim();
        var loaiPhong = request.LoaiPhong.Trim();
        var trangThai = request.TrangThai.Trim();

        ValidateRoomFields(maPhong, loaiPhong, request.SucChua, request.GiaThueThang, trangThai);

        var tang = await _db.Tangs
            .AsNoTracking()
            .Include(x => x.ToaNha)
            .FirstOrDefaultAsync(x => x.Id == request.TangId, ct);
        if (tang is null)
            throw new KeyNotFoundException($"Không tìm thấy tầng có id '{request.TangId}'.");

        var duplicated = await _db.Phongs
            .AnyAsync(x => x.TangId == request.TangId && x.MaPhong.ToLower() == maPhong.ToLower(), ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Mã phòng '{maPhong}' đã tồn tại ở tầng {tang.SoTang}.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var entity = new Phong
        {
            TangId = request.TangId,
            MaPhong = maPhong,
            LoaiPhong = loaiPhong,
            SucChua = request.SucChua,
            GiaThueThang = request.GiaThueThang,
            TrangThai = trangThai
        };

        _db.Phongs.Add(entity);
        await _db.SaveChangesAsync(ct);

        var response = new PhongResponse(
            entity.Id,
            entity.TangId,
            tang.ToaNhaId,
            tang.ToaNha?.MaToaNha,
            tang.ToaNha?.TenToaNha,
            tang.SoTang,
            entity.MaPhong,
            entity.LoaiPhong,
            entity.SucChua,
            entity.GiaThueThang,
            entity.TrangThai,
            entity.NgayTao,
            entity.NgayCapNhat);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<PhongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PhongResponse>> Update(Guid id, [FromBody] UpdatePhongRequest request, CancellationToken ct)
    {
        var entity = await _db.Phongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{id}'.");

        var maPhong = request.MaPhong.Trim();
        var loaiPhong = request.LoaiPhong.Trim();
        var trangThai = request.TrangThai.Trim();

        ValidateRoomFields(maPhong, loaiPhong, request.SucChua, request.GiaThueThang, trangThai);

        var tang = await _db.Tangs
            .AsNoTracking()
            .Include(x => x.ToaNha)
            .FirstOrDefaultAsync(x => x.Id == request.TangId, ct);
        if (tang is null)
            throw new KeyNotFoundException($"Không tìm thấy tầng có id '{request.TangId}'.");

        var duplicated = await _db.Phongs
            .AnyAsync(x => x.Id != id && x.TangId == request.TangId && x.MaPhong.ToLower() == maPhong.ToLower(), ct);
        if (duplicated)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Dữ liệu bị trùng",
                $"Mã phòng '{maPhong}' đã tồn tại ở tầng {tang.SoTang}.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        entity.TangId = request.TangId;
        entity.MaPhong = maPhong;
        entity.LoaiPhong = loaiPhong;
        entity.SucChua = request.SucChua;
        entity.GiaThueThang = request.GiaThueThang;
        entity.TrangThai = trangThai;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(new PhongResponse(
            entity.Id,
            entity.TangId,
            tang.ToaNhaId,
            tang.ToaNha?.MaToaNha,
            tang.ToaNha?.TenToaNha,
            tang.SoTang,
            entity.MaPhong,
            entity.LoaiPhong,
            entity.SucChua,
            entity.GiaThueThang,
            entity.TrangThai,
            entity.NgayTao,
            entity.NgayCapNhat));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.Phongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{id}'.");

        var hasActiveOccupancy = await _db.PhanBoOs.AnyAsync(
            p => p.TrangThai == FacilityConstants.ActiveOccupancyStatus
                 && p.Giuong != null
                 && p.Giuong.PhongId == id,
            ct);

        if (hasActiveOccupancy)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa phòng",
                "Phòng đang có sinh viên phân bổ ở hoạt động.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        var hasBeds = await _db.Giuongs.AnyAsync(g => g.PhongId == id, ct);
        if (hasBeds)
            return Conflict(new ApiErrorResponse(
                StatusCodes.Status409Conflict,
                "Không thể xóa phòng",
                "Vui lòng xóa hết giường thuộc phòng trước khi xóa phòng.",
                HttpContext.TraceIdentifier,
                DateTimeOffset.UtcNow));

        _db.Phongs.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private static void ValidateRoomFields(
        string maPhong,
        string loaiPhong,
        int sucChua,
        decimal giaThueThang,
        string trangThai)
    {
        if (string.IsNullOrWhiteSpace(maPhong))
            throw new ArgumentException("Mã phòng không được để trống.");

        if (!FacilityConstants.AllowedRoomTypes.Contains(loaiPhong))
            throw new ArgumentException($"Loại phòng phải là một trong: {string.Join(", ", FacilityConstants.AllowedRoomTypes)}.");

        if (sucChua <= 0 || !FacilityConstants.AllowedRoomCapacities.Contains(sucChua))
            throw new ArgumentException($"Sức chứa phải lớn hơn 0 và thuộc: {string.Join(", ", FacilityConstants.AllowedRoomCapacities)}.");

        if (giaThueThang < 0)
            throw new ArgumentException("Giá thuê tháng phải lớn hơn hoặc bằng 0.");

        if (!FacilityConstants.AllowedRoomStatuses.Contains(trangThai))
            throw new ArgumentException($"Trạng thái phòng phải là một trong: {string.Join(", ", FacilityConstants.AllowedRoomStatuses)}.");
    }
}
