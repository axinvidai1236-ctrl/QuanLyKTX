using EduHub.API.Extensions;
using EduHub.Application.Interfaces;

namespace EduHub.API.Services;

/// <summary>Đọc người thực hiện từ HttpContext hiện tại (an toàn với scoped DbContext).</summary>
public sealed class HttpContextAuditActor(IHttpContextAccessor accessor) : IAuditActor
{
    public Guid? UserId => accessor.HttpContext?.User.GetUserId();
}
