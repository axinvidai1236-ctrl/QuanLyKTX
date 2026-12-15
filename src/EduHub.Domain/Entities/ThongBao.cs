using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class ThongBao : BaseEntity
{
    public Guid NguoiDungId { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string NoiDung { get; set; } = string.Empty;
    public string Loai { get; set; } = "Thông tin";
    public bool DaDoc { get; set; }
    public string? DuongDan { get; set; }

    public NguoiDung? NguoiDung { get; set; }
}
