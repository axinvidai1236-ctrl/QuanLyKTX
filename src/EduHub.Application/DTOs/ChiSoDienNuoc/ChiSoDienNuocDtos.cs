using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.ChiSoDienNuoc;

public sealed record ChiSoDienNuocDetailDto(
    Guid Id,
    Guid PhongId,
    string MaPhong,
    string? TenToaNha,
    int? SoTang,
    string KyTinhTien,
    int ChiSoDienCu,
    int ChiSoDienMoi,
    int SoDienTieuThu,
    decimal DonGiaDien,
    decimal ThanhTienDien,
    int ChiSoNuocCu,
    int ChiSoNuocMoi,
    int SoNuocTieuThu,
    decimal DonGiaNuoc,
    decimal ThanhTienNuoc,
    decimal TongTienDienNuoc,
    Guid NguoiGhiId,
    string? NguoiGhi,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record GoiYChiSoCuDto(
    Guid PhongId,
    string MaPhong,
    string KyTinhTien,
    string? KyTruoc,
    int ChiSoDienCuGoiY,
    int ChiSoNuocCuGoiY,
    decimal DonGiaDienHienTai,
    decimal DonGiaNuocHienTai);

public sealed class CreateChiSoDienNuocRequest
{
    [Required(ErrorMessage = "PhongId không được để trống.")]
    public Guid PhongId { get; set; }

    [Required(ErrorMessage = "Kỳ tính tiền không được để trống.")]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Kỳ tính tiền phải có định dạng YYYY-MM.")]
    public string KyTinhTien { get; set; } = string.Empty;

    /// <summary>Chỉ dùng khi phòng chưa có kỳ trước; nếu có kỳ trước hệ thống tự lấy chỉ số cũ.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số điện cũ phải >= 0.")]
    public int? ChiSoDienCu { get; set; }

    [Required(ErrorMessage = "Chỉ số điện mới không được để trống.")]
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số điện mới phải >= 0.")]
    public int ChiSoDienMoi { get; set; }

    /// <summary>Chỉ dùng khi phòng chưa có kỳ trước; nếu có kỳ trước hệ thống tự lấy chỉ số cũ.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số nước cũ phải >= 0.")]
    public int? ChiSoNuocCu { get; set; }

    [Required(ErrorMessage = "Chỉ số nước mới không được để trống.")]
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số nước mới phải >= 0.")]
    public int ChiSoNuocMoi { get; set; }
}

public sealed class UpdateChiSoDienNuocRequest
{
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số điện cũ phải >= 0.")]
    public int? ChiSoDienCu { get; set; }

    [Required(ErrorMessage = "Chỉ số điện mới không được để trống.")]
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số điện mới phải >= 0.")]
    public int ChiSoDienMoi { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số nước cũ phải >= 0.")]
    public int? ChiSoNuocCu { get; set; }

    [Required(ErrorMessage = "Chỉ số nước mới không được để trống.")]
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số nước mới phải >= 0.")]
    public int ChiSoNuocMoi { get; set; }
}
