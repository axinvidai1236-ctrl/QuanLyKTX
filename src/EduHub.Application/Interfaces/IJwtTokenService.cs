using EduHub.Domain.Entities;

namespace EduHub.Application.Interfaces;

public sealed record JwtTokenResult(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);

public interface IJwtTokenService
{
    JwtTokenResult GenerateToken(
        NguoiDung user,
        Guid? hoSoSinhVienId = null,
        string? maSinhVien = null);
}
