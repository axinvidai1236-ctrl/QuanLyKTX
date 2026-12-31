using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.Contract;

/// <summary>
/// Các trạng thái hợp đồng nội trú (khớp ktx.sql).
/// </summary>
public static class ContractConstants
{
    public const string ActiveStatus = "Hiệu lực";
    public const string ExpiredStatus = "Hết hạn";
    public const string TerminatedStatus = "Đã chấm dứt";

    public static readonly string[] AllowedStatuses =
        [ActiveStatus, ExpiredStatus, TerminatedStatus];

    public static readonly string[] EndStatuses =
        [ExpiredStatus, TerminatedStatus];
}

public sealed record HopDongResponse(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string? HoTenSinhVien,
    Guid PhanBoOId,
    string? MaPhong,
    string? MaGiuong,
    string SoHopDong,
    DateOnly NgayBatDau,
    DateOnly NgayKetThuc,
    decimal TienPhongThang,
    decimal TienCoc,
    string TrangThai,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

/// <summary>
/// Tạo hợp đồng từ phân bổ ở. Các trường để trống sẽ tự tính theo cấu hình hệ thống và phòng ở.
/// </summary>
public sealed record CreateHopDongRequest(
    [param: Required(ErrorMessage = "Phân bổ ở là bắt buộc.")]
    Guid PhanBoOId,
    [param: MaxLength(50, ErrorMessage = "Số hợp đồng tối đa 50 ký tự.")]
    string? SoHopDong = null,
    DateOnly? NgayBatDau = null,
    DateOnly? NgayKetThuc = null,
    decimal? TienPhongThang = null,
    decimal? TienCoc = null,
    string? TrangThai = null);

public sealed record GiaHanHopDongRequest(
    int? SoThangGiaHan = null,
    DateOnly? NgayKetThucMoi = null);

public sealed record KetThucHopDongRequest(
    DateOnly? NgayKetThuc = null,
    string? TrangThai = null);
