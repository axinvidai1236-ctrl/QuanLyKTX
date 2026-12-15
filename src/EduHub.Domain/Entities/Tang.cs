using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class Tang : BaseEntity
{
    public Guid ToaNhaId { get; set; }
    public int SoTang { get; set; }
    public string? TenTang { get; set; }

    public ToaNha? ToaNha { get; set; }
    public ICollection<Phong> Phongs { get; set; } = new List<Phong>();
}
