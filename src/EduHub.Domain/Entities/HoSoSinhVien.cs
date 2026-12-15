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
    public ICollection<DonDangKy> DonDangKys { get; set; } = new List<DonDangKy>();
    public ICollection<PhanBoO> PhanBoOs { get; set; } = new List<PhanBoO>();
    public ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();
    public ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();
    public ICollection<YeuCauSuaChua> YeuCauSuaChuas { get; set; } = new List<YeuCauSuaChua>();
    public ICollection<YeuCauChuyenPhong> YeuCauChuyenPhongs { get; set; } = new List<YeuCauChuyenPhong>();
    public ICollection<KhachTham> KhachThams { get; set; } = new List<KhachTham>();
    public ICollection<NhatKyRaVao> NhatKyRaVaos { get; set; } = new List<NhatKyRaVao>();
}
