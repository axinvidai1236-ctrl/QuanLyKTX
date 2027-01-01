using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Common;
using EduHub.Application.DTOs.NguoiDung;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/nguoi-dung")]
[Authorize(Roles = AppRoles.QuanLy)]
[Produces("application/json")]
public sealed class NguoiDungController : ControllerBase
{
    private readonly IEduHubDbContext _db;
    private readonly IPasswordHasher _passwordHasher;

    public NguoiDungController(IEduHubDbContext db, IPasswordHasher passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    /// <summary>Danh sách tài khoản người dùng (hỗ trợ lọc theo từ khóa, vai trò, trạng thái).</summary>
    [HttpGet]
    [ProducesResponseType<List<NguoiDungDetailDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<NguoiDungDetailDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? vaiTro,
        [FromQuery] bool? dangHoatDong,
        CancellationToken ct)
    {
        var query = _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Email.ToLower().Contains(term) ||
                x.HoTen.ToLower().Contains(term) ||
                (x.HoSoSinhVien != null && x.HoSoSinhVien.MaSinhVien.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(vaiTro))
        {
            if (!AppRoles.TryNormalize(vaiTro, out var normalizedRole))
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Vai trò không hợp lệ",
                    $"Vai trò phải thuộc danh sách: {string.Join(", ", AppRoles.All)}."));
            }

