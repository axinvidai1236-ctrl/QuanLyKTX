using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.NguoiDung;

public sealed record NguoiDungDetailDto(
    Guid Id,
    string Email,
    string HoTen,
    string VaiTro,
    bool DangHoatDong,
    Guid? HoSoSinhVienId,
    string? MaSinhVien,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateNguoiDungRequest
{
    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [MaxLength(200, ErrorMessage = "Email tối đa 200 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu không được để trống.")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự.")]
    [MaxLength(100, ErrorMessage = "Mật khẩu tối đa 100 ký tự.")]
    public string MatKhau { get; set; } = string.Empty;

    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [MaxLength(200, ErrorMessage = "Họ tên tối đa 200 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò không được để trống.")]
    [MaxLength(20, ErrorMessage = "Vai trò tối đa 20 ký tự.")]
    public string VaiTro { get; set; } = string.Empty;

    public bool DangHoatDong { get; set; } = true;
}

public sealed class UpdateNguoiDungRequest
{
    [Required(ErrorMessage = "Họ tên không được để trống.")]
    [MaxLength(200, ErrorMessage = "Họ tên tối đa 200 ký tự.")]
    public string HoTen { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vai trò không được để trống.")]
    [MaxLength(20, ErrorMessage = "Vai trò tối đa 20 ký tự.")]
    public string VaiTro { get; set; } = string.Empty;

    public bool DangHoatDong { get; set; } = true;

    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự.")]
    [MaxLength(100, ErrorMessage = "Mật khẩu mới tối đa 100 ký tự.")]
    public string? MatKhauMoi { get; set; }
}

public sealed class UpdateTrangThaiNguoiDungRequest
{
    public bool DangHoatDong { get; set; }
}
