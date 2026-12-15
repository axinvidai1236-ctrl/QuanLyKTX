using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class DonDangKy : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public Guid PhongMongMuonId { get; set; }
    public Guid? GiuongMongMuonId { get; set; }
    public string TrangThai { get; set; } = "Chờ duyệt";
    public string? GhiChu { get; set; }
    public string? LyDoTuChoi { get; set; }
    public Guid? NguoiDuyetId { get; set; }
    public DateTimeOffset? ThoiGianDuyet { get; set; }

    public HoSoSinhVien? SinhVien { get; set; }
    public Phong? PhongMongMuon { get; set; }
    public Giuong? GiuongMongMuon { get; set; }
    public NguoiDung? NguoiDuyet { get; set; }
}
