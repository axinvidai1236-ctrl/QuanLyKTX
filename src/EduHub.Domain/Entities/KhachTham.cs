using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class KhachTham : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public string HoTenKhach { get; set; } = string.Empty;
    public string? SoDienThoaiKhach { get; set; }
    public string? SoCccd { get; set; }
    public string MucDich { get; set; } = string.Empty;
    public DateTimeOffset ThoiGianVao { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ThoiGianRa { get; set; }
    public Guid? NguoiGhiNhanId { get; set; }

    public HoSoSinhVien? SinhVien { get; set; }
    public NguoiDung? NguoiGhiNhan { get; set; }
}
