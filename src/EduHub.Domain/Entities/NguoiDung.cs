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
    public ICollection<DonDangKy> DonDangKys { get; set; } = new List<DonDangKy>();
    public ICollection<PhanBoO> PhanBoOs { get; set; } = new List<PhanBoO>();
    public ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();
    public ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();
    public ICollection<YeuCauSuaChua> YeuCauSuaChuas { get; set; } = new List<YeuCauSuaChua>();
    public ICollection<YeuCauChuyenPhong> YeuCauChuyenPhongs { get; set; } = new List<YeuCauChuyenPhong>();
    public ICollection<KhachTham> KhachThams { get; set; } = new List<KhachTham>();
    public ICollection<NhatKyRaVao> NhatKyRaVaos { get; set; } = new List<NhatKyRaVao>();
    public ICollection<ThongBao> ThongBaos { get; set; } = new List<ThongBao>();
}
