using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.KhachTham;

public sealed record KhachThamDetailDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string TenSinhVien,
    string HoTenKhach,
    string? SoDienThoaiKhach,
    string? SoCccd,
    string MucDich,
    DateTimeOffset ThoiGianVao,
    DateTimeOffset? ThoiGianRa,
    Guid? NguoiGhiNhanId,
    string? NguoiGhiNhan,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateKhachThamRequest
{
    [Required(ErrorMessage = "SinhVienId không được để trống.")]
    public Guid SinhVienId { get; set; }

    [Required(ErrorMessage = "Họ tên khách không được để trống.")]
    [MaxLength(200, ErrorMessage = "Họ tên khách tối đa 200 ký tự.")]
    public string HoTenKhach { get; set; } = string.Empty;

    [MaxLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string? SoDienThoaiKhach { get; set; }

    [MaxLength(30, ErrorMessage = "Số CCCD tối đa 30 ký tự.")]
    public string? SoCccd { get; set; }

    [Required(ErrorMessage = "Mục đích không được để trống.")]
    [MaxLength(300, ErrorMessage = "Mục đích tối đa 300 ký tự.")]
    public string MucDich { get; set; } = string.Empty;

    /// <summary>Tùy chọn; mặc định lấy thời điểm hiện tại.&lt;/summary&gt;
    public DateTimeOffset? ThoiGianVao { get; set; }
}

public sealed class CheckOutKhachThamRequest
{
    /// <summary>Tùy chọn; mặc định lấy thời điểm hiện tại.&lt;/summary&gt;
    public DateTimeOffset? ThoiGianRa { get; set; }
}
