using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class HoaDon : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public Guid? HopDongId { get; set; }
    public Guid? ChiSoDienNuocId { get; set; }
    public string KyHoaDon { get; set; } = string.Empty; // YYYY-MM
    public decimal TienPhong { get; set; }
    public decimal TienDien { get; set; }
    public decimal TienNuoc { get; set; }
    public decimal PhiDichVu { get; set; }
    public decimal TongTien { get; set; }
    public DateOnly HanThanhToan { get; set; }
    public string TrangThai { get; set; } = "Chưa thanh toán";

    public HoSoSinhVien? SinhVien { get; set; }
    public HopDong? HopDong { get; set; }
    public ChiSoDienNuoc? ChiSoDienNuoc { get; set; }
    public ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
}
