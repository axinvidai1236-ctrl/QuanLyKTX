using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class CauHinhHeThong : BaseEntity
{
    public decimal DonGiaDien { get; set; } = 3500.00m;
    public decimal DonGiaNuoc { get; set; } = 15000.00m;
    public decimal PhiDichVuMoiSv { get; set; } = 50000.00m;
    public decimal SoThangDatCoc { get; set; } = 1.00m;
    public int SoThangHopDong { get; set; } = 6;
    public int SoNgayHanHoaDon { get; set; } = 7;
    public string? TenNganHang { get; set; }
    public string? SoTaiKhoan { get; set; }
    public string? TenChuTaiKhoan { get; set; }
    public string? SoDienThoaiHoTro { get; set; }
}
