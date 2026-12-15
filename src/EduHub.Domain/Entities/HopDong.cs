using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class HopDong : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public Guid PhanBoOId { get; set; }
    public string SoHopDong { get; set; } = string.Empty;
    public DateOnly NgayBatDau { get; set; }
    public DateOnly NgayKetThuc { get; set; }
    public decimal TienPhongThang { get; set; }
    public decimal TienCoc { get; set; }
    public string TrangThai { get; set; } = "Hiệu lực";

    public HoSoSinhVien? SinhVien { get; set; }
    public PhanBoO? PhanBoO { get; set; }
}
