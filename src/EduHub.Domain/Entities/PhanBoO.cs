using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class PhanBoO : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public Guid GiuongId { get; set; }
    public DateOnly NgayBatDau { get; set; }
    public DateOnly? NgayKetThuc { get; set; }
    public string TrangThai { get; set; } = "Đang ở";

    public HoSoSinhVien? SinhVien { get; set; }
    public Giuong? Giuong { get; set; }
    public HopDong? HopDong { get; set; }
}
