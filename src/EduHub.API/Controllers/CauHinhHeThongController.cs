using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.SystemConfig;
using EduHub.Domain.Entities;
using EduHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/cau-hinh-he-thong")]
[Produces("application/json")]
public class CauHinhHeThongController : ControllerBase
{
    private readonly EduHubDbContext _db;

    public CauHinhHeThongController(EduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Lấy cấu hình hệ thống hiện hành (bản ghi mới nhất).
    /// </summary>
    [HttpGet]
    [ProducesResponseType<CauHinhHeThongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CauHinhHeThongResponse>> GetCurrent(CancellationToken ct)
    {
        var item = await _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .FirstOrDefaultAsync(ct);

        if (item is null)
            throw new KeyNotFoundException("Chưa có cấu hình hệ thống trong cơ sở dữ liệu.");

        return Ok(MapToResponse(item));
    }

    /// <summary>
    /// Lấy cấu hình hệ thống theo Id.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<CauHinhHeThongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CauHinhHeThongResponse>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _db.CauHinhHeThongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (item is null)
            throw new KeyNotFoundException($"Không tìm thấy cấu hình hệ thống có id '{id}'.");

        return Ok(MapToResponse(item));
    }

    /// <summary>
    /// Cập nhật cấu hình hệ thống hiện hành (bản ghi mới nhất).
    /// </summary>
    [HttpPut]
    [ProducesResponseType<CauHinhHeThongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CauHinhHeThongResponse>> UpdateCurrent(
        [FromBody] UpdateCauHinhHeThongRequest request,
        CancellationToken ct)
    {
        ValidateRequest(request);

        var entity = await _db.CauHinhHeThongs
            .OrderByDescending(x => x.NgayTao)
            .FirstOrDefaultAsync(ct);

        if (entity is null)
            throw new KeyNotFoundException("Chưa có cấu hình hệ thống để cập nhật.");

        ApplyChanges(entity, request);
        await _db.SaveChangesAsync(ct);

        return Ok(MapToResponse(entity));
    }

    /// <summary>
    /// Cập nhật cấu hình hệ thống theo Id.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<CauHinhHeThongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CauHinhHeThongResponse>> UpdateById(
        Guid id,
        [FromBody] UpdateCauHinhHeThongRequest request,
        CancellationToken ct)
    {
        ValidateRequest(request);

        var entity = await _db.CauHinhHeThongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy cấu hình hệ thống có id '{id}'.");

        ApplyChanges(entity, request);
        await _db.SaveChangesAsync(ct);

        return Ok(MapToResponse(entity));
    }

    private static void ValidateRequest(UpdateCauHinhHeThongRequest request)
    {
        if (request.DonGiaDien < 0)
            throw new ArgumentException("Đơn giá điện phải >= 0.");
        if (request.DonGiaNuoc < 0)
            throw new ArgumentException("Đơn giá nước phải >= 0.");
        if (request.PhiDichVuMoiSv < 0)
            throw new ArgumentException("Phí dịch vụ mỗi sinh viên phải >= 0.");
        if (request.SoThangDatCoc < 0)
            throw new ArgumentException("Số tháng đặt cọc phải >= 0.");
        if (request.SoThangHopDong < 0)
            throw new ArgumentException("Số tháng hợp đồng phải >= 0.");
        if (request.SoNgayHanHoaDon < 0)
            throw new ArgumentException("Số ngày hạn hóa đơn phải >= 0.");
    }

    private static void ApplyChanges(CauHinhHeThong entity, UpdateCauHinhHeThongRequest request)
    {
        entity.DonGiaDien = request.DonGiaDien;
        entity.DonGiaNuoc = request.DonGiaNuoc;
        entity.PhiDichVuMoiSv = request.PhiDichVuMoiSv;
        entity.SoThangDatCoc = request.SoThangDatCoc;
        entity.SoThangHopDong = request.SoThangHopDong;
        entity.SoNgayHanHoaDon = request.SoNgayHanHoaDon;
        entity.TenNganHang = NormalizeOptional(request.TenNganHang);
        entity.SoTaiKhoan = NormalizeOptional(request.SoTaiKhoan);
        entity.TenChuTaiKhoan = NormalizeOptional(request.TenChuTaiKhoan);
        entity.SoDienThoaiHoTro = NormalizeOptional(request.SoDienThoaiHoTro);
        entity.NgayCapNhat = DateTimeOffset.UtcNow;
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static CauHinhHeThongResponse MapToResponse(CauHinhHeThong x)
        => new(
            x.Id,
            x.DonGiaDien,
            x.DonGiaNuoc,
            x.PhiDichVuMoiSv,
            x.SoThangDatCoc,
            x.SoThangHopDong,
            x.SoNgayHanHoaDon,
            x.TenNganHang,
            x.SoTaiKhoan,
            x.TenChuTaiKhoan,
            x.SoDienThoaiHoTro,
            x.NgayTao,
            x.NgayCapNhat);
}
