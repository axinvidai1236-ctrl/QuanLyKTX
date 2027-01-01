namespace EduHub.Application.Interfaces;

/// <summary>Cung cấp định danh người dùng hiện tại cho việc ghi nhật ký hệ thống.</summary>
public interface IAuditActor
{
    Guid? UserId { get; }
}
