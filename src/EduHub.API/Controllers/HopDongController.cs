using System.Security.Claims;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.Contract;
using EduHub.Application.DTOs.Registration;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

/// <summary>
/// Quản lý hợp đồng nội trú: tạo từ phân bổ ở, xem danh sách/chi tiết, gia hạn và kết thúc.
/// Ngày bắt đầu/kết thúc, tiền phòng/tháng và tiền cọc tự tính theo cấu hình hệ thống khi không truyền overrides.
/// SinhVienId dùng id của nguoi_dung (khớp ktx.sql).
/// </summary>
[ApiController]
[Route("api/hop-dong")]
[Produces("application/json")]
public class HopDongController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public HopDongController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Danh sách hợp đồng (lọc theo sinh viên, phân bổ ở, trạng thái).
    /// Khi đã đăng nhập với vai trò Sinh viên, chỉ trả về hợp đồng của chính mình.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<List<HopDongResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<HopDongResponse>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] Guid? phanBoOId,
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        var query = _db.HopDongs.AsNoTracking();

        if (IsAuthenticatedStudent())
        {
            var currentUserId = GetAuthenticatedUserId();
            if (currentUserId is null)
                return Unauthorized(Error(StatusCodes.Status401Unauthorized, "Chưa xác thực", "Token không chứa định danh người dùng hợp lệ."));

            query = query.Where(x => x.SinhVienId == currentUserId.Value);
        }
        else if (sinhVienId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == sinhVienId.Value);
        }

        if (phanBoOId.HasValue)
            query = query.Where(x => x.PhanBoOId == phanBoOId.Value);

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            var status = trangThai.Trim();
            if (!ContractConstants.AllowedStatuses.Contains(status))
                throw new ArgumentException($"Trạng thái hợp đồng phải là một trong: {string.Join(", ", ContractConstants.AllowedStatuses)}.");

            query = query.Where(x => x.TrangThai == status);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Ok(await BuildResponsesAsync(items, ct));
    }

    /// <summary>Lấy chi tiết một hợp đồng.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<HopDongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<HopDongResponse>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await _db.HopDongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy hợp đồng có id '{id}'.");

        var forbidden = CheckStudentOwnership(entity.SinhVienId);
        if (forbidden is not null)
            return forbidden;

        var items = await BuildResponsesAsync([entity], ct);
        return Ok(items[0]);
    }

    /// <summary>
    /// Tạo hợp đồng từ phân bổ ở. Tự tính ngày kết thúc theo SoThangHopDong,
    /// TienPhongThang theo giá thuê phòng, TienCoc = TienPhongThang * SoThangDatCoc.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<HopDongResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HopDongResponse>> Create(
        [FromBody] CreateHopDongRequest request,
        CancellationToken ct)
    {
        var staffForbidden = CheckStudentCannotManage();
        if (staffForbidden is not null)
            return staffForbidden;

        var phanBo = await _db.PhanBoOs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.PhanBoOId, ct);
        if (phanBo is null)
            throw new KeyNotFoundException($"Không tìm thấy phân bổ ở có id '{request.PhanBoOId}'.");

        var forbidden = CheckStudentOwnership(phanBo.SinhVienId);
        if (forbidden is not null)
            return forbidden;

        if (phanBo.TrangThai != RegistrationConstants.ActiveOccupancyStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Phân bổ ở không còn hiệu lực",
                $"Chỉ có thể tạo hợp đồng từ phân bổ ở trạng thái '{RegistrationConstants.ActiveOccupancyStatus}' (hiện tại: '{phanBo.TrangThai}')."));

        var hasContract = await _db.HopDongs
            .AnyAsync(x => x.PhanBoOId == phanBo.Id, ct);
        if (hasContract)
            return Conflict(Error(StatusCodes.Status409Conflict, "Hợp đồng đã tồn tại",
                "Phân bổ ở này đã có hợp đồng. Vui lòng xem hoặc gia hạn hợp đồng hiện tại."));

        var config = await _db.CauHinhHeThongs
            .AsNoTracking()
            .OrderByDescending(x => x.NgayTao)
            .FirstOrDefaultAsync(ct);
        if (config is null)
            throw new InvalidOperationException("Chưa có cấu hình hệ thống để tính hợp đồng.");

        var giuong = await _db.Giuongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == phanBo.GiuongId, ct);
        if (giuong is null)
            throw new KeyNotFoundException($"Không tìm thấy giường có id '{phanBo.GiuongId}'.");

        var phong = await _db.Phongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == giuong.PhongId, ct);
        if (phong is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{giuong.PhongId}'.");

        var ngayBatDau = request.NgayBatDau ?? phanBo.NgayBatDau;
        DateOnly ngayKetThuc;
        if (request.NgayKetThuc.HasValue)
        {
            ngayKetThuc = request.NgayKetThuc.Value;
        }
        else
        {
            if (config.SoThangHopDong <= 0)
                throw new InvalidOperationException("Cấu hình số tháng hợp đồng phải lớn hơn 0 để tự tính ngày kết thúc.");

            ngayKetThuc = ngayBatDau.AddMonths(config.SoThangHopDong);
        }

        if (ngayKetThuc <= ngayBatDau)
            throw new ArgumentException("Ngày kết thúc hợp đồng phải sau ngày bắt đầu.");

        var tienPhongThang = Math.Round(request.TienPhongThang ?? phong.GiaThueThang, 2, MidpointRounding.AwayFromZero);
        var tienCoc = Math.Round(request.TienCoc ?? tienPhongThang * config.SoThangDatCoc, 2, MidpointRounding.AwayFromZero);
        if (tienPhongThang < 0)
            throw new ArgumentException("Tiền phòng mỗi tháng phải >= 0.");
        if (tienCoc < 0)
            throw new ArgumentException("Tiền cọc phải >= 0.");

        var trangThai = NormalizeOptional(request.TrangThai) ?? ContractConstants.ActiveStatus;
        if (!ContractConstants.AllowedStatuses.Contains(trangThai))
            throw new ArgumentException($"Trạng thái hợp đồng phải là một trong: {string.Join(", ", ContractConstants.AllowedStatuses)}.");

        var soHopDong = await ResolveSoHopDongAsync(
            NormalizeOptional(request.SoHopDong), ngayBatDau, phanBo.SinhVienId, ct);

        var entity = new HopDong
        {
            SinhVienId = phanBo.SinhVienId,
            PhanBoOId = phanBo.Id,
            SoHopDong = soHopDong,
            NgayBatDau = ngayBatDau,
            NgayKetThuc = ngayKetThuc,
            TienPhongThang = tienPhongThang,
            TienCoc = tienCoc,
            TrangThai = trangThai
        };

        _db.HopDongs.Add(entity);
        await _db.SaveChangesAsync(ct);

        var items = await BuildResponsesAsync([entity], ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, items[0]);
    }

    /// <summary>
    /// Gia hạn hợp đồng: mặc định kéo dài thêm SoThangHopDong từ ngày kết thúc hiện tại
    /// (hoặc từ hôm nay nếu hợp đồng đã hết hạn), có thể truyền số tháng hoặc ngày kết thúc mới.
    /// </summary>
    [HttpPost("{id:guid}/gia-han")]
    [ProducesResponseType<HopDongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HopDongResponse>> GiaHan(
        Guid id,
        [FromBody] GiaHanHopDongRequest? request,
        CancellationToken ct)
    {
        request ??= new GiaHanHopDongRequest();

        var staffForbidden = CheckStudentCannotManage();
        if (staffForbidden is not null)
            return staffForbidden;

        var entity = await _db.HopDongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy hợp đồng có id '{id}'.");

        if (entity.TrangThai == ContractConstants.TerminatedStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Không thể gia hạn hợp đồng đã chấm dứt",
                $"Hợp đồng '{entity.SoHopDong}' đã ở trạng thái '{ContractConstants.TerminatedStatus}'."));

        DateOnly ngayKetThucMoi;
        if (request.NgayKetThucMoi.HasValue)
        {
            ngayKetThucMoi = request.NgayKetThucMoi.Value;
        }
        else
        {
            var config = await _db.CauHinhHeThongs
                .AsNoTracking()
                .OrderByDescending(x => x.NgayTao)
                .FirstOrDefaultAsync(ct);
            if (config is null)
                throw new InvalidOperationException("Chưa có cấu hình hệ thống để gia hạn hợp đồng.");

            var soThang = request.SoThangGiaHan ?? config.SoThangHopDong;
            if (soThang <= 0)
                throw new ArgumentException("Số tháng gia hạn phải lớn hơn 0.");

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var baseDate = entity.NgayKetThuc < today ? today : entity.NgayKetThuc;
            ngayKetThucMoi = baseDate.AddMonths(soThang);
        }

        if (ngayKetThucMoi <= entity.NgayKetThuc)
            throw new ArgumentException($"Ngày kết thúc mới phải sau ngày kết thúc hiện tại ({entity.NgayKetThuc:yyyy-MM-dd}).");

        entity.NgayKetThuc = ngayKetThucMoi;
        entity.TrangThai = ContractConstants.ActiveStatus;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        var items = await BuildResponsesAsync([entity], ct);
        return Ok(items[0]);
    }

    /// <summary>
    /// Kết thúc hợp đồng (mặc định chuyển sang "Đã chấm dứt", có thể chọn "Hết hạn").
    /// </summary>
    [HttpPost("{id:guid}/ket-thuc")]
    [ProducesResponseType<HopDongResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<HopDongResponse>> KetThuc(
        Guid id,
        [FromBody] KetThucHopDongRequest? request,
        CancellationToken ct)
    {
        request ??= new KetThucHopDongRequest();

        var staffForbidden = CheckStudentCannotManage();
        if (staffForbidden is not null)
            return staffForbidden;

        var entity = await _db.HopDongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy hợp đồng có id '{id}'.");

        var trangThaiMoi = NormalizeOptional(request.TrangThai) ?? ContractConstants.TerminatedStatus;
        if (!ContractConstants.EndStatuses.Contains(trangThaiMoi))
            throw new ArgumentException($"Trạng thái kết thúc phải là một trong: {string.Join(", ", ContractConstants.EndStatuses)}.");

        if (ContractConstants.EndStatuses.Contains(entity.TrangThai))
            return Conflict(Error(StatusCodes.Status409Conflict, "Hợp đồng đã kết thúc",
                $"Hợp đồng '{entity.SoHopDong}' đang ở trạng thái '{entity.TrangThai}'."));

        var ngayKetThuc = request.NgayKetThuc ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (ngayKetThuc < entity.NgayBatDau)
            throw new ArgumentException($"Ngày kết thúc không được trước ngày bắt đầu ({entity.NgayBatDau:yyyy-MM-dd}).");

        entity.NgayKetThuc = ngayKetThuc;
        entity.TrangThai = trangThaiMoi;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        var items = await BuildResponsesAsync([entity], ct);
        return Ok(items[0]);
    }

    private async Task<string> ResolveSoHopDongAsync(
        string? requested,
        DateOnly ngayBatDau,
        Guid sinhVienId,
        CancellationToken ct)
    {
        if (requested is not null)
        {
            if (await _db.HopDongs.AnyAsync(x => x.SoHopDong == requested, ct))
                throw new ArgumentException($"Số hợp đồng '{requested}' đã tồn tại.");
            return requested;
        }

        var maSinhVien = await _db.HoSoSinhViens
            .AsNoTracking()
            .Where(x => x.NguoiDungId == sinhVienId)
            .Select(x => x.MaSinhVien)
            .FirstOrDefaultAsync(ct);

        var prefix = $"HD-{ngayBatDau:yyyyMMdd}-{maSinhVien ?? sinhVienId.ToString("N")[..8].ToUpperInvariant()}";
        var candidate = prefix;
        var suffix = 2;
        while (await _db.HopDongs.AnyAsync(x => x.SoHopDong == candidate, ct))
        {
            candidate = $"{prefix}-{suffix++}";
        }

        return candidate;
    }

    private ActionResult? CheckStudentOwnership(Guid sinhVienId)
    {
        if (!IsAuthenticatedStudent())
            return null;

        var currentUserId = GetAuthenticatedUserId();
        if (currentUserId is null)
            return Unauthorized(Error(StatusCodes.Status401Unauthorized, "Chưa xác thực", "Token không chứa định danh người dùng hợp lệ."));

        if (currentUserId.Value != sinhVienId)
            return StatusCode(StatusCodes.Status403Forbidden, Error(StatusCodes.Status403Forbidden, "Không có quyền truy cập", "Sinh viên chỉ được xem hợp đồng của chính mình."));

        return null;
    }

    private ActionResult? CheckStudentCannotManage()
        => IsAuthenticatedStudent()
            ? StatusCode(StatusCodes.Status403Forbidden, Error(StatusCodes.Status403Forbidden, "Không có quyền thao tác",
                "Chỉ Nhân viên hoặc Quản trị viên mới được tạo, gia hạn hoặc kết thúc hợp đồng."))
            : null;

    private bool IsAuthenticatedStudent()
        => User.Identity?.IsAuthenticated == true
           && User.IsInRole(RegistrationConstants.StudentRole);

    private Guid? GetAuthenticatedUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    /// <summary>
    /// Ghép thông tin hiển thị (mã SV, họ tên, phòng/giường) bằng truy vấn riêng
    /// để không phụ thuộc vào navigation của HopDong.
    /// </summary>
    private async Task<List<HopDongResponse>> BuildResponsesAsync(
        IReadOnlyCollection<HopDong> items,
        CancellationToken ct)
    {
        if (items.Count == 0)
            return [];

        var sinhVienIds = items.Select(x => x.SinhVienId).Distinct().ToList();
        var userNames = await _db.NguoiDungs.AsNoTracking()
            .Where(x => sinhVienIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.HoTen, ct);

        var maSinhViens = await _db.HoSoSinhViens.AsNoTracking()
            .Where(x => sinhVienIds.Contains(x.NguoiDungId))
            .ToDictionaryAsync(x => x.NguoiDungId, x => x.MaSinhVien, ct);

        var phanBoIds = items.Select(x => x.PhanBoOId).Distinct().ToList();
        var phanBoToGiuong = await _db.PhanBoOs.AsNoTracking()
            .Where(x => phanBoIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.GiuongId, ct);

        var giuongIds = phanBoToGiuong.Values.Distinct().ToList();
        var giuongInfos = giuongIds.Count == 0
            ? new Dictionary<Guid, (string MaGiuong, Guid PhongId)>()
            : await _db.Giuongs.AsNoTracking()
                .Where(x => giuongIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => (x.MaGiuong, x.PhongId), ct);

        var phongIds = giuongInfos.Values.Select(x => x.PhongId).Distinct().ToList();
        var phongNames = phongIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Phongs.AsNoTracking()
                .Where(x => phongIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.MaPhong, ct);

        return items.Select(x =>
        {
            string? maGiuong = null;
            string? maPhong = null;
            if (phanBoToGiuong.TryGetValue(x.PhanBoOId, out var giuongId)
                && giuongInfos.TryGetValue(giuongId, out var giuongInfo))
            {
                maGiuong = giuongInfo.MaGiuong;
                phongNames.TryGetValue(giuongInfo.PhongId, out maPhong);
            }

            return new HopDongResponse(
                x.Id,
                x.SinhVienId,
                maSinhViens.GetValueOrDefault(x.SinhVienId),
                userNames.GetValueOrDefault(x.SinhVienId),
                x.PhanBoOId,
                maPhong,
                maGiuong,
                x.SoHopDong,
                x.NgayBatDau,
                x.NgayKetThuc,
                x.TienPhongThang,
                x.TienCoc,
                x.TrangThai,
                x.NgayTao,
                x.NgayCapNhat);
        }).ToList();
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private ApiErrorResponse Error(int status, string title, string message)
        => new(status, title, message, HttpContext.TraceIdentifier, DateTimeOffset.UtcNow);
}
