using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.Registration;

/// <summary>
/// Các trạng thái và hằng số nghiệp vụ cho đơn đăng ký phòng (khớp ktx.sql).
/// </summary>
public static class RegistrationConstants
{
    public const string PendingStatus = "Chờ duyệt";
    public const string ApprovedStatus = "Đã duyệt";
    public const string RejectedStatus = "Từ chối";
    public const string CancelledStatus = "Đã hủy";

    public static readonly string[] AllowedStatuses =
        [PendingStatus, ApprovedStatus, RejectedStatus, CancelledStatus];

    public const string AvailableRoomStatus = "Còn trống";
    public const string FullRoomStatus = "Đã đầy";
    public const string MaintenanceRoomStatus = "Bảo trì";
    public const string InactiveRoomStatus = "Ngưng hoạt động";

    public const string AvailableBedStatus = "Trống";
    public const string ActiveOccupancyStatus = "Đang ở";

    public const string StudentRole = "Sinh viên";
    public const string StaffRole = "Nhân viên";
    public const string AdminRole = "Quản trị viên";

    public const string OccupiedBedStatus = "Đang ở";
    public const string EndedOccupancyStatus = "Đã kết thúc";
}

public sealed record DonDangKyResponse(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string? HoTenSinhVien,
    Guid PhongMongMuonId,
    string? MaPhong,
    Guid? GiuongMongMuonId,
    string? MaGiuong,
    string TrangThai,
    string? GhiChu,
    string? LyDoTuChoi,
    Guid? NguoiDuyetId,
    string? NguoiDuyetHoTen,
    DateTimeOffset? ThoiGianDuyet,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record CreateDonDangKyRequest(
    [param: Required(ErrorMessage = "Sinh viên là bắt buộc.")]
    Guid SinhVienId,
    [param: Required(ErrorMessage = "Phòng mong muốn là bắt buộc.")]
    Guid PhongMongMuonId,
    Guid? GiuongMongMuonId = null,
    [param: MaxLength(1000, ErrorMessage = "Ghi chú tối đa 1000 ký tự.")]
    string? GhiChu = null);

/// <summary>
/// Duyệt đơn: nguoiDuyetId có thể lấy từ JWT, hoặc truyền trực tiếp khi chạy không có middleware xác thực.
/// </summary>
public sealed record DuyetDonDangKyRequest(
    Guid? NguoiDuyetId = null,
    DateOnly? NgayBatDau = null);

public sealed record TuChoiDonDangKyRequest(
    [param: Required(ErrorMessage = "Lý do từ chối là bắt buộc.")]
    [param: MaxLength(1000, ErrorMessage = "Lý do từ chối tối đa 1000 ký tự.")]
    string LyDoTuChoi,
    Guid? NguoiDuyetId = null);

public sealed record DonDangKyDecisionResponse(
    DonDangKyResponse DonDangKy,
    Guid? PhanBoOId = null,
    Guid? GiuongId = null,
    string? MaGiuong = null,
    DateOnly? NgayBatDau = null);
