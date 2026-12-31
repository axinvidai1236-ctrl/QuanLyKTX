using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.YeuCauSuaChua;

public static class YeuCauSuaChuaTrangThai
{
    public const string ChoXuLy = "Chờ xử lý";
    public const string DangXuLy = "Đang xử lý";
    public const string HoanThanh = "Hoàn thành";
    public const string DaHuy = "Đã hủy";

    public static readonly IReadOnlyList<string> All =
    [
        ChoXuLy,
        DangXuLy,
        HoanThanh,
        DaHuy
    ];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        foreach (var valid in All)
        {
            if (string.Equals(trimmed, valid, StringComparison.OrdinalIgnoreCase))
            {
                normalized = valid;
                return true;
            }
        }

        return false;
    }
}

public static class YeuCauSuaChuaMucDo
{
    public const string Thap = "Thấp";
    public const string TrungBinh = "Trung bình";
    public const string Cao = "Cao";

    public static readonly IReadOnlyList<string> All = [Thap, TrungBinh, Cao];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            normalized = TrungBinh;
            return true;
        }

        var trimmed = value.Trim();
        foreach (var valid in All)
        {
            if (string.Equals(trimmed, valid, StringComparison.OrdinalIgnoreCase))
            {
                normalized = valid;
                return true;
            }
        }

        return false;
    }
}

public sealed record YeuCauSuaChuaDetailDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string TenSinhVien,
    Guid PhongId,
    string? MaPhong,
    string TieuDe,
    string MoTa,
    string MucDoUuTien,
    string TrangThai,
    Guid? NguoiPhuTrachId,
    string? NguoiPhuTrach,
    string? GhiChuXuLy,
    decimal ChiPhi,
    DateTimeOffset? ThoiGianHoanThanh,
    string? DanhSachAnhJson,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateYeuCauSuaChuaRequest
{
    [Required(ErrorMessage = "PhongId không được để trống.")]
    public Guid PhongId { get; set; }

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mô tả không được để trống.")]
    public string MoTa { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Mức độ ưu tiên tối đa 20 ký tự.")]
    public string? MucDoUuTien { get; set; }

    public string? DanhSachAnhJson { get; set; }
}

public sealed class XuLyYeuCauSuaChuaRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    [MaxLength(20, ErrorMessage = "Trạng thái tối đa 20 ký tự.")]
    public string TrangThai { get; set; } = string.Empty;

    [Range(0, double.MaxValue, ErrorMessage = "Chi phí phải >= 0.")]
    public decimal? ChiPhi { get; set; }

    [MaxLength(1000, ErrorMessage = "Ghi chú xử lý tối đa 1000 ký tự.")]
    public string? GhiChuXuLy { get; set; }
}
