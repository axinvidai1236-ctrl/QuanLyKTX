using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.ThongBao;

public static class ThongBaoLoai
{
    public const string ThongTin = "Thông tin";
    public const string ThanhCong = "Thành công";
    public const string CanhBao = "Cảnh báo";
    public const string Loi = "Lỗi";

    public static readonly IReadOnlyList<string> All =
    [
        ThongTin,
        ThanhCong,
        CanhBao,
        Loi
    ];

    public static bool TryNormalize(string? value, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            normalized = ThongTin;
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

public sealed record ThongBaoDetailDto(
    Guid Id,
    Guid NguoiDungId,
    string? MaSinhVien,
    string TenNguoiNhan,
    string EmailNguoiNhan,
    string TieuDe,
    string NoiDung,
    string Loai,
    bool DaDoc,
    string? DuongDan,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateThongBaoRequest
{
    [Required(ErrorMessage = "NguoiDungId không được để trống.")]
    public Guid NguoiDungId { get; set; }

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung không được để trống.")]
    [MaxLength(1000, ErrorMessage = "Nội dung tối đa 1000 ký tự.")]
    public string NoiDung { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Loại thông báo tối đa 20 ký tự.")]
    public string? Loai { get; set; }

    public string? DuongDan { get; set; }
}

public sealed class CreateManyThongBaoRequest
{
    [Required(ErrorMessage = "Danh sách người nhận không được để trống.")]
    [MinLength(1, ErrorMessage = "Cần chọn ít nhất một người nhận.")]
    public List<Guid> NguoiDungIds { get; set; } = [];

    [Required(ErrorMessage = "Tiêu đề không được để trống.")]
    [MaxLength(200, ErrorMessage = "Tiêu đề tối đa 200 ký tự.")]
    public string TieuDe { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nội dung không được để trống.")]
    [MaxLength(1000, ErrorMessage = "Nội dung tối đa 1000 ký tự.")]
    public string NoiDung { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Loại thông báo tối đa 20 ký tự.")]
    public string? Loai { get; set; }

    public string? DuongDan { get; set; }
}
