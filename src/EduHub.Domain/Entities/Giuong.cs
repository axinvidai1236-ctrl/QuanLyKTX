using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class Giuong : BaseEntity
{
    public Guid PhongId { get; set; }
    public string MaGiuong { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "Trống";

    public Phong? Phong { get; set; }
    public ICollection<PhanBoO> PhanBoOs { get; set; } = new List<PhanBoO>();
}
