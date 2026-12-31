namespace EduHub.Application.DTOs.NhatKyHeThong;

public sealed record NhatKyHeThongDetailDto(
    Guid Id,
    Guid? NguoiThucHienId,
    string? NguoiThucHien,
    string? EmailNguoiThucHien,
    string HanhDong,
    string TenBang,
    string MaBanGhi,
    string? ChiTiet,
    DateTimeOffset NgayTao);
