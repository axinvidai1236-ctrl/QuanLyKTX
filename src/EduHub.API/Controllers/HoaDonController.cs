using System.Text.RegularExpressions;
using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.HoaDon;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/hoa-don")]
[Authorize]
[Produces("application/json")]
public sealed partial class HoaDonController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public HoaDonController(IEduHubDbContext db)
    {
        _db = db;
    }

    [GeneratedRegex(@"^\d{4}-(0[1-9]|1[0-2])$")]
    private static partial Regex KyFormatRegex();

    /// <summary>Sinh viên xem danh sách hóa đơn của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<List<HoaDonDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<HoaDonDetailDto>>> GetMyInvoices(
        [FromQuery] string? kyHoaDon,
        [FromQuery] string? trangThai,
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

        return await QueryInvoicesAsync(userId.Value, kyHoaDon, trangThai, null, ct);
    }

    /// <summary>Danh sách hóa đơn (lọc theo sinh viên, kỳ YYYY-MM, trạng thái, từ khóa).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<HoaDonDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<HoaDonDetailDto>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] string? kyHoaDon,
        [FromQuery] string? trangThai,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        return await QueryInvoicesAsync(sinhVienId, kyHoaDon, trangThai, search, ct);
    }

    /// <summary>Xem chi tiết một hóa đơn (Sinh viên chỉ xem được hóa đơn của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<HoaDonDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HoaDonDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var invoice = await _db.HoaDons
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.HopDong)
            .Include(x => x.ChiSoDienNuoc).ThenInclude(c => c!.Phong)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (invoice is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hóa đơn",
                $"Không tìm thấy hóa đơn với Id '{id}'."));
        }

        if (!User.IsManager() && invoice.SinhVienId != User.GetUserId())
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem hóa đơn của chính mình."));
        }

        return Ok(MapToDto(invoice, null));
    }

    /// <summary>Tạo hóa đơn theo sinh viên và kỳ (YYYY-MM). Tự tính tiền phòng + điện + nước + phí dịch vụ, TongTien và hạn thanh toán theo cấu hình.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<HoaDonDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HoaDonDetailDto>> Create(
        [FromBody] CreateHoaDonRequest request,
        CancellationToken ct)
    {
        var ky = request.KyHoaDon.Trim();
        if (!KyFormatRegex().IsMatch(ky))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Kỳ hóa đơn không hợp lệ",
                "Kỳ hóa đơn phải có định dạng YYYY-MM."));
        }

        var student = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == request.SinhVienId, ct);

        if (student is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy sinh viên",
                $"Không tìm thấy tài khoản sinh viên với Id '{request.SinhVienId}'."));
        }

        if (student.VaiTro != AppRoles.SinhVien)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Vai trò không hợp lệ",
                "Chỉ có thể tạo hóa đơn cho tài khoản có vai trò 'Sinh viên'."));
        }

        var duplicateInvoice = await _db.HoaDons
            .AsNoTracking()
            .AnyAsync(x =>
                x.SinhVienId == request.SinhVienId &&
                x.KyHoaDon == ky &&
                x.TrangThai != HoaDonTrangThai.DaHuy, ct);

        if (duplicateInvoice)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Hóa đơn đã tồn tại",
                $"Sinh viên '{student.HoTen}' đã có hóa đơn hiệu lực trong kỳ '{ky}'."));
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
                "Chưa có cấu hình hệ thống để lấy phí dịch vụ và số ngày hạn thanh toán."));
        }

        // Tìm hợp đồng (theo request hoặc hợp đồng hiệu lực mới nhất của sinh viên)
        HopDong? contract = null;
        if (request.HopDongId.HasValue)
        {
            contract = await _db.HopDongs
                .AsNoTracking()
                .Include(x => x.PhanBoO).ThenInclude(p => p!.Giuong)
                .FirstOrDefaultAsync(x => x.Id == request.HopDongId.Value, ct);

            if (contract is null)
            {
                return NotFound(CreateError(
                    StatusCodes.Status404NotFound,
                    "Không tìm thấy hợp đồng",
                    $"Không tìm thấy hợp đồng với Id '{request.HopDongId.Value}'."));
            }

            if (contract.SinhVienId != student.Id)
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Hợp đồng không khớp sinh viên",
                    "Hợp đồng được chọn không thuộc về sinh viên này."));
            }
        }
        else
        {
            contract = await _db.HopDongs
                .AsNoTracking()
                .Include(x => x.PhanBoO).ThenInclude(p => p!.Giuong)
                .Where(x => x.SinhVienId == student.Id && x.TrangThai == "Hiệu lực")
                .OrderByDescending(x => x.NgayBatDau)
                .FirstOrDefaultAsync(ct);
        }

        var phongIdFromContract = contract?.PhanBoO?.Giuong?.PhongId;

        // Tìm chỉ số điện nước (theo request hoặc tự động theo phòng & kỳ)
        ChiSoDienNuoc? reading = null;
        if (request.ChiSoDienNuocId.HasValue)
        {
            reading = await _db.ChiSoDienNuocs
                .AsNoTracking()
                .Include(x => x.Phong)
                .FirstOrDefaultAsync(x => x.Id == request.ChiSoDienNuocId.Value, ct);

            if (reading is null)
            {
                return NotFound(CreateError(
                    StatusCodes.Status404NotFound,
                    "Không tìm thấy chỉ số điện nước",
                    $"Không tìm thấy bản ghi chỉ số với Id '{request.ChiSoDienNuocId.Value}'."));
            }
        }
        else if (phongIdFromContract.HasValue)
        {
            reading = await _db.ChiSoDienNuocs
                .AsNoTracking()
                .Include(x => x.Phong)
                .FirstOrDefaultAsync(x => x.PhongId == phongIdFromContract.Value && x.KyTinhTien == ky, ct);
        }

        // Tính tiền điện nước: chia đều theo số người thực tế ở trong phòng trong kỳ (PhanBoO hoạt động, giao đoạn kỳ).
        // Phân bổ theo cent để tổng tiền điện/nước của toàn bộ hóa đơn trong phòng luôn bằng tổng tiêu thụ × đơn giá.
        decimal tienDien = 0m;
        decimal tienNuoc = 0m;
        int? soNguoiChia = null;
        if (reading is not null)
        {
            var period = KyFormatRegex().IsMatch(reading.KyTinhTien) ? reading.KyTinhTien : ky;
            var kyStart = new DateOnly(int.Parse(period[..4]), int.Parse(period[5..7]), 1);
            var kyEnd = kyStart.AddMonths(1).AddDays(-1);

            var activeOccupantIds = await _db.PhanBoOs
                .AsNoTracking()
                .Where(x =>
                    x.TrangThai == "Đang ở" &&
                    x.Giuong != null &&
                    x.Giuong.PhongId == reading.PhongId &&
                    x.NgayBatDau <= kyEnd &&
                    (x.NgayKetThuc == null || x.NgayKetThuc >= kyStart))
                .Select(x => x.SinhVienId)
                .Distinct()
                .ToListAsync(ct);

            var roomInvoices = await _db.HoaDons
                .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
                .Include(x => x.HopDong)
                .Include(x => x.ChiSoDienNuoc).ThenInclude(c => c!.Phong)
                .Where(x =>
                    x.TrangThai != HoaDonTrangThai.DaHuy &&
                    x.KyHoaDon == period &&
                    x.ChiSoDienNuocId == reading.Id)
                .ToListAsync(ct);

            // Chỉ chia cho những người thực tế có hóa đơn trong kỳ (đã có hoặc vừa tạo) để
            // tổng tiền điện/nước của các hóa đơn trong phòng luôn khớp tổng tiêu thụ × đơn giá.
            var invoicedStudentIds = roomInvoices
                .Select(x => x.SinhVienId)
                .Append(student.Id)
                .Distinct()
                .ToList();

            var splitStudentIds = activeOccupantIds
                .Where(id => invoicedStudentIds.Contains(id))
                .Concat(invoicedStudentIds)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            soNguoiChia = Math.Max(1, splitStudentIds.Count);

            var rawDienCents = ToCents(reading.SoDienTieuThu * reading.DonGiaDien);
            var rawNuocCents = ToCents(reading.SoNuocTieuThu * reading.DonGiaNuoc);
            var shares = SplitUtilityCents(splitStudentIds, rawDienCents, rawNuocCents);

            var now = DateTimeOffset.UtcNow;
            foreach (var existing in roomInvoices)
            {
                if (shares.TryGetValue(existing.SinhVienId, out var share))
                {
                    existing.TienDien = FromCents(share.DienCents);
                    existing.TienNuoc = FromCents(share.NuocCents);
                    existing.TongTien = existing.TienPhong + existing.TienDien + existing.TienNuoc + existing.PhiDichVu;
                    existing.NgayCapNhat = now;
                }
            }

            var myShare = shares[student.Id];
            tienDien = FromCents(myShare.DienCents);
            tienNuoc = FromCents(myShare.NuocCents);
        }

        var tienPhong = Math.Round(request.TienPhong ?? contract?.TienPhongThang ?? 0m, 2, MidpointRounding.AwayFromZero);
        var phiDichVu = Math.Round(request.PhiDichVu ?? config.PhiDichVuMoiSv, 2, MidpointRounding.AwayFromZero);
        var tongTien = tienPhong + tienDien + tienNuoc + phiDichVu;

        var defaultDueDays = config.SoNgayHanHoaDon > 0 ? config.SoNgayHanHoaDon : 7;
        var hanThanhToan = request.HanThanhToan ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(defaultDueDays));

        var invoice = new HoaDon
        {
            SinhVienId = student.Id,
            HopDongId = contract?.Id,
            ChiSoDienNuocId = reading?.Id,
            KyHoaDon = ky,
            TienPhong = tienPhong,
            TienDien = tienDien,
            TienNuoc = tienNuoc,
            PhiDichVu = phiDichVu,
            TongTien = tongTien,
            HanThanhToan = hanThanhToan,
            TrangThai = HoaDonTrangThai.ChuaThanhToan,
            NgayTao = DateTimeOffset.UtcNow
        };

        _db.HoaDons.Add(invoice);
        await _db.SaveChangesAsync(ct);

        invoice.SinhVien = student;
        invoice.HopDong = contract;
        invoice.ChiSoDienNuoc = reading;

        return CreatedAtAction(nameof(GetById), new { id = invoice.Id }, MapToDto(invoice, soNguoiChia));
    }

    /// <summary>Cập nhật trạng thái hóa đơn.</summary>
    [HttpPatch("{id:guid}/trang-thai")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<HoaDonDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HoaDonDetailDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateTrangThaiHoaDonRequest request,
        CancellationToken ct)
    {
        if (!HoaDonTrangThai.TryNormalize(request.TrangThai, out var normalizedStatus))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Trạng thái không hợp lệ",
                $"Trạng thái hóa đơn phải thuộc danh sách: {string.Join(", ", HoaDonTrangThai.All)}."));
        }

        var invoice = await _db.HoaDons
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.HopDong)
            .Include(x => x.ChiSoDienNuoc).ThenInclude(c => c!.Phong)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (invoice is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hóa đơn",
                $"Không tìm thấy hóa đơn với Id '{id}'."));
        }

        invoice.TrangThai = normalizedStatus;
        invoice.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(MapToDto(invoice, null));
    }

    /// <summary>Xóa hóa đơn (chỉ Quản trị viên; không xóa được nếu đã phát sinh giao dịch thanh toán).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanTriVien)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var invoice = await _db.HoaDons.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (invoice is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hóa đơn",
                $"Không tìm thấy hóa đơn với Id '{id}'."));
        }

        var hasPayments = await _db.ThanhToans
            .AsNoTracking()
            .AnyAsync(x => x.HoaDonId == id, ct);

        if (hasPayments)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Không thể xóa hóa đơn",
                "Hóa đơn đã có giao dịch thanh toán. Hãy chuyển trạng thái sang 'Đã hủy' nếu cần."));
        }

        _db.HoaDons.Remove(invoice);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private async Task<ActionResult<List<HoaDonDetailDto>>> QueryInvoicesAsync(
        Guid? sinhVienId,
        string? kyHoaDon,
        string? trangThai,
        string? search,
        CancellationToken ct)
    {
        var query = _db.HoaDons
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.HopDong)
            .Include(x => x.ChiSoDienNuoc).ThenInclude(c => c!.Phong)
            .AsQueryable();

        if (sinhVienId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == sinhVienId.Value);
        }

        if (!string.IsNullOrWhiteSpace(kyHoaDon))
        {
            var ky = kyHoaDon.Trim();
            if (!KyFormatRegex().IsMatch(ky))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Kỳ hóa đơn không hợp lệ",
                    "Kỳ hóa đơn phải có định dạng YYYY-MM."));
            }

            query = query.Where(x => x.KyHoaDon == ky);
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            if (!HoaDonTrangThai.TryNormalize(trangThai, out var normalizedStatus))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Trạng thái không hợp lệ",
                    $"Trạng thái hóa đơn phải thuộc danh sách: {string.Join(", ", HoaDonTrangThai.All)}."));
            }

            query = query.Where(x => x.TrangThai == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.SinhVien != null && (
                    x.SinhVien.HoTen.ToLower().Contains(term) ||
                    x.SinhVien.Email.ToLower().Contains(term) ||
                    (x.SinhVien.HoSoSinhVien != null && x.SinhVien.HoSoSinhVien.MaSinhVien.ToLower().Contains(term))));
        }

        var items = await query
            .OrderByDescending(x => x.KyHoaDon)
            .ThenByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Ok(items.Select(x => MapToDto(x, null)).ToList());
    }

    private static HoaDonDetailDto MapToDto(HoaDon x, int? soNguoiChia) => new(
        x.Id,
        x.SinhVienId,
        x.SinhVien?.Email ?? string.Empty,
        x.SinhVien?.HoTen ?? string.Empty,
        x.SinhVien?.HoSoSinhVien?.MaSinhVien,
        x.HopDongId,
        x.HopDong?.SoHopDong,
        x.ChiSoDienNuocId,
        x.ChiSoDienNuoc?.Phong?.MaPhong,
        x.KyHoaDon,
        x.TienPhong,
        x.TienDien,
        x.TienNuoc,
        x.PhiDichVu,
        x.TongTien,
        x.HanThanhToan,
        x.TrangThai,
        soNguoiChia,
        x.NgayTao,
        x.NgayCapNhat);

    private static long ToCents(decimal amount) =>
        (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    private static decimal FromCents(long cents) => cents / 100m;

    private static Dictionary<Guid, (long DienCents, long NuocCents)> SplitUtilityCents(
        IReadOnlyList<Guid> studentIds, long rawDienCents, long rawNuocCents)
    {
        var result = new Dictionary<Guid, (long DienCents, long NuocCents)>();
        var n = studentIds.Count;
        if (n == 0)
        {
            return result;
        }

        var baseDien = rawDienCents / n;
        var remDien = rawDienCents % n;
        var baseNuoc = rawNuocCents / n;
        var remNuoc = rawNuocCents % n;

        for (var i = 0; i < n; i++)
        {
            result[studentIds[i]] = (
                baseDien + (i < remDien ? 1 : 0),
                baseNuoc + (i < remNuoc ? 1 : 0));
        }

        return result;
    }

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
