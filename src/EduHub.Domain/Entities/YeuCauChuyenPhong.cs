using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class YeuCauChuyenPhong : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public Guid PhanBoHienTaiId { get; set; }
    public string LoaiYeuCau { get; set; } = string.Empty;
    public Guid? PhongMongMuonId { get; set; }
    public Guid? GiuongMongMuonId { get; set; }
    public DateOnly NgayMongMuon { get; set; }
    public string? LyDo { get; set; }
    public string TrangThai { get; set; } = "Chờ duyệt";
    public string? GhiChuDuyet { get; set; }
    public Guid? NguoiDuyetId { get; set; }
    public DateTimeOffset? ThoiGianDuyet { get; set; }

    public HoSoSinhVien? SinhVien { get; set; }
    public PhanBoO? PhanBoHienTai { get; set; }
    public Phong? PhongMongMuon { get; set; }
    public Giuong? GiuongMongMuon { get; set; }
    public NguoiDung? NguoiDuyet { get; set; }
}
