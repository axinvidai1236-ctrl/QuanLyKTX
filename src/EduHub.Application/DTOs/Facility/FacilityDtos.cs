using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.Facility;

public static class FacilityConstants
{
    public static readonly string[] AllowedRoomTypes = ["4 giường", "6 giường", "8 giường"];
    public static readonly int[] AllowedRoomCapacities = [4, 6, 8];
    public static readonly string[] AllowedRoomStatuses = ["Còn trống", "Đã đầy", "Bảo trì", "Ngưng hoạt động"];
    public static readonly string[] AllowedBedStatuses = ["Trống", "Đang ở", "Đã đặt trước", "Không khả dụng"];
    public const string ActiveOccupancyStatus = "Đang ở";
}

// ---------- Tòa nhà ----------
public sealed record ToaNhaResponse(
    Guid Id,
    string MaToaNha,
    string TenToaNha,
    string? DiaChi,
    bool DangHoatDong,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record CreateToaNhaRequest(
    [param: Required(ErrorMessage = "Mã tòa nhà là bắt buộc.")]
    [param: MaxLength(20, ErrorMessage = "Mã tòa nhà tối đa 20 ký tự.")]
    string MaToaNha,
    [param: Required(ErrorMessage = "Tên tòa nhà là bắt buộc.")]
    [param: MaxLength(200, ErrorMessage = "Tên tòa nhà tối đa 200 ký tự.")]
    string TenToaNha,
    string? DiaChi = null,
    bool DangHoatDong = true);

public sealed record UpdateToaNhaRequest(
    [param: Required(ErrorMessage = "Mã tòa nhà là bắt buộc.")]
    [param: MaxLength(20, ErrorMessage = "Mã tòa nhà tối đa 20 ký tự.")]
    string MaToaNha,
    [param: Required(ErrorMessage = "Tên tòa nhà là bắt buộc.")]
    [param: MaxLength(200, ErrorMessage = "Tên tòa nhà tối đa 200 ký tự.")]
    string TenToaNha,
    string? DiaChi = null,
    bool DangHoatDong = true);

// ---------- Tầng ----------
public sealed record TangResponse(
    Guid Id,
    Guid ToaNhaId,
    string? MaToaNha,
    string? TenToaNha,
    int SoTang,
    string? TenTang,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record CreateTangRequest(
    [param: Required] Guid ToaNhaId,
    [param: Range(1, int.MaxValue, ErrorMessage = "Số tầng phải lớn hơn 0.")] int SoTang,
    [param: MaxLength(100, ErrorMessage = "Tên tầng tối đa 100 ký tự.")] string? TenTang = null);

public sealed record UpdateTangRequest(
    [param: Required] Guid ToaNhaId,
    [param: Range(1, int.MaxValue, ErrorMessage = "Số tầng phải lớn hơn 0.")] int SoTang,
    [param: MaxLength(100, ErrorMessage = "Tên tầng tối đa 100 ký tự.")] string? TenTang = null);

// ---------- Phòng ----------
public sealed record PhongResponse(
    Guid Id,
    Guid TangId,
    Guid? ToaNhaId,
    string? MaToaNha,
    string? TenToaNha,
    int? SoTang,
    string MaPhong,
    string LoaiPhong,
    int SucChua,
    decimal GiaThueThang,
    string TrangThai,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record CreatePhongRequest(
    [param: Required] Guid TangId,
    [param: Required(ErrorMessage = "Mã phòng là bắt buộc.")]
    [param: MaxLength(30, ErrorMessage = "Mã phòng tối đa 30 ký tự.")]
    string MaPhong,
    [param: Required(ErrorMessage = "Loại phòng là bắt buộc.")]
    [param: MaxLength(20)]
    string LoaiPhong,
    [param: Range(1, int.MaxValue, ErrorMessage = "Sức chứa phải lớn hơn 0.")]
    int SucChua,
    [param: Range(0, double.MaxValue, ErrorMessage = "Giá thuê tháng phải >= 0.")]
    decimal GiaThueThang,
    string TrangThai = "Còn trống");

public sealed record UpdatePhongRequest(
    [param: Required] Guid TangId,
    [param: Required(ErrorMessage = "Mã phòng là bắt buộc.")]
    [param: MaxLength(30, ErrorMessage = "Mã phòng tối đa 30 ký tự.")]
    string MaPhong,
    [param: Required(ErrorMessage = "Loại phòng là bắt buộc.")]
    [param: MaxLength(20)]
    string LoaiPhong,
    [param: Range(1, int.MaxValue, ErrorMessage = "Sức chứa phải lớn hơn 0.")]
    int SucChua,
    [param: Range(0, double.MaxValue, ErrorMessage = "Giá thuê tháng phải >= 0.")]
    decimal GiaThueThang,
    string TrangThai = "Còn trống");

// ---------- Giường ----------
public sealed record GiuongResponse(
    Guid Id,
    Guid PhongId,
    string? MaPhong,
    string MaGiuong,
    string TrangThai,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record CreateGiuongRequest(
    [param: Required] Guid PhongId,
    [param: Required(ErrorMessage = "Mã giường là bắt buộc.")]
    [param: MaxLength(20, ErrorMessage = "Mã giường tối đa 20 ký tự.")]
    string MaGiuong,
    string TrangThai = "Trống");

public sealed record UpdateGiuongRequest(
    [param: Required] Guid PhongId,
    [param: Required(ErrorMessage = "Mã giường là bắt buộc.")]
    [param: MaxLength(20, ErrorMessage = "Mã giường tối đa 20 ký tự.")]
    string MaGiuong,
    string TrangThai = "Trống");
