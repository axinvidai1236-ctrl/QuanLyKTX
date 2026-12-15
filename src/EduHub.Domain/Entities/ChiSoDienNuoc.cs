using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class ChiSoDienNuoc : BaseEntity
{
    public Guid PhongId { get; set; }
    public string KyTinhTien { get; set; } = string.Empty; // YYYY-MM
    public int ChiSoDienCu { get; set; }
    public int ChiSoDienMoi { get; set; }
    public int SoDienTieuThu { get; set; }
    public decimal DonGiaDien { get; set; }
    public int ChiSoNuocCu { get; set; }
    public int ChiSoNuocMoi { get; set; }
    public int SoNuocTieuThu { get; set; }
    public decimal DonGiaNuoc { get; set; }
    public Guid NguoiGhiId { get; set; }

    public Phong? Phong { get; set; }
    public NguoiDung? NguoiGhi { get; set; }
}
