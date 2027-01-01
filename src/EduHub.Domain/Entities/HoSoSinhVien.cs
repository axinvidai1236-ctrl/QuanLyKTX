using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class HoSoSinhVien : BaseEntity
{
    public Guid NguoiDungId { get; set; }
    public string MaSinhVien { get; set; } = string.Empty;
    public DateOnly? NgaySinh { get; set; }
    public string GioiTinh { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string Khoa { get; set; } = string.Empty;
    public string Lop { get; set; } = string.Empty;

    public NguoiDung? NguoiDung { get; set; }
}
