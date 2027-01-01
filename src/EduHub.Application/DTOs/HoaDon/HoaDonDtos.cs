using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.HoaDon;

public static class HoaDonTrangThai
{
    public const string ChuaThanhToan = "Chưa thanh toán";
    public const string DaThanhToan = "Đã thanh toán";
    public const string QuaHan = "Quá hạn";
    public const string DaHuy = "Đã hủy";

    public static readonly IReadOnlyList<string> All =
    [
        ChuaThanhToan,
        DaThanhToan,
        QuaHan,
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

public sealed record HoaDonDetailDto(
    Guid Id,
    Guid SinhVienId,
    string Email,
    string HoTen,
    string? MaSinhVien,
    Guid? HopDongId,
    string? SoHopDong,
    Guid? ChiSoDienNuocId,
    string? MaPhong,
    string KyHoaDon,
    decimal TienPhong,
    decimal TienDien,
    decimal TienNuoc,
    decimal PhiDichVu,
    decimal TongTien,
    DateOnly HanThanhToan,
    string TrangThai,
    int? SoNguoiChiaDienNuoc,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateHoaDonRequest
{
    [Required(ErrorMessage = "SinhVienId không được để trống.")]
    public Guid SinhVienId { get; set; }

    [Required(ErrorMessage = "Kỳ hóa đơn không được để trống.")]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Kỳ hóa đơn phải có định dạng YYYY-MM.")]
    public string KyHoaDon { get; set; } = string.Empty;

    /// <summary>Tùy chọn; nếu bỏ trống hệ thống tự lấy hợp đồng đang hiệu lực của sinh viên.</summary>
    public Guid? HopDongId { get; set; }

    /// <summary>Tùy chọn; nếu bỏ trống hệ thống tự tìm chỉ số điện nước theo phòng & kỳ.</summary>
    public Guid? ChiSoDienNuocId { get; set; }

    /// <summary>Tùy chọn ghi đè tiền phòng (>= 0).</summary>
    [Range(0, double.MaxValue, ErrorMessage = "Tiền phòng phải >= 0.")]
    public decimal? TienPhong { get; set; }

    /// <summary>Tùy chọn ghi đè phí dịch vụ (>= 0); mặc định lấy từ CauHinhHeThong.</summary>
    [Range(0, double.MaxValue, ErrorMessage = "Phí dịch vụ phải >= 0.")]
    public decimal? PhiDichVu { get; set; }

    /// <summary>Tùy chọn ghi đè hạn thanh toán; mặc định = hôm nay + SoNgayHanHoaDon trong cấu hình.</summary>
    public DateOnly? HanThanhToan { get; set; }
}

public sealed class UpdateTrangThaiHoaDonRequest
{
    [Required(ErrorMessage = "Trạng thái không được để trống.")]
    [MaxLength(25, ErrorMessage = "Trạng thái tối đa 25 ký tự.")]
    public string TrangThai { get; set; } = string.Empty;
}
