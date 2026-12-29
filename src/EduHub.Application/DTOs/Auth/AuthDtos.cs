using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.Auth;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Email không được để trống.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [MaxLength(200, ErrorMessage = "Email tối đa 200 ký tự.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu không được để trống.")]
    public string MatKhau { get; set; } = string.Empty;
}

public sealed record CurrentUserDto(
    Guid Id,
    string Email,
    string HoTen,
    string VaiTro,
    bool DangHoatDong,
    Guid? HoSoSinhVienId,
    string? MaSinhVien);

public sealed record LoginResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    CurrentUserDto User);
