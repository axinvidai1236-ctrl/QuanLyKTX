using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class ToaNha : BaseEntity
{
    public string MaToaNha { get; set; } = string.Empty;
    public string TenToaNha { get; set; } = string.Empty;
    public string? DiaChi { get; set; }
    public bool DangHoatDong { get; set; } = true;

    public ICollection<Tang> Tangs { get; set; } = new List<Tang>();
}
