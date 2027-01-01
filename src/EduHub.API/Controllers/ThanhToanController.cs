using System.Globalization;
using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.ThanhToan;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/thanh-toan")]
[Authorize]
[Produces("application/json")]
public sealed class ThanhToanController : ControllerBase
{
    private const string HoaDonDaThanhToan = "Đã thanh toán";
    private const string HoaDonDaHuy = "Đã hủy";
    private const string PhuongThucMacDinh = "Chuyển khoản";

    private readonly IEduHubDbContext _db;

    public ThanhToanController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên xem giao dịch thanh toán của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<List<ThanhToanDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ThanhToanDetailDto>>> GetMyPayments(
        [FromQuery] Guid? hoaDonId,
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

        return await QueryPaymentsAsync(userId.Value, null, hoaDonId, trangThai, ct);
    }

    /// <summary>Danh sách giao dịch thanh toán (Nhân viên/Quản trị viên).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<ThanhToanDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<ThanhToanDetailDto>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] Guid? hoaDonId,
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        return await QueryPaymentsAsync(sinhVienId, hoaDonId, null, trangThai, ct);
    }

    /// <summary>Xem chi tiết giao dịch (Sinh viên chỉ xem được giao dịch của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<ThanhToanDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThanhToanDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var payment = await LoadPaymentAsync(id, ct);
        if (payment is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy giao dịch thanh toán",
                $"Không tìm thấy giao dịch với Id '{id}'."));
        }

        if (!User.IsManager() && payment.HoaDon?.SinhVienId != User.GetUserId())
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem giao dịch thanh toán của chính mình."));
        }

        return Ok(MapToDto(payment, await GetConfigAsync(ct)));
    }

    /// <summary>Sinh viên tạo giao dịch thanh toán cho hóa đơn của chính mình, kèm URL mã QR VietQR.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<ThanhToanDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ThanhToanDetailDto>> Create(
        [FromBody] CreateThanhToanRequest request,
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

        var invoice = await _db.HoaDons
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == request.HoaDonId, ct);

        if (invoice is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy hóa đơn",
                $"Không tìm thấy hóa đơn với Id '{request.HoaDonId}'."));
        }

        if (invoice.SinhVienId != userId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể tạo giao dịch thanh toán cho hóa đơn của chính mình."));
        }

        if (invoice.TrangThai == HoaDonDaThanhToan || invoice.TrangThai == HoaDonDaHuy)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Hóa đơn không thể thanh toán",
                $"Hóa đơn đang ở trạng thái '{invoice.TrangThai}'."));
        }

        var pendingExists = await _db.ThanhToans
            .AsNoTracking()
            .AnyAsync(x => x.HoaDonId == invoice.Id && x.TrangThai == ThanhToanTrangThai.ChoXacNhan, ct);

        if (pendingExists)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Đã có giao dịch chờ xác nhận",
                "Vui lòng đợi nhân viên xác nhận hoặc hủy giao dịch trước khi tạo mới."));
        }

        var daXacNhan = await _db.ThanhToans
            .AsNoTracking()
            .Where(x => x.HoaDonId == invoice.Id && x.TrangThai == ThanhToanTrangThai.DaXacNhan)
            .SumAsync(x => x.SoTien, ct);

        var remaining = invoice.TongTien - daXacNhan;
        if (remaining <= 0m)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Hóa đơn đã được thanh toán đủ",
                "Không còn số tiền phải thanh toán."));
        }

        var soTien = request.SoTien ?? remaining;
        if (soTien > remaining)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Số tiền vượt quá hóa đơn",
                $"Số tiền còn phải thanh toán là {remaining:0.00}."));
        }

        var config = await GetConfigAsync(ct);
        if (config is null)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Thiếu cấu hình hệ thống",
                "Chưa có cấu hình tài khoản ngân hàng để sinh mã QR thanh toán."));
        }

        var now = DateTimeOffset.UtcNow;
        var payment = new ThanhToan
        {
            HoaDonId = invoice.Id,
            SoTien = soTien,
            PhuongThuc = string.IsNullOrWhiteSpace(request.PhuongThuc)
                ? PhuongThucMacDinh
                : request.PhuongThuc.Trim(),
            TrangThai = ThanhToanTrangThai.ChoXacNhan,
            MaGiaoDich = $"KTX-{now:yyyyMMddHHmmss}-{Guid.NewGuid():N}"[..32],
            GhiChu = request.GhiChu?.Trim(),
            NgayTao = now
        };

        _db.ThanhToans.Add(payment);
        await _db.SaveChangesAsync(ct);

        payment.HoaDon = invoice;
        payment.NguoiXacNhan = null;

        return CreatedAtAction(nameof(GetById), new { id = payment.Id }, MapToDto(payment, config));
    }

    /// <summary>Nhân viên/Quản trị viên xác nhận giao dịch; hóa đơn chuyển sang 'Đã thanh toán'.</summary>
    [HttpPatch("{id:guid}/xac-nhan")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<ThanhToanDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ThanhToanDetailDto>> Confirm(
        Guid id,
        [FromBody] XacNhanThanhToanRequest? request,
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

        var payment = await LoadPaymentAsync(id, ct);
        if (payment is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy giao dịch thanh toán",
                $"Không tìm thấy giao dịch với Id '{id}'."));
        }

        if (payment.TrangThai != ThanhToanTrangThai.ChoXacNhan)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Trạng thái không cho phép",
                $"Chỉ xác nhận được giao dịch ở trạng thái '{ThanhToanTrangThai.ChoXacNhan}'."));
        }

        var now = DateTimeOffset.UtcNow;
        payment.TrangThai = ThanhToanTrangThai.DaXacNhan;
        payment.NguoiXacNhanId = userId.Value;
        payment.ThoiGianThanhToan = now;
        payment.NgayCapNhat = now;
        if (!string.IsNullOrWhiteSpace(request?.GhiChu))
        {
            payment.GhiChu = request.GhiChu.Trim();
        }

        payment.HoaDon!.TrangThai = HoaDonDaThanhToan;
        payment.HoaDon.NgayCapNhat = now;

        await _db.SaveChangesAsync(ct);

        payment.NguoiXacNhan = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        return Ok(MapToDto(payment, await GetConfigAsync(ct)));
    }

    /// <summary>Nhân viên/Quản trị viên từ chối giao dịch, ghi rõ lý do và người xử lý.</summary>
    [HttpPatch("{id:guid}/tu-choi")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<ThanhToanDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ThanhToanDetailDto>> Reject(
        Guid id,
        [FromBody] TuChoiThanhToanRequest request,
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

        var payment = await LoadPaymentAsync(id, ct);
        if (payment is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy giao dịch thanh toán",
                $"Không tìm thấy giao dịch với Id '{id}'."));
        }

        if (payment.TrangThai != ThanhToanTrangThai.ChoXacNhan)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Trạng thái không cho phép",
                $"Chỉ từ chối được giao dịch ở trạng thái '{ThanhToanTrangThai.ChoXacNhan}'."));
        }

        var now = DateTimeOffset.UtcNow;
        payment.TrangThai = ThanhToanTrangThai.ThatBai;
        payment.NguoiXacNhanId = userId.Value;
        payment.ThoiGianThanhToan = now;
        payment.GhiChu = request.LyDoTuChoi.Trim();
        payment.NgayCapNhat = now;

        await _db.SaveChangesAsync(ct);

        payment.NguoiXacNhan = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        return Ok(MapToDto(payment, await GetConfigAsync(ct)));
    }

    private async Task<ActionResult<List<ThanhToanDetailDto>>> QueryPaymentsAsync(
        Guid? sinhVienId,
        Guid? hoaDonIdFilter,
        Guid? hoaDonIdForStudent,
        string? trangThai,
        CancellationToken ct)
    {
        var query = _db.ThanhToans
            .AsNoTracking()
            .Include(x => x.HoaDon).ThenInclude(h => h!.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.NguoiXacNhan)
            .AsQueryable();

        if (sinhVienId.HasValue)
        {
            query = query.Where(x => x.HoaDon != null && x.HoaDon.SinhVienId == sinhVienId.Value);
        }

        var hoaDonId = hoaDonIdFilter ?? hoaDonIdForStudent;
        if (hoaDonId.HasValue)
        {
            query = query.Where(x => x.HoaDonId == hoaDonId.Value);
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            if (!ThanhToanTrangThai.TryNormalize(trangThai, out var normalized))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Trạng thái không hợp lệ",
                    $"Trạng thái thanh toán phải thuộc danh sách: {string.Join(", ", ThanhToanTrangThai.All)}."));
            }

            query = query.Where(x => x.TrangThai == normalized);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        var config = await GetConfigAsync(ct);
        return Ok(items.Select(x => MapToDto(x, config)).ToList());
    }

    private Task<ThanhToan?> LoadPaymentAsync(Guid id, CancellationToken ct) =>
        _db.ThanhToans
            .Include(x => x.HoaDon).ThenInclude(h => h!.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.NguoiXacNhan)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    private Task<CauHinhHeThong?> GetConfigAsync(CancellationToken ct) =>
        _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .FirstOrDefaultAsync(ct);

    private static ThanhToanDetailDto MapToDto(ThanhToan x, CauHinhHeThong? config)
    {
        var invoice = x.HoaDon;
        var qrUrl = x.TrangThai == ThanhToanTrangThai.ChoXacNhan && config is not null
            ? BuildVietQrUrl(config, invoice?.KyHoaDon ?? string.Empty,
                invoice?.SinhVien?.HoSoSinhVien?.MaSinhVien, x.SoTien)
            : null;

        return new ThanhToanDetailDto(
            x.Id,
            x.HoaDonId,
            invoice?.KyHoaDon ?? string.Empty,
            invoice?.SinhVienId ?? Guid.Empty,
            invoice?.SinhVien?.HoSoSinhVien?.MaSinhVien,
            invoice?.SinhVien?.HoTen ?? string.Empty,
            x.SoTien,
            x.PhuongThuc,
            x.TrangThai,
            x.MaGiaoDich,
            x.GhiChu,
            qrUrl,
            x.ThoiGianThanhToan,
            x.NguoiXacNhanId,
            x.NguoiXacNhan?.HoTen,
            x.NgayTao,
            x.NgayCapNhat);
    }

    private static string BuildVietQrUrl(
        CauHinhHeThong config,
        string kyHoaDon,
        string? maSinhVien,
        decimal amount)
    {
        var bankCode = ResolveBankCode(config.TenNganHang);
        var accountNo = (config.SoTaiKhoan ?? string.Empty).Replace(" ", string.Empty);
        var accountName = string.IsNullOrWhiteSpace(config.TenChuTaiKhoan)
            ? "TRUNG TAM QUAN LY KY TUC XA"
            : config.TenChuTaiKhoan;
        var addInfo = $"KTX {kyHoaDon}" +
                      (string.IsNullOrWhiteSpace(maSinhVien) ? string.Empty : $" {maSinhVien}");
        var amountText = amount.ToString("0.00", CultureInfo.InvariantCulture);

        return $"https://img.vietqr.io/image/{bankCode}-{Uri.EscapeDataString(accountNo)}-compact2.png" +
               $"?amount={Uri.EscapeDataString(amountText)}" +
               $"&addInfo={Uri.EscapeDataString(addInfo)}" +
               $"&accountName={Uri.EscapeDataString(accountName)}";
    }

    private static string ResolveBankCode(string? bankName)
    {
        var name = (bankName ?? string.Empty).ToLowerInvariant();
        if (name.Contains("vietcombank") || name.Contains("vcb")) return "VCB";
        if (name.Contains("bidv")) return "BIDV";
        if (name.Contains("techcombank") || name.Contains("tcb")) return "TCB";
        if (name.Contains("mb bank") || name.Contains("mbbank") || name.Contains("military")) return "MB";
        if (name.Contains("acb") || name.Contains("asiacom")) return "ACB";
        if (name.Contains("vpbank")) return "VPB";
        return "VCB";
    }

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
