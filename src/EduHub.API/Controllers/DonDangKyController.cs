using System.Security.Claims;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.Registration;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

/// <summary>
/// Nghiệp vụ đăng ký phòng ở: sinh viên gửi đơn, xem đơn của mình; nhân viên/quản trị viên xem danh sách.
/// Trường SinhVienId/GiuongMongMuonId/NguoiDuyetId dùng id của nguoi_dung (khớp ktx.sql).
/// </summary>
[ApiController]
[Route("api/don-dang-ky")]
[Produces("application/json")]
public class DonDangKyController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public DonDangKyController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Danh sách đơn đăng ký phòng (lọc theo sinh viên, trạng thái, phòng mong muốn).
    /// Khi đã đăng nhập với vai trò Sinh viên, chỉ trả về đơn của chính mình.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<List<DonDangKyResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<DonDangKyResponse>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] string? trangThai,
        [FromQuery] Guid? phongMongMuonId,
        CancellationToken ct)
    {
        var query = _db.DonDangKys.AsNoTracking();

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

        if (phongMongMuonId.HasValue)
            query = query.Where(x => x.PhongMongMuonId == phongMongMuonId.Value);

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            var status = trangThai.Trim();
            if (!RegistrationConstants.AllowedStatuses.Contains(status))
                throw new ArgumentException($"Trạng thái đơn phải là một trong: {string.Join(", ", RegistrationConstants.AllowedStatuses)}.");

            query = query.Where(x => x.TrangThai == status);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Ok(await BuildResponsesAsync(items, ct));
    }

    /// <summary>Lấy chi tiết một đơn đăng ký phòng.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<DonDangKyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DonDangKyResponse>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await _db.DonDangKys
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy đơn đăng ký có id '{id}'.");

        var forbidden = CheckStudentOwnership(entity.SinhVienId);
        if (forbidden is not null)
            return forbidden;

        var items = await BuildResponsesAsync([entity], ct);
        return Ok(items[0]);
    }

    /// <summary>
    /// Sinh viên tạo đơn đăng ký phòng (chọn phòng, có thể chọn giường mong muốn).
    /// Đơn mới luôn có trạng thái "Chờ duyệt".
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DonDangKyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DonDangKyResponse>> Create(
        [FromBody] CreateDonDangKyRequest request,
        CancellationToken ct)
    {
        var forbidden = CheckStudentOwnership(request.SinhVienId);
        if (forbidden is not null)
            return forbidden;

        var student = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.SinhVienId, ct);
        if (student is null)
            throw new KeyNotFoundException($"Không tìm thấy người dùng có id '{request.SinhVienId}'.");
        if (student.VaiTro != RegistrationConstants.StudentRole)
            throw new ArgumentException("Chỉ tài khoản có vai trò 'Sinh viên' mới được gửi đơn đăng ký phòng.");
        if (!student.DangHoatDong)
            throw new InvalidOperationException("Tài khoản sinh viên đang bị khóa, không thể gửi đơn đăng ký.");

        var phong = await _db.Phongs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.PhongMongMuonId, ct);
        if (phong is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{request.PhongMongMuonId}'.");
        if (phong.TrangThai is RegistrationConstants.MaintenanceRoomStatus or RegistrationConstants.InactiveRoomStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Phòng không tiếp nhận đăng ký", $"Phòng '{phong.MaPhong}' đang ở trạng thái '{phong.TrangThai}'."));

        Giuong? giuong = null;
        if (request.GiuongMongMuonId.HasValue)
        {
            giuong = await _db.Giuongs
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.GiuongMongMuonId.Value, ct);
            if (giuong is null)
                throw new KeyNotFoundException($"Không tìm thấy giường có id '{request.GiuongMongMuonId}'.");
            if (giuong.PhongId != phong.Id)
                throw new ArgumentException($"Giường '{giuong.MaGiuong}' không thuộc phòng '{phong.MaPhong}'.");
            if (giuong.TrangThai != RegistrationConstants.AvailableBedStatus)
                return Conflict(Error(StatusCodes.Status409Conflict, "Giường không trống", $"Giường '{giuong.MaGiuong}' đang ở trạng thái '{giuong.TrangThai}'."));
        }

        var hasPendingOfStudent = await _db.DonDangKys
            .AnyAsync(x => x.SinhVienId == request.SinhVienId
                           && x.TrangThai == RegistrationConstants.PendingStatus, ct);
        if (hasPendingOfStudent)
            return Conflict(Error(StatusCodes.Status409Conflict, "Đơn đang chờ duyệt", "Sinh viên đã có đơn đăng ký đang chờ duyệt. Vui lòng chờ kết quả hoặc hủy đơn trước khi gửi đơn mới."));

        var roomBeds = await _db.Giuongs
            .AsNoTracking()
            .Where(x => x.PhongId == phong.Id)
            .Select(x => new { x.Id, x.TrangThai })
            .ToListAsync(ct);

        var roomBedIds = roomBeds.Select(x => x.Id).ToList();
        var occupiedBedIds = roomBeds
            .Where(x => x.TrangThai != RegistrationConstants.AvailableBedStatus)
            .Select(x => x.Id)
            .ToHashSet();

        var activeOccupancies = await _db.PhanBoOs
            .AsNoTracking()
            .Where(x => x.TrangThai == RegistrationConstants.ActiveOccupancyStatus
                        && roomBedIds.Contains(x.GiuongId))
            .Select(x => x.GiuongId)
            .ToListAsync(ct);
        occupiedBedIds.UnionWith(activeOccupancies);

        var pendingForRoom = await _db.DonDangKys
            .AsNoTracking()
            .Where(x => x.TrangThai == RegistrationConstants.PendingStatus
                        && x.PhongMongMuonId == phong.Id)
            .Select(x => new { x.Id, x.GiuongMongMuonId })
            .ToListAsync(ct);

        var remainingSlots = phong.SucChua - occupiedBedIds.Count - pendingForRoom.Count;
        if (remainingSlots <= 0)
            return Conflict(Error(StatusCodes.Status409Conflict, "Phòng đã hết chỗ", $"Phòng '{phong.MaPhong}' không còn chỗ trống để đăng ký."));

        if (giuong is not null)
        {
            if (occupiedBedIds.Contains(giuong.Id))
                return Conflict(Error(StatusCodes.Status409Conflict, "Giường đã có người ở", $"Giường '{giuong.MaGiuong}' trong phòng '{phong.MaPhong}' đã được phân bổ hoặc không khả dụng."));

            if (pendingForRoom.Any(x => x.GiuongMongMuonId == giuong.Id))
                return Conflict(Error(StatusCodes.Status409Conflict, "Giường đã có đơn chờ duyệt", $"Giường '{giuong.MaGiuong}' đã được sinh viên khác chọn trong đơn đang chờ duyệt."));
        }

        var entity = new DonDangKy
        {
            SinhVienId = request.SinhVienId,
            PhongMongMuonId = phong.Id,
            GiuongMongMuonId = giuong?.Id,
            TrangThai = RegistrationConstants.PendingStatus,
            GhiChu = NormalizeOptional(request.GhiChu)
        };

        _db.DonDangKys.Add(entity);
        await _db.SaveChangesAsync(ct);

        var items = await BuildResponsesAsync([entity], ct);
        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, items[0]);
    }

    /// <summary>Sinh viên hủy đơn đang chờ duyệt của mình.</summary>
    [HttpPost("{id:guid}/huy")]
    [ProducesResponseType<DonDangKyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DonDangKyResponse>> Huy(Guid id, CancellationToken ct)
    {
        var entity = await _db.DonDangKys.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy đơn đăng ký có id '{id}'.");

        var forbidden = CheckStudentOwnership(entity.SinhVienId);
        if (forbidden is not null)
            return forbidden;

        if (entity.TrangThai != RegistrationConstants.PendingStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Không thể hủy đơn", $"Chỉ có thể hủy đơn ở trạng thái '{RegistrationConstants.PendingStatus}' (trạng thái hiện tại: '{entity.TrangThai}')."));

        entity.TrangThai = RegistrationConstants.CancelledStatus;
        entity.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        var items = await BuildResponsesAsync([entity], ct);
        return Ok(items[0]);
    }

    /// <summary>
    /// Nhân viên/Quản trị viên duyệt đơn: ghi người duyệt &amp; thời gian duyệt, tạo PhanBoO,
    /// gán giường, cập nhật trạng thái giường/phòng. Chặn duyệt nếu giường đã có người ở.
    /// </summary>
    [HttpPost("{id:guid}/duyet")]
    [ProducesResponseType<DonDangKyDecisionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DonDangKyDecisionResponse>> Duyet(
        Guid id,
        [FromBody] DuyetDonDangKyRequest? request,
        CancellationToken ct)
    {
        request ??= new DuyetDonDangKyRequest();

        var approver = await ResolveApproverAsync(request.NguoiDuyetId, ct);
        if (approver.Error is not null)
            return approver.Error;

        var entity = await _db.DonDangKys.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy đơn đăng ký có id '{id}'.");

        if (entity.TrangThai != RegistrationConstants.PendingStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Không thể duyệt đơn",
                $"Chỉ có thể duyệt đơn ở trạng thái '{RegistrationConstants.PendingStatus}' (trạng thái hiện tại: '{entity.TrangThai}')."));

        var phong = await _db.Phongs.FirstOrDefaultAsync(x => x.Id == entity.PhongMongMuonId, ct);
        if (phong is null)
            throw new KeyNotFoundException($"Không tìm thấy phòng có id '{entity.PhongMongMuonId}'.");
        if (phong.TrangThai is RegistrationConstants.MaintenanceRoomStatus or RegistrationConstants.InactiveRoomStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Phòng không tiếp nhận phân bổ",
                $"Phòng '{phong.MaPhong}' đang ở trạng thái '{phong.TrangThai}'."));

        var studentActive = await _db.PhanBoOs.AsNoTracking()
            .AnyAsync(x => x.SinhVienId == entity.SinhVienId
                           && x.TrangThai == RegistrationConstants.ActiveOccupancyStatus, ct);
        if (studentActive)
            return Conflict(Error(StatusCodes.Status409Conflict, "Sinh viên đã có chỗ ở",
                "Sinh viên này đang có phân bổ ở còn hiệu lực, không thể duyệt đơn mới."));

        var roomBeds = await _db.Giuongs.AsNoTracking()
            .Where(x => x.PhongId == phong.Id)
            .OrderBy(x => x.MaGiuong)
            .ToListAsync(ct);
        var roomBedIds = roomBeds.Select(x => x.Id).ToList();

        var activeOccupancies = await _db.PhanBoOs.AsNoTracking()
            .Where(x => x.TrangThai == RegistrationConstants.ActiveOccupancyStatus
                        && roomBedIds.Contains(x.GiuongId))
            .Select(x => new { x.GiuongId, x.SinhVienId })
            .ToListAsync(ct);

        var occupiedBedIds = activeOccupancies.Select(x => x.GiuongId).ToHashSet();
        var activeOccupantCount = activeOccupancies.Select(x => x.SinhVienId).Distinct().Count();

        Giuong giuong;
        if (entity.GiuongMongMuonId.HasValue)
        {
            var chosen = roomBeds.FirstOrDefault(x => x.Id == entity.GiuongMongMuonId.Value);
            if (chosen is null)
                throw new ArgumentException($"Giường mong muốn không thuộc phòng '{phong.MaPhong}'.");

            if (chosen.TrangThai != RegistrationConstants.AvailableBedStatus || occupiedBedIds.Contains(chosen.Id))
                return Conflict(Error(StatusCodes.Status409Conflict, "Giường đã có người ở",
                    $"Giường '{chosen.MaGiuong}' trong phòng '{phong.MaPhong}' không còn trống (trạng thái: '{chosen.TrangThai}')."));

            giuong = chosen;
        }
        else
        {
            var freeBed = roomBeds.FirstOrDefault(x => x.TrangThai == RegistrationConstants.AvailableBedStatus
                                                       && !occupiedBedIds.Contains(x.Id));
            if (freeBed is null)
                return Conflict(Error(StatusCodes.Status409Conflict, "Phòng hết giường trống",
                    $"Phòng '{phong.MaPhong}' không còn giường trống để phân bổ."));

            giuong = freeBed;
        }

        if (activeOccupantCount >= phong.SucChua)
            return Conflict(Error(StatusCodes.Status409Conflict, "Phòng đã đầy",
                $"Phòng '{phong.MaPhong}' đã đạt sức chứa {phong.SucChua} người."));

        var now = DateTimeOffset.UtcNow;
        // Cập nhật có điều kiện để chặn double-booking ngay cả khi có 2 yêu cầu duyệt đồng thời.
        var bedUpdated = await _db.Giuongs
            .Where(x => x.Id == giuong.Id && x.TrangThai == RegistrationConstants.AvailableBedStatus)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.TrangThai, RegistrationConstants.OccupiedBedStatus)
                .SetProperty(x => x.NgayCapNhat, now), ct);
        if (bedUpdated != 1)
            return Conflict(Error(StatusCodes.Status409Conflict, "Giường đã có người ở",
                $"Giường '{giuong.MaGiuong}' vừa được phân bổ cho sinh viên khác. Vui lòng thử lại."));

        var phanBo = new PhanBoO
        {
            SinhVienId = entity.SinhVienId,
            GiuongId = giuong.Id,
            NgayBatDau = request.NgayBatDau ?? DateOnly.FromDateTime(DateTime.UtcNow),
            TrangThai = RegistrationConstants.ActiveOccupancyStatus
        };
        _db.PhanBoOs.Add(phanBo);

        entity.TrangThai = RegistrationConstants.ApprovedStatus;
        entity.NguoiDuyetId = approver.ApproverId;
        entity.ThoiGianDuyet = now;
        entity.NgayCapNhat = now;

        if (activeOccupantCount + 1 >= phong.SucChua && phong.TrangThai == RegistrationConstants.AvailableRoomStatus)
        {
            phong.TrangThai = RegistrationConstants.FullRoomStatus;
            phong.NgayCapNhat = now;
        }

        await _db.SaveChangesAsync(ct);

        var response = (await BuildResponsesAsync([entity], ct))[0];
        return Ok(new DonDangKyDecisionResponse(response, phanBo.Id, giuong.Id, giuong.MaGiuong, phanBo.NgayBatDau));
    }

    /// <summary>
    /// Nhân viên/Quản trị viên từ chối đơn đăng ký, bắt buộc ghi lý do, người duyệt và thời gian duyệt.
    /// </summary>
    [HttpPost("{id:guid}/tu-choi")]
    [ProducesResponseType<DonDangKyDecisionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DonDangKyDecisionResponse>> TuChoi(
        Guid id,
        [FromBody] TuChoiDonDangKyRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.LyDoTuChoi))
            throw new ArgumentException("Lý do từ chối là bắt buộc.");

        var approver = await ResolveApproverAsync(request.NguoiDuyetId, ct);
        if (approver.Error is not null)
            return approver.Error;

        var entity = await _db.DonDangKys.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
            throw new KeyNotFoundException($"Không tìm thấy đơn đăng ký có id '{id}'.");

        if (entity.TrangThai != RegistrationConstants.PendingStatus)
            return Conflict(Error(StatusCodes.Status409Conflict, "Không thể từ chối đơn",
                $"Chỉ có thể từ chối đơn ở trạng thái '{RegistrationConstants.PendingStatus}' (trạng thái hiện tại: '{entity.TrangThai}')."));

        var now = DateTimeOffset.UtcNow;
        entity.TrangThai = RegistrationConstants.RejectedStatus;
        entity.LyDoTuChoi = request.LyDoTuChoi.Trim();
        entity.NguoiDuyetId = approver.ApproverId;
        entity.ThoiGianDuyet = now;
        entity.NgayCapNhat = now;

        await _db.SaveChangesAsync(ct);

        var response = (await BuildResponsesAsync([entity], ct))[0];
        return Ok(new DonDangKyDecisionResponse(response));
    }

    private async Task<(Guid? ApproverId, ActionResult? Error)> ResolveApproverAsync(
        Guid? requestedId,
        CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            if (User.IsInRole(RegistrationConstants.StudentRole))
                return (null, StatusCode(StatusCodes.Status403Forbidden,
                    Error(StatusCodes.Status403Forbidden, "Không có quyền duyệt đơn",
                        "Chỉ Nhân viên hoặc Quản trị viên mới được duyệt/từ chối đơn đăng ký.")));

            var authenticatedId = GetAuthenticatedUserId();
            if (authenticatedId is null)
                return (null, Unauthorized(Error(StatusCodes.Status401Unauthorized, "Chưa xác thực",
                    "Token không chứa định danh người dùng hợp lệ.")));

            if (requestedId.HasValue && requestedId.Value != authenticatedId.Value)
                return (null, StatusCode(StatusCodes.Status403Forbidden,
                    Error(StatusCodes.Status403Forbidden, "Không có quyền duyệt đơn",
                        "Không được ghi nhận người duyệt khác với tài khoản đang đăng nhập.")));

            requestedId = authenticatedId;
        }

        if (!requestedId.HasValue)
            return (null, BadRequest(Error(StatusCodes.Status400BadRequest, "Thiếu người duyệt",
                "Vui lòng truyền nguoiDuyetId hoặc đăng nhập bằng tài khoản Nhân viên/Quản trị viên.")));

        var user = await _db.NguoiDungs.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == requestedId.Value, ct);
        if (user is null)
            throw new KeyNotFoundException($"Không tìm thấy người dùng có id '{requestedId.Value}'.");
        if (user.VaiTro is not (RegistrationConstants.StaffRole or RegistrationConstants.AdminRole))
            throw new ArgumentException("Chỉ tài khoản có vai trò 'Nhân viên' hoặc 'Quản trị viên' mới được duyệt/từ chối đơn.");
        if (!user.DangHoatDong)
            throw new InvalidOperationException("Tài khoản người duyệt đang bị khóa.");

        return (user.Id, null);
    }

    private ActionResult? CheckStudentOwnership(Guid sinhVienId)
    {
        if (!IsAuthenticatedStudent())
            return null;

        var currentUserId = GetAuthenticatedUserId();
        if (currentUserId is null)
            return Unauthorized(Error(StatusCodes.Status401Unauthorized, "Chưa xác thực", "Token không chứa định danh người dùng hợp lệ."));

        if (currentUserId.Value != sinhVienId)
            return StatusCode(StatusCodes.Status403Forbidden, Error(StatusCodes.Status403Forbidden, "Không có quyền truy cập", "Sinh viên chỉ được tạo và xem đơn đăng ký của chính mình."));

        return null;
    }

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
    /// Ghép thông tin hiển thị (mã SV, họ tên, tên phòng/giường) bằng truy vấn riêng
    /// để không phụ thuộc vào navigation của DonDangKy.
    /// </summary>
    private async Task<List<DonDangKyResponse>> BuildResponsesAsync(
        IReadOnlyCollection<DonDangKy> items,
        CancellationToken ct)
    {
        if (items.Count == 0)
            return [];

        var sinhVienIds = items.Select(x => x.SinhVienId).Distinct().ToList();
        var nguoiDuyetIds = items.Where(x => x.NguoiDuyetId.HasValue)
            .Select(x => x.NguoiDuyetId!.Value)
            .Distinct()
            .ToList();
        var userIds = sinhVienIds.Concat(nguoiDuyetIds).Distinct().ToList();

        var userNames = userIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.NguoiDungs.AsNoTracking()
                .Where(x => userIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.HoTen, ct);

        var maSinhViens = await _db.HoSoSinhViens.AsNoTracking()
            .Where(x => sinhVienIds.Contains(x.NguoiDungId))
            .ToDictionaryAsync(x => x.NguoiDungId, x => x.MaSinhVien, ct);

        var phongIds = items.Select(x => x.PhongMongMuonId).Distinct().ToList();
        var phongNames = await _db.Phongs.AsNoTracking()
            .Where(x => phongIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.MaPhong, ct);

        var giuongIds = items.Where(x => x.GiuongMongMuonId.HasValue)
            .Select(x => x.GiuongMongMuonId!.Value)
            .Distinct()
            .ToList();
        var giuongNames = giuongIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _db.Giuongs.AsNoTracking()
                .Where(x => giuongIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.MaGiuong, ct);

        return items.Select(x => new DonDangKyResponse(
            x.Id,
            x.SinhVienId,
            maSinhViens.GetValueOrDefault(x.SinhVienId),
            userNames.GetValueOrDefault(x.SinhVienId),
            x.PhongMongMuonId,
            phongNames.GetValueOrDefault(x.PhongMongMuonId),
            x.GiuongMongMuonId,
            x.GiuongMongMuonId.HasValue ? giuongNames.GetValueOrDefault(x.GiuongMongMuonId.Value) : null,
            x.TrangThai,
            x.GhiChu,
            x.LyDoTuChoi,
            x.NguoiDuyetId,
            x.NguoiDuyetId.HasValue ? userNames.GetValueOrDefault(x.NguoiDuyetId.Value) : null,
            x.ThoiGianDuyet,
            x.NgayTao,
            x.NgayCapNhat)).ToList();
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private ApiErrorResponse Error(int status, string title, string message)
        => new(status, title, message, HttpContext.TraceIdentifier, DateTimeOffset.UtcNow);
}
