using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EduHub.Infrastructure.Security;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;

    public JwtTokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public JwtTokenResult GenerateToken(
        NguoiDung user,
        Guid? hoSoSinhVienId = null,
        string? maSinhVien = null)
    {
        if (string.IsNullOrWhiteSpace(_options.Key) || Encoding.UTF8.GetByteCount(_options.Key) < 32)
        {
            throw new InvalidOperationException("Cấu hình Jwt:Key chưa hợp lệ (phải dài tối thiểu 32 byte).");
        }

        var now = DateTimeOffset.UtcNow;
        var expiryMinutes = _options.ExpiryMinutes > 0 ? _options.ExpiryMinutes : 120;
        var expiresAt = now.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.HoTen),
            new(ClaimTypes.Role, user.VaiTro),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (hoSoSinhVienId.HasValue)
        {
            claims.Add(new Claim("ho_so_sinh_vien_id", hoSoSinhVienId.Value.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(maSinhVien))
        {
            claims.Add(new Claim("ma_sinh_vien", maSinhVien));
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var encodedToken = new JwtSecurityTokenHandler().WriteToken(token);
        return new JwtTokenResult(encodedToken, expiresAt);
    }
}
