using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.ThanhToan;

public static class ThanhToanTrangThai
{
    public const string ChoXacNhan = "Chờ xác nhận";
    public const string DaXacNhan = "Đã xác nhận";
    public const string ThatBai = "Thất bại";

    public static readonly IReadOnlyList<string> All =
    [
        ChoXacNhan,
        DaXacNhan,
        ThatBai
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

public sealed record ThanhToanDetailDto(
    Guid Id,
    Guid HoaDonId,
    string KyHoaDon,
    Guid SinhVienId,
    string? MaSinhVien,
    string TenSinhVien,
    decimal SoTien,
    string PhuongThuc,
    string TrangThai,
    string? MaGiaoDich,
    string? GhiChu,
    string? VietQrUrl,
    DateTimeOffset? ThoiGianThanhToan,
    Guid? NguoiXacNhanId,
    string? NguoiXacNhan,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateThanhToanRequest
{
    [Required(ErrorMessage = "HoaDonId không được để trống.")]
    public Guid HoaDonId { get; set; }

    /// <summary>Tùy chọn; mặc định bằng số tiền còn phải thanh toán của hóa đơn.</summary>
    [Range(0.01, double.MaxValue, ErrorMessage = "Số tiền thanh toán phải lớn hơn 0.")]
    public decimal? SoTien { get; set; }

    [MaxLength(25, ErrorMessage = "Phương thức tối đa 25 ký tự.")]
    public string? PhuongThuc { get; set; }

    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public sealed class XacNhanThanhToanRequest
{
    [MaxLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? GhiChu { get; set; }
}

public sealed class TuChoiThanhToanRequest
{
    [Required(ErrorMessage = "Lý do từ chối không được để trống.")]
    [MaxLength(500, ErrorMessage = "Lý do từ chối tối đa 500 ký tự.")]
    public string LyDoTuChoi { get; set; } = string.Empty;
}
