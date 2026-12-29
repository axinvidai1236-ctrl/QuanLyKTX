using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class Phong : BaseEntity
{
    public Guid TangId { get; set; }
    public string MaPhong { get; set; } = string.Empty;
    public string LoaiPhong { get; set; } = string.Empty; // Tiêu chuẩn, Dịch vụ
    public int SucChua { get; set; }
    public decimal GiaThueThang { get; set; }
    public string TrangThai { get; set; } = "Còn trống";

    public Tang? Tang { get; set; }
    public ICollection<Giuong> Giuongs { get; set; } = new List<Giuong>();
}
