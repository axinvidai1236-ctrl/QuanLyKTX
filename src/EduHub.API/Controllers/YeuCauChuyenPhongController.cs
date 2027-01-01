using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.YeuCauChuyenPhong;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/yeu-cau-chuyen-phong")]
[Authorize]
[Produces("application/json")]
public sealed class YeuCauChuyenPhongController : ControllerBase
{
    private readonly IEduHubDbContext _db;

    public YeuCauChuyenPhongController(IEduHubDbContext db)
    {
        _db = db;
    }

    /// <summary>Sinh viên xem yêu cầu chuyển/trả phòng của chính mình.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<List<YeuCauChuyenPhongDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<YeuCauChuyenPhongDetailDto>>> GetMyRequests(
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

        return await QueryRequestsAsync(userId.Value, null, null, trangThai, ct);
    }

    /// <summary>Danh sách yêu cầu chuyển/trả phòng (Nhân viên/Quản trị viên).</summary>
    [HttpGet]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<List<YeuCauChuyenPhongDetailDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<YeuCauChuyenPhongDetailDto>>> GetAll(
        [FromQuery] Guid? sinhVienId,
        [FromQuery] string? loaiYeuCau,
        [FromQuery] string? trangThai,
        CancellationToken ct)
    {
        return await QueryRequestsAsync(sinhVienId, loaiYeuCau, null, trangThai, ct);
    }

    /// <summary>Xem chi tiết yêu cầu (Sinh viên chỉ xem được yêu cầu của chính mình).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<YeuCauChuyenPhongDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<YeuCauChuyenPhongDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var entity = await LoadRequestAsync(id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu chuyển phòng",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        if (!User.IsManager() && entity.SinhVienId != User.GetUserId())
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Bạn chỉ có thể xem yêu cầu chuyển phòng của chính mình."));
        }

        return Ok(MapToDto(entity));
    }

    /// <summary>Sinh viên gửi yêu cầu chuyển phòng hoặc trả phòng dựa trên phần bổ hiện tại.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.SinhVien)]
    [ProducesResponseType<YeuCauChuyenPhongDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<YeuCauChuyenPhongDetailDto>> Create(
        [FromBody] CreateYeuCauChuyenPhongRequest request,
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

        if (!YeuCauChuyenPhongLoai.TryNormalize(request.LoaiYeuCau, out var loaiYeuCau))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Loại yêu cầu không hợp lệ",
                $"Loại yêu cầu phải thuộc danh sách: {string.Join(", ", YeuCauChuyenPhongLoai.All)}."));
        }

        if (request.NgayMongMuon < DateOnly.FromDateTime(DateTime.UtcNow))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Ngày mong muốn không hợp lệ",
                "Ngày mong muốn không được nhỏ hơn hôm nay."));
        }

        var pendingExists = await _db.YeuCauChuyenPhongs
            .AsNoTracking()
            .AnyAsync(x =>
                x.SinhVienId == userId.Value &&
                x.TrangThai == YeuCauChuyenPhongTrangThai.ChoDuyet, ct);

        if (pendingExists)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Đã có yêu cầu chờ duyệt",
                "Vui lòng đợi yêu cầu hiện tại được xử lý trước khi gửi yêu cầu mới."));
        }

        var phanBo = await _db.PhanBoOs
            .AsNoTracking()
            .Include(x => x.Giuong).ThenInclude(g => g!.Phong)
            .FirstOrDefaultAsync(x => x.Id == request.PhanBoHienTaiId, ct);

        if (phanBo is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy phân bổ ở",
                $"Không tìm thấy phân bổ ở với Id '{request.PhanBoHienTaiId}'."));
        }

        if (phanBo.SinhVienId != userId.Value)
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không có quyền truy cập",
                "Phân bổ ở được chọn không thuộc về bạn."));
        }

        if (phanBo.TrangThai != "Đang ở")
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Phân bổ ở không hoạt động",
                "Chỉ gửi yêu cầu dựa trên phân bổ ở đang hoạt động."));
        }

        Guid? phongMongMuonId = null;
        Guid? giuongMongMuonId = null;

        if (loaiYeuCau == YeuCauChuyenPhongLoai.ChuyenPhong)
        {
            if (!request.PhongMongMuonId.HasValue)
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Thiếu phòng mong muốn",
                    "Yêu cầu chuyển phòng phải chọn PhongMongMuonId."));
            }

            var room = await _db.Phongs
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.PhongMongMuonId.Value, ct);

            if (room is null)
            {
                return NotFound(CreateError(
                    StatusCodes.Status404NotFound,
                    "Không tìm thấy phòng mong muốn",
                    $"Không tìm thấy phòng với Id '{request.PhongMongMuonId.Value}'."));
            }

            phongMongMuonId = room.Id;

            if (request.GiuongMongMuonId.HasValue)
            {
                var bed = await _db.Giuongs
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.Id == request.GiuongMongMuonId.Value, ct);

                if (bed is null || bed.PhongId != room.Id)
                {
                    return BadRequest(CreateError(
                        StatusCodes.Status400BadRequest,
                        "Giường không hợp lệ",
                        "Giường mong muốn không tồn tại hoặc không thuộc phòng đã chọn."));
                }

                if (bed.TrangThai != "Trống")
                {
                    return Conflict(CreateError(
                        StatusCodes.Status409Conflict,
                        "Giường không trống",
                        "Giường mong muốn hiện không ở trạng thái trống."));
                }

                giuongMongMuonId = bed.Id;
            }
        }

        var entity = new YeuCauChuyenPhong
        {
            SinhVienId = userId.Value,
            PhanBoHienTaiId = phanBo.Id,
            LoaiYeuCau = loaiYeuCau,
            PhongMongMuonId = phongMongMuonId,
            GiuongMongMuonId = giuongMongMuonId,
            NgayMongMuon = request.NgayMongMuon,
            LyDo = request.LyDo?.Trim(),
            TrangThai = YeuCauChuyenPhongTrangThai.ChoDuyet,
            NgayTao = DateTimeOffset.UtcNow
        };

        _db.YeuCauChuyenPhongs.Add(entity);
        await _db.SaveChangesAsync(ct);

        var student = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstAsync(x => x.Id == userId.Value, ct);

        entity.SinhVien = student;
        entity.PhanBoHienTai = phanBo;
        entity.PhongMongMuon = phongMongMuonId.HasValue
            ? await _db.Phongs.AsNoTracking().FirstAsync(x => x.Id == phongMongMuonId.Value, ct)
            : null;
        entity.GiuongMongMuon = giuongMongMuonId.HasValue
            ? await _db.Giuongs.AsNoTracking().FirstAsync(x => x.Id == giuongMongMuonId.Value, ct)
            : null;

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, MapToDto(entity));
    }

    /// <summary>Nhân viên/Quản trị viên duyệt yêu cầu, ghi người duyệt và thời gian duyệt.</summary>
    [HttpPatch("{id:guid}/duyet")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<YeuCauChuyenPhongDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<YeuCauChuyenPhongDetailDto>> Approve(
        Guid id,
        [FromBody] DuyetYeuCauChuyenPhongRequest? request,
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

        var entity = await LoadRequestAsync(id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu chuyển phòng",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        if (entity.TrangThai != YeuCauChuyenPhongTrangThai.ChoDuyet)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Trạng thái không cho phép",
                $"Chỉ duyệt được yêu cầu ở trạng thái '{YeuCauChuyenPhongTrangThai.ChoDuyet}'."));
        }

        if (entity.LoaiYeuCau == YeuCauChuyenPhongLoai.ChuyenPhong && entity.GiuongMongMuonId.HasValue)
        {
            var bed = await _db.Giuongs
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == entity.GiuongMongMuonId.Value, ct);

            if (bed is null || bed.TrangThai != "Trống")
            {
                return Conflict(CreateError(
                    StatusCodes.Status409Conflict,
                    "Giường không còn trống",
                    "Giường mong muốn đã được sử dụng. Vui lòng yêu cầu sinh viên chọn giường khác."));
            }
        }

        var now = DateTimeOffset.UtcNow;
        entity.TrangThai = YeuCauChuyenPhongTrangThai.DaDuyet;
        entity.NguoiDuyetId = userId.Value;
        entity.ThoiGianDuyet = now;
        entity.GhiChuDuyet = request?.GhiChuDuyet?.Trim();
        entity.NgayCapNhat = now;

        await _db.SaveChangesAsync(ct);

        entity.NguoiDuyet = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        return Ok(MapToDto(entity));
    }

    /// <summary>Nhân viên/Quản trị viên từ chối yêu cầu, ghi người duyệt, thời gian và lý do.</summary>
    [HttpPatch("{id:guid}/tu-choi")]
    [Authorize(Roles = AppRoles.QuanLy)]
    [ProducesResponseType<YeuCauChuyenPhongDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<YeuCauChuyenPhongDetailDto>> Reject(
        Guid id,
        [FromBody] TuChoiYeuCauChuyenPhongRequest request,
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

        var entity = await LoadRequestAsync(id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu chuyển phòng",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        if (entity.TrangThai != YeuCauChuyenPhongTrangThai.ChoDuyet)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Trạng thái không cho phép",
                $"Chỉ từ chối được yêu cầu ở trạng thái '{YeuCauChuyenPhongTrangThai.ChoDuyet}'."));
        }

        var now = DateTimeOffset.UtcNow;
        entity.TrangThai = YeuCauChuyenPhongTrangThai.TuChoi;
        entity.NguoiDuyetId = userId.Value;
        entity.ThoiGianDuyet = now;
        entity.GhiChuDuyet = request.LyDoTuChoi.Trim();
        entity.NgayCapNhat = now;

        await _db.SaveChangesAsync(ct);

        entity.NguoiDuyet = await _db.NguoiDungs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        return Ok(MapToDto(entity));
    }

    /// <summary>Xóa yêu cầu chưa duyệt (chỉ Quản trị viên).</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.QuanTriVien)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var entity = await _db.YeuCauChuyenPhongs.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy yêu cầu chuyển phòng",
                $"Không tìm thấy yêu cầu với Id '{id}'."));
        }

        if (entity.TrangThai == YeuCauChuyenPhongTrangThai.DaDuyet)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Không thể xóa yêu cầu",
                "Yêu cầu đã được duyệt và cần giữ lại để tra cứu."));
        }

        _db.YeuCauChuyenPhongs.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    private async Task<ActionResult<List<YeuCauChuyenPhongDetailDto>>> QueryRequestsAsync(
        Guid? sinhVienId,
        string? loaiYeuCau,
        Guid? sinhVienIdForStudent,
        string? trangThai,
        CancellationToken ct)
    {
        var query = _db.YeuCauChuyenPhongs
            .AsNoTracking()
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.PhongMongMuon)
            .Include(x => x.GiuongMongMuon)
            .Include(x => x.NguoiDuyet)
            .AsQueryable();

        var ownerId = sinhVienId ?? sinhVienIdForStudent;
        if (ownerId.HasValue)
        {
            query = query.Where(x => x.SinhVienId == ownerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(loaiYeuCau))
        {
            if (!YeuCauChuyenPhongLoai.TryNormalize(loaiYeuCau, out var normalizedLoai))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Loại yêu cầu không hợp lệ",
                    $"Loại yêu cầu phải thuộc danh sách: {string.Join(", ", YeuCauChuyenPhongLoai.All)}."));
            }

            query = query.Where(x => x.LoaiYeuCau == normalizedLoai);
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            if (!YeuCauChuyenPhongTrangThai.TryNormalize(trangThai, out var normalizedStatus))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Trạng thái không hợp lệ",
                    $"Trạng thái phải thuộc danh sách: {string.Join(", ", YeuCauChuyenPhongTrangThai.All)}."));
            }

            query = query.Where(x => x.TrangThai == normalizedStatus);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .ToListAsync(ct);

        return Ok(items.Select(MapToDto).ToList());
    }

    private Task<YeuCauChuyenPhong?> LoadRequestAsync(Guid id, CancellationToken ct) =>
        _db.YeuCauChuyenPhongs
            .Include(x => x.SinhVien).ThenInclude(u => u!.HoSoSinhVien)
            .Include(x => x.PhanBoHienTai)
            .Include(x => x.PhongMongMuon)
            .Include(x => x.GiuongMongMuon)
            .Include(x => x.NguoiDuyet)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    private static YeuCauChuyenPhongDetailDto MapToDto(YeuCauChuyenPhong x) => new(
        x.Id,
        x.SinhVienId,
        x.SinhVien?.HoSoSinhVien?.MaSinhVien,
        x.SinhVien?.HoTen ?? string.Empty,
        x.PhanBoHienTaiId,
        x.LoaiYeuCau,
        x.PhongMongMuonId,
        x.PhongMongMuon?.MaPhong,
        x.GiuongMongMuonId,
        x.GiuongMongMuon?.MaGiuong,
        x.NgayMongMuon,
        x.LyDo,
        x.TrangThai,
        x.GhiChuDuyet,
        x.NguoiDuyetId,
        x.NguoiDuyet?.HoTen,
        x.ThoiGianDuyet,
        x.NgayTao,
        x.NgayCapNhat);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
