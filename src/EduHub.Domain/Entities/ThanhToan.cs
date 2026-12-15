using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class ThanhToan : BaseEntity
{
    public Guid HoaDonId { get; set; }
    public decimal SoTien { get; set; }
    public string PhuongThuc { get; set; } = string.Empty;
    public string TrangThai { get; set; } = "Chờ xác nhận";
    public string? MaGiaoDich { get; set; }
    public string? GhiChu { get; set; }
    public DateTimeOffset? ThoiGianThanhToan { get; set; }
    public Guid? NguoiXacNhanId { get; set; }

    public HoaDon? HoaDon { get; set; }
    public NguoiDung? NguoiXacNhan { get; set; }
}
