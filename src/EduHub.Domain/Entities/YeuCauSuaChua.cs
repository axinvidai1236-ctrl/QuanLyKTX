using EduHub.Domain.Common;

namespace EduHub.Domain.Entities;

public class YeuCauSuaChua : BaseEntity
{
    public Guid SinhVienId { get; set; }
    public Guid PhongId { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string MoTa { get; set; } = string.Empty;
    public string MucDoUuTien { get; set; } = "Trung bình";
    public string TrangThai { get; set; } = "Chờ xử lý";
    public Guid? NguoiPhuTrachId { get; set; }
    public string? GhiChuXuLy { get; set; }
    public decimal ChiPhi { get; set; }
    public DateTimeOffset? ThoiGianHoanThanh { get; set; }
    public string? DanhSachAnhJson { get; set; }

    public HoSoSinhVien? SinhVien { get; set; }
    public Phong? Phong { get; set; }
    public NguoiDung? NguoiPhuTrach { get; set; }
}
