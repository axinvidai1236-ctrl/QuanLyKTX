using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using EduHub.Application.Common;

namespace EduHub.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static bool IsAdmin(this ClaimsPrincipal user) =>
        user.IsInRole(AppRoles.QuanTriVien);

    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole(AppRoles.NhanVien);

    public static bool IsManager(this ClaimsPrincipal user) =>
        user.IsAdmin() || user.IsStaff();
}