            query = query.Where(x => x.VaiTro == normalizedRole);
        }

        if (dangHoatDong.HasValue)
        {
            query = query.Where(x => x.DangHoatDong == dangHoatDong.Value);
        }

        var items = await query
            .OrderByDescending(x => x.NgayTao)
            .Select(x => new NguoiDungDetailDto(
                x.Id,
                x.Email,
                x.HoTen,
                x.VaiTro,
                x.DangHoatDong,
                x.HoSoSinhVien != null ? x.HoSoSinhVien.Id : null,
                x.HoSoSinhVien != null ? x.HoSoSinhVien.MaSinhVien : null,
                x.NgayTao,
                x.NgayCapNhat))
            .ToListAsync(ct);

        return Ok(items);
    }

    /// <summary>Xem chi tiết một tài khoản người dùng (không trả mật khẩu hash).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<NguoiDungDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NguoiDungDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var item = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .Where(x => x.Id == id)
            .Select(x => new NguoiDungDetailDto(
                x.Id,
                x.Email,
                x.HoTen,
                x.VaiTro,
                x.DangHoatDong,
                x.HoSoSinhVien != null ? x.HoSoSinhVien.Id : null,
                x.HoSoSinhVien != null ? x.HoSoSinhVien.MaSinhVien : null,
                x.NgayTao,
                x.NgayCapNhat))
            .FirstOrDefaultAsync(ct);

        if (item is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng",
                $"Không tìm thấy tài khoản với Id '{id}'."));
        }

        return Ok(item);
    }

    /// <summary>Tạo tài khoản mới (Nhân viên chỉ được tạo tài khoản Sinh viên; Quản trị viên tạo được mọi vai trò).</summary>
    [HttpPost]
    [ProducesResponseType<NguoiDungDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<NguoiDungDetailDto>> Create(
        [FromBody] CreateNguoiDungRequest request,
        CancellationToken ct)
    {
        if (!AppRoles.TryNormalize(request.VaiTro, out var normalizedRole))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Vai trò không hợp lệ",
                $"Vai trò phải thuộc danh sách: {string.Join(", ", AppRoles.All)}."));
        }

        if (!User.IsAdmin() && normalizedRole != AppRoles.SinhVien)
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không đủ quyền",
                "Nhân viên chỉ được tạo tài khoản với vai trò 'Sinh viên'."));
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var emailExists = await _db.NguoiDungs
            .AsNoTracking()
            .AnyAsync(x => x.Email.ToLower() == normalizedEmail, ct);

        if (emailExists)
        {
            return Conflict(CreateError(
                StatusCodes.Status409Conflict,
                "Email đã tồn tại",
                $"Email '{normalizedEmail}' đã được sử dụng."));
        }

        var user = new NguoiDung
        {
            Email = normalizedEmail,
            MatKhauHash = _passwordHasher.Hash(request.MatKhau),
            HoTen = request.HoTen.Trim(),
            VaiTro = normalizedRole,
            DangHoatDong = request.DangHoatDong,
            NgayTao = DateTimeOffset.UtcNow
        };

        _db.NguoiDungs.Add(user);
        await _db.SaveChangesAsync(ct);

        var dto = MapToDto(user);
        return CreatedAtAction(nameof(GetById), new { id = user.Id }, dto);
    }

    /// <summary>Cập nhật thông tin tài khoản người dùng.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<NguoiDungDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NguoiDungDetailDto>> Update(
        Guid id,
        [FromBody] UpdateNguoiDungRequest request,
        CancellationToken ct)
    {
        if (!AppRoles.TryNormalize(request.VaiTro, out var normalizedRole))
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Vai trò không hợp lệ",
                $"Vai trò phải thuộc danh sách: {string.Join(", ", AppRoles.All)}."));
        }

        var user = await _db.NguoiDungs
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (user is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng",
                $"Không tìm thấy tài khoản với Id '{id}'."));
        }

        if (!User.IsAdmin())
        {
            if (user.VaiTro != AppRoles.SinhVien || normalizedRole != AppRoles.SinhVien)
            {
                return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                    StatusCodes.Status403Forbidden,
                    "Không đủ quyền",
                    "Nhân viên chỉ được cập nhật tài khoản có vai trò 'Sinh viên' và không được thay đổi vai trò."));
            }
        }

        var currentUserId = User.GetUserId();
        if (currentUserId == user.Id)
        {
            if (!request.DangHoatDong)
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Thao tác không hợp lệ",
                    "Bạn không thể tự khóa tài khoản đang đăng nhập."));
            }

            if (normalizedRole != user.VaiTro)
            {
                return BadRequest(CreateError(
                    StatusCodes.Status400BadRequest,
                    "Thao tác không hợp lệ",
                    "Bạn không thể tự thay đổi vai trò của tài khoản đang đăng nhập."));
            }
        }

        user.HoTen = request.HoTen.Trim();
        user.VaiTro = normalizedRole;
        user.DangHoatDong = request.DangHoatDong;

        if (!string.IsNullOrWhiteSpace(request.MatKhauMoi))
        {
            user.MatKhauHash = _passwordHasher.Hash(request.MatKhauMoi);
        }

        user.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(MapToDto(user));
    }

    /// <summary>Khóa hoặc mở khóa tài khoản người dùng.</summary>
    [HttpPatch("{id:guid}/trang-thai")]
    [ProducesResponseType<NguoiDungDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NguoiDungDetailDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateTrangThaiNguoiDungRequest request,
        CancellationToken ct)
    {
        var user = await _db.NguoiDungs
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (user is null)
        {
            return NotFound(CreateError(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng",
                $"Không tìm thấy tài khoản với Id '{id}'."));
        }

        if (!User.IsAdmin() && user.VaiTro != AppRoles.SinhVien)
        {
            return StatusCode(StatusCodes.Status403Forbidden, CreateError(
                StatusCodes.Status403Forbidden,
                "Không đủ quyền",
                "Nhân viên chỉ được khóa/mở tài khoản 'Sinh viên'."));
        }

        if (User.GetUserId() == user.Id && !request.DangHoatDong)
        {
            return BadRequest(CreateError(
                StatusCodes.Status400BadRequest,
                "Thao tác không hợp lệ",
                "Bạn không thể tự khóa tài khoản đang đăng nhập."));
        }

        user.DangHoatDong = request.DangHoatDong;
        user.NgayCapNhat = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        return Ok(MapToDto(user));
    }

    private static NguoiDungDetailDto MapToDto(NguoiDung user) => new(
        user.Id,
        user.Email,
        user.HoTen,
        user.VaiTro,
        user.DangHoatDong,
        user.HoSoSinhVien?.Id,
        user.HoSoSinhVien?.MaSinhVien,
        user.NgayTao,
        user.NgayCapNhat);

    private ApiErrorResponse CreateError(int status, string title, string message) => new(
        Status: status,
        Title: title,
        Message: message,
        TraceId: HttpContext.TraceIdentifier,
        TimestampUtc: DateTimeOffset.UtcNow);
}
