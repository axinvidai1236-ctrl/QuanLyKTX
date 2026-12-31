using EduHub.API.Extensions;
using EduHub.Application.Common;
using EduHub.Application.DTOs.Auth;
using EduHub.Application.DTOs.Common;
using EduHub.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EduHub.API.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly IEduHubDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(
        IEduHubDbContext db,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
    }

    /// <summary>Đăng nhập bằng email và mật khẩu để nhận JWT access token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken ct)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Email.ToLower() == normalizedEmail, ct);

        if (user is null || !_passwordHasher.Verify(request.MatKhau, user.MatKhauHash))
        {
            return Unauthorized(new ApiErrorResponse(
                Status: StatusCodes.Status401Unauthorized,
                Title: "Đăng nhập thất bại",
                Message: "Email hoặc mật khẩu không chính xác.",
                TraceId: HttpContext.TraceIdentifier,
                TimestampUtc: DateTimeOffset.UtcNow));
        }

        if (!user.DangHoatDong)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse(
                Status: StatusCodes.Status403Forbidden,
                Title: "Tài khoản bị khóa",
                Message: "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.",
                TraceId: HttpContext.TraceIdentifier,
                TimestampUtc: DateTimeOffset.UtcNow));
        }

        var token = _jwtTokenService.GenerateToken(
            user,
            user.HoSoSinhVien?.Id,
            user.HoSoSinhVien?.MaSinhVien);

        var currentUser = new CurrentUserDto(
            user.Id,
            user.Email,
            user.HoTen,
            user.VaiTro,
            user.DangHoatDong,
            user.HoSoSinhVien?.Id,
            user.HoSoSinhVien?.MaSinhVien);

        return Ok(new LoginResponse(
            AccessToken: token.AccessToken,
            TokenType: "Bearer",
            ExpiresAtUtc: token.ExpiresAtUtc,
            User: currentUser));
    }

    /// <summary>Lấy thông tin người dùng hiện tại từ JWT token.</summary>
    [HttpGet("me")]
    [Authorize(Roles = AppRoles.SinhVien + "," + AppRoles.QuanLy)]
    [ProducesResponseType<CurrentUserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CurrentUserDto>> GetMe(CancellationToken ct)
    {
        var userId = User.GetUserId();
        if (!userId.HasValue)
        {
            return Unauthorized(new ApiErrorResponse(
                Status: StatusCodes.Status401Unauthorized,
                Title: "Chưa xác thực",
                Message: "Token không chứa định danh người dùng hợp lệ.",
                TraceId: HttpContext.TraceIdentifier,
                TimestampUtc: DateTimeOffset.UtcNow));
        }

        var user = await _db.NguoiDungs
            .AsNoTracking()
            .Include(x => x.HoSoSinhVien)
            .FirstOrDefaultAsync(x => x.Id == userId.Value, ct);

        if (user is null)
        {
            return Unauthorized(new ApiErrorResponse(
                Status: StatusCodes.Status401Unauthorized,
                Title: "Tài khoản không tồn tại",
                Message: "Không tìm thấy tài khoản tương ứng với token hiện tại.",
                TraceId: HttpContext.TraceIdentifier,
                TimestampUtc: DateTimeOffset.UtcNow));
        }

        if (!user.DangHoatDong)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse(
                Status: StatusCodes.Status403Forbidden,
                Title: "Tài khoản bị khóa",
                Message: "Tài khoản của bạn đã bị khóa.",
                TraceId: HttpContext.TraceIdentifier,
                TimestampUtc: DateTimeOffset.UtcNow));
        }

        return Ok(new CurrentUserDto(
            user.Id,
            user.Email,
            user.HoTen,
            user.VaiTro,
            user.DangHoatDong,
            user.HoSoSinhVien?.Id,
            user.HoSoSinhVien?.MaSinhVien));
    }
}
