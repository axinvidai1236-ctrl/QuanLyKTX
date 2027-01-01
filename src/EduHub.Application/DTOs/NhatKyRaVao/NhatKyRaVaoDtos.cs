using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.NhatKyRaVao;

public static class NhatKyRaVaoLoai
{
    public const string Vao = "Vào";
    public const string Ra = "Ra";

    public static readonly IReadOnlyList<string> All = [Vao, Ra];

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

public sealed record NhatKyRaVaoDetailDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string TenSinhVien,
    DateTimeOffset ThoiGian,
    string Loai,
    string Cong,
    string KetQua,
    string? DuLieuGoc,
    DateTimeOffset NgayTao);

public sealed class CreateNhatKyRaVaoRequest
{
    [Required(ErrorMessage = "SinhVienId không được để trống.")]
    public Guid SinhVienId { get; set; }

    [Required(ErrorMessage = "Loại không được để trống (Vào / Ra).")]
    [MaxLength(10, ErrorMessage = "Loại tối đa 10 ký tự.")]
    public string Loai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Cổng không được để trống.")]
    [MaxLength(100, ErrorMessage = "Cổng tối đa 100 ký tự.")]
    public string Cong { get; set; } = string.Empty;

    [MaxLength(100, ErrorMessage = "Kết quả tối đa 100 ký tự.")]
    public string? KetQua { get; set; }

    public string? DuLieuGoc { get; set; }

    /// <summary>Tùy chọn; mặc định lấy thời điểm hiện tại.&lt;/summary&gt;
    public DateTimeOffset? ThoiGian { get; set; }
}
