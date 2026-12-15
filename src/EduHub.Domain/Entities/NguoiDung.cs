using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class NguoiDung : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string MatKhauHash { get; set; } = string.Empty;
    public string HoTen { get; set; } = string.Empty;
    public string VaiTro { get; set; } = string.Empty; // Sinh viên, Nhân viên, Quản trị viên
    public bool DangHoatDong { get; set; } = true;

    public HoSoSinhVien? HoSoSinhVien { get; set; }
    public ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
