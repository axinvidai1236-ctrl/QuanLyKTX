using System.Text.RegularExpressions;
using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.ChiSoDienNuoc;
using EduHub.Application.DTOs.Common;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/chi-so-dien-nuoc")]
[Authorize(Roles = AppRoles.QuanLy)]
[Produces("application/json")]
public sealed partial class ChiSoDienNuocController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public ChiSoDienNuocController(IEduHubDbContext db)
    {
        _db = db;
    }

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex KyFormatRegex();

    /// <summary>Danh sách chỉ số điện nước (lọc theo phòng, kỳ YYYY-MM).</summary>
    [HttpGet]
    [ProducesResponseType<List<ChiSoDienNuocDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ChiSoDienNuocDetailDto>>> GetAll(
        [FromQuery] Guid? phongId,
        [FromQuery] string? kyTinhTien,
        CancellationToken ct)
    {
        var query = _db.ChiSoDienNuocs
            .AsNoTracking()
            .Include(x => x.Phong).ThenInclude(p => p!.Tang).ThenInclude(t => t!.ToaNha)
            .Include(x => x.NguoiGhi)
            .AsQueryable();

        if (phongId.HasValue)
        {
            query = query.Where(x => x.PhongId == phongId.Value);
        }

        if (!string.IsNullOrWhiteSpace(kyTinhTien))
        {
            var ky = kyTinhTien.Trim();
            if (!KyFormatRegex().IsMatch(ky))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Kỳ tính tiền không hợp lệ",
                    "Kỳ tính tiền phải có định dạng YYYY-MM."));
            }

            query = query.Where(x => x.KyTinhTien == ky);
        }

        var items = await query
            .OrderByDescending(x => x.KyTinhTien)
            .ThenBy(x => x.Phong != null ? x.Phong.MaPhong : string.Empty)
            .ToListAsync(ct);

        return Ok(items.Select(MapToDto).ToList());
    }

    /// <summary>Xem chi tiết một bản ghi chỉ số điện nước.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ChiSoDienNuocDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ChiSoDienNuocDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .Include(x => x.Phong).ThenInclude(p => p!.Tang).ThenInclude(t => t!.ToaNha)
            .Include(x => x.NguoiGhi)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy chỉ số điện nước",
                $"Không tìm thấy bản ghi chỉ số với Id '{id}'."));
        }

        return Ok(MapToDto(entity));
    }

    /// <summary>Gợi ý chỉ số điện/nước cũ tự động từ kỳ gần nhất trước đó và đơn giá hiện hành.</summary>
    [HttpGet("goi-y-chi-so-cu")]
    [ProducesResponseType<GoiYChiSoCuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GoiYChiSoCuDto>> SuggestPreviousReading(
        [FromQuery] Guid phongId,
        [FromQuery] string kyTinhTien,
        CancellationToken ct)
    {
        var ky = kyTinhTien?.Trim() ?? string.Empty;
        if (!KyFormatRegex().IsMatch(ky))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Kỳ tính tiền không hợp lệ",
                "Kỳ tính tiền phải có định dạng YYYY-MM."));
        }

        var room = await _db.Phongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == phongId, ct);

        if (room is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy phòng",
                $"Không tìm thấy phòng với Id '{phongId}'."));
        }

        var config = await _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .FirstOrDefaultAsync(ct);

        if (config is null)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Thiếu cấu hình hệ thống",
                "Chưa có bản ghi cau_hinh_he_thong để lấy đơn giá điện/nước."));
        }

        var prev = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .Where(x => x.PhongId == phongId && string.Compare(x.KyTinhTien, ky) < 0)
            .OrderByDescending(x => x.KyTinhTien)
            .FirstOrDefaultAsync(ct);

        return Ok(new GoiYChiSoCuDto(
            PhongId: room.Id,
            MaPhong: room.MaPhong,
            KyTinhTien: ky,
            KyTruoc: prev?.KyTinhTien,
            ChiSoDienCuGoiY: prev?.ChiSoDienMoi ?? 0,
            ChiSoNuocCuGoiY: prev?.ChiSoNuocMoi ?? 0,
            DonGiaDienHienTai: config.DonGiaDien,
            DonGiaNuocHienTai: config.DonGiaNuoc));
    }

    /// <summary>Nhập chỉ số điện/nước theo phòng và kỳ (YYYY-MM). Tự lấy chỉ số cũ (nếu có kỳ trước) và đơn giá từ cấu hình hệ thống.</summary>
    [HttpPost]
    [ProducesResponseType<ChiSoDienNuocDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ChiSoDienNuocDetailDto>> Create(
        [FromBody] CreateChiSoDienNuocRequest request,
        CancellationToken ct)
    {
        var currentUserId = User.GetUserId();
        if (!currentUserId.HasValue)
        {
            return Unauthorized(CreateError(
                StatusCodes.Status401Unauthorized,
                "Chưa xác thực",
                "Token không chứa định danh người ghi nhận hợp lệ."));
        }

        var ky = request.KyTinhTien.Trim();
        if (!KyFormatRegex().IsMatch(ky))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Kỳ tính tiền không hợp lệ",
                "Kỳ tính tiền phải có định dạng YYYY-MM."));
        }

        var room = await _db.Phongs
            .AsNoTracking()
            .Include(x => x.Tang).ThenInclude(t => t!.ToaNha)
            .FirstOrDefaultAsync(x => x.Id == request.PhongId, ct);

        if (room is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy phòng",
                $"Không tìm thấy phòng với Id '{request.PhongId}'."));
        }

        var duplicateExists = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .AnyAsync(x => x.PhongId == request.PhongId && x.KyTinhTien == ky, ct);

        if (duplicateExists)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Trùng kỳ và phòng",
                $"Phòng '{room.MaPhong}' đã được nhập chỉ số điện nước cho kỳ '{ky}'."));
        }

        var config = await _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .FirstOrDefaultAsync(ct);

        if (config is null)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Thiếu cấu hình hệ thống",
                "Chưa có cấu hình hệ thống (đơn giá điện/nước). Vui lòng thiết lập trước."));
        }

        var prev = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .Where(x => x.PhongId == request.PhongId && string.Compare(x.KyTinhTien, ky) < 0)
            .OrderByDescending(x => x.KyTinhTien)
            .FirstOrDefaultAsync(ct);

        var dienCu = prev?.ChiSoDienMoi ?? request.ChiSoDienCu ?? 0;
        var nuocCu = prev?.ChiSoNuocMoi ?? request.ChiSoNuocCu ?? 0;

        if (request.ChiSoDienMoi < dienCu)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Chỉ số điện không hợp lệ",
                $"Chỉ số điện mới ({request.ChiSoDienMoi}) phải lớn hơn hoặc bằng chỉ số điện cũ ({dienCu})."));
        }

        if (request.ChiSoNuocMoi < nuocCu)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Chỉ số nước không hợp lệ",
                $"Chỉ số nước mới ({request.ChiSoNuocMoi}) phải lớn hơn hoặc bằng chỉ số nước cũ ({nuocCu})."));
        }

        var entity = new ChiSoDienNuoc
        {
            PhongId = room.Id,
            KyTinhTien = ky,
            ChiSoDienCu = dienCu,
            ChiSoDienMoi = request.ChiSoDienMoi,
            SoDienTieuThu = request.ChiSoDienMoi - dienCu,
            DonGiaDien = config.DonGiaDien,
            ChiSoNuocCu = nuocCu,
            ChiSoNuocMoi = request.ChiSoNuocMoi,
            SoNuocTieuThu = request.ChiSoNuocMoi - nuocCu,
            DonGiaNuoc = config.DonGiaNuoc,
            NguoiGhiId = currentUserId.Value,
            NgayTao = DateTimeOffset.UtcNow
        };

        _db.ChiSoDienNuocs.Add(entity);
        await _db.SaveChangesAsync(ct);

        var recorder = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == currentUserId.Value, ct);

        entity.Phong = room;
        entity.NguoiGhi = recorder;

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, MapToDto(entity));
    }

    /// <summary>Cập nhật chỉ số điện/nước (chỉ cho phép khi chưa gắn vào hóa đơn nào).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ChiSoDienNuocDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ChiSoDienNuocDetailDto>> Update(
        Guid id,
        [FromBody] UpdateChiSoDienNuocRequest request,
        CancellationToken ct)
    {
        var entity = await _db.ChiSoDienNuocs
            .Include(x => x.Phong).ThenInclude(p => p!.Tang).ThenInclude(t => t!.ToaNha)
            .Include(x => x.NguoiGhi)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy chỉ số điện nước",
                $"Không tìm thấy bản ghi chỉ số với Id '{id}'."));
        }

        var usedInInvoice = await _db.HoaDons
            .AsNoTracking()
            .AnyAsync(x => x.ChiSoDienNuocId == id && x.TrangThai != "Đã hủy", ct);

        if (usedInInvoice)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Không thể cập nhật chỉ số",
                "Chỉ số điện nước này đã được gắn vào hóa đơn đang hiệu lực nên không thể chỉnh sửa."));
        }

        var prev = await _db.ChiSoDienNuocs
            .AsNoTracking()
            .Where(x => x.PhongId == entity.PhongId && string.Compare(x.KyTinhTien, entity.KyTinhTien) < 0)
            .OrderByDescending(x => x.KyTinhTien)
            .FirstOrDefaultAsync(ct);

        var dienCu = prev?.ChiSoDienMoi ?? request.ChiSoDienCu ?? entity.ChiSoDienCu;
        var nuocCu = prev?.ChiSoNuocMoi ?? request.ChiSoNuocCu ?? entity.ChiSoNuocCu;

        if (request.ChiSoDienMoi < dienCu)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Chỉ số điện không hợp lệ",
                $"Chỉ số điện mới ({request.ChiSoDienMoi}) phải lớn hơn hoặc bằng chỉ số điện cũ ({dienCu})."));
        }

        if (request.ChiSoNuocMoi < nuocCu)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Chỉ số nước không hợp lệ",
                $"Chỉ số nước mới ({request.ChiSoNuocMoi}) phải lớn hơn hoặc bằng chỉ số nước cũ ({nuocCu})."));
        }

        entity.ChiSoDienCu = dienCu;
        entity.ChiSoDienMoi = request.ChiSoDienMoi;
        entity.SoDienTieuThu = request.ChiSoDienMoi - dienCu;
        entity.ChiSoNuocCu = nuocCu;
        entity.ChiSoNuocMoi = request.ChiSoNuocMoi;
        entity.SoNuocTieuThu = request.ChiSoNuocMoi - nuocCu;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);

        return Ok(MapToDto(entity));
    }

    /// <summary>Xóa bản ghi chỉ số điện nước (chỉ Quản trị viên; không xóa được nếu đã gắn vào hóa đơn).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanTriVien)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.ChiSoDienNuocs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy chỉ số điện nước",
                $"Không tìm thấy bản ghi chỉ số với Id '{id}'."));
        }

        var usedInInvoice = await _db.HoaDons
            .AsNoTracking()
            .AnyAsync(x => x.ChiSoDienNuocId == id, ct);

        if (usedInInvoice)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Không thể xóa chỉ số",
                "Chỉ số điện nước này đã được tham chiếu bởi hóa đơn."));
        }

        _db.ChiSoDienNuocs.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private static ChiSoDienNuocDetailDto MapToDto(ChiSoDienNuoc x)
    {
        var tienDien = Math.Round(x.SoDienTieuThu * x.DonGiaDien, 2, MidpointRounding.AwayFromZero);
        var tienNuoc = Math.Round(x.SoNuocTieuThu * x.DonGiaNuoc, 2, MidpointRounding.AwayFromZero);

        return new ChiSoDienNuocDetailDto(
            x.Id,
            x.PhongId,
            x.Phong?.MaPhong ?? string.Empty,
            x.Phong?.Tang?.ToaNha?.TenToaNha,
            x.Phong?.Tang?.SoTang,
            x.KyTinhTien,
            x.ChiSoDienCu,
            x.ChiSoDienMoi,
            x.SoDienTieuThu,
            x.DonGiaDien,
            tienDien,
            x.ChiSoNuocCu,
            x.ChiSoNuocMoi,
            x.SoNuocTieuThu,
            x.DonGiaNuoc,
            tienNuoc,
            tienDien + tienNuoc,
            x.NguoiGhiId,
            x.NguoiGhi?.HoTen,
            x.NgayTao,
            x.NgayCapNhat);
    }

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
