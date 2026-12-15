using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class NhatKyRaVao : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public DateTimeOffset ThoiGian { get; set; }
    public string Loai { get; set; } = string.Empty; // Vào / Ra
    public string Cong { get; set; } = string.Empty;
    public string KetQua { get; set; } = string.Empty;
    public string? DuLieuGoc { get; set; }

    public HoSoSinhVien? SinhVien { get; set; }
}
