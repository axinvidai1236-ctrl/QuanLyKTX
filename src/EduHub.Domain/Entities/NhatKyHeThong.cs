using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class NhatKyHeThong : BaseEntity
{
    public Guid? NguoiThucHienId { get; set; }
    public string HanhDong { get; set; } = string.Empty;
    public string TenBang { get; set; } = string.Empty;
    public string MaBanGhi { get; set; } = string.Empty;
    public string ChiTiet { get; set; } = string.Empty;
}
