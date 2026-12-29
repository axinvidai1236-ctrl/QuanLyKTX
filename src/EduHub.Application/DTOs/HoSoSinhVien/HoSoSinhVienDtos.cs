using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.HoSoSinhVien;

public sealed record HoSoSinhVienDetailDto(
    Guid Id,
    Guid NguoiDungId,
    string Email,
    string HoTen,
    string VaiTro,
    bool DangHoatDong,
    string MaSinhVien,
    DateOnly? NgaySinh,
    string GioiTinh,
    string SoDienThoai,
    string Khoa,
    string Lop,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateHoSoSinhVienRequest
{
    [Required(ErrorMessage = "NguoiDungId không được để trống.")]
    public Guid NguoiDungId { get; set; }

    [Required(ErrorMessage = "Mã sinh viên không được để trống.")]
    [MaxLength(50, ErrorMessage = "Mã sinh viên tối đa 50 ký tự.")]
    public string MaSinhVien { get; set; } = string.Empty;

    public DateOnly? NgaySinh { get; set; }

    [Required(ErrorMessage = "Giới tính không được để trống.")]
    [MaxLength(10, ErrorMessage = "Giới tính tối đa 10 ký tự.")]
    public string GioiTinh { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại không được để trống.")]
    [MaxLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Khoa không được để trống.")]
    [MaxLength(150, ErrorMessage = "Khoa tối đa 150 ký tự.")]
    public string Khoa { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lớp không được để trống.")]
    [MaxLength(50, ErrorMessage = "Lớp tối đa 50 ký tự.")]
    public string Lop { get; set; } = string.Empty;
}

public sealed class UpdateHoSoSinhVienRequest
{
    [Required(ErrorMessage = "Mã sinh viên không được để trống.")]
    [MaxLength(50, ErrorMessage = "Mã sinh viên tối đa 50 ký tự.")]
    public string MaSinhVien { get; set; } = string.Empty;

    public DateOnly? NgaySinh { get; set; }

    [Required(ErrorMessage = "Giới tính không được để trống.")]
    [MaxLength(10, ErrorMessage = "Giới tính tối đa 10 ký tự.")]
    public string GioiTinh { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại không được để trống.")]
    [MaxLength(20, ErrorMessage = "Số điện thoại tối đa 20 ký tự.")]
    public string SoDienThoai { get; set; } = string.Empty;

    [Required(ErrorMessage = "Khoa không được để trống.")]
    [MaxLength(150, ErrorMessage = "Khoa tối đa 150 ký tự.")]
    public string Khoa { get; set; } = string.Empty;

    [Required(ErrorMessage = "Lớp không được để trống.")]
    [MaxLength(50, ErrorMessage = "Lớp tối đa 50 ký tự.")]
    public string Lop { get; set; } = string.Empty;
}
