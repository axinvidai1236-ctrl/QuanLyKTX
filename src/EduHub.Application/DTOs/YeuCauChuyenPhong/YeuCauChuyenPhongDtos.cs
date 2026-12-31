using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.YeuCauChuyenPhong;

public static class YeuCauChuyenPhongLoai
{
    public const string ChuyenPhong = "Chuyển phòng";
    public const string TraPhong = "Trả phòng";

    public static readonly IReadOnlyList<string> All = [ChuyenPhong, TraPhong];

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

public static class YeuCauChuyenPhongTrangThai
{
    public const string ChoDuyet = "Chờ duyệt";
    public const string DaDuyet = "Đã duyệt";
    public const string TuChoi = "Từ chối";
    public const string DaHuy = "Đã hủy";

    public static readonly IReadOnlyList<string> All =
    [
        ChoDuyet,
        DaDuyet,
        TuChoi,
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

public sealed record YeuCauChuyenPhongDetailDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string TenSinhVien,
    Guid PhanBoHienTaiId,
    string LoaiYeuCau,
    Guid? PhongMongMuonId,
    string? MaPhongMongMuon,
    Guid? GiuongMongMuonId,
    string? MaGiuongMongMuon,
    DateOnly NgayMongMuon,
    string? LyDo,
    string TrangThai,
    string? GhiChuDuyet,
    Guid? NguoiDuyetId,
    string? NguoiDuyet,
    DateTimeOffset? ThoiGianDuyet,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed class CreateYeuCauChuyenPhongRequest
{
    [Required(ErrorMessage = "PhanBoHienTaiId không được để trống.")]
    public Guid PhanBoHienTaiId { get; set; }

    [Required(ErrorMessage = "Loại yêu cầu không được để trống.")]
    [MaxLength(20, ErrorMessage = "Loại yêu cầu tối đa 20 ký tự.")]
    public string LoaiYeuCau { get; set; } = string.Empty;

    public Guid? PhongMongMuonId { get; set; }

    public Guid? GiuongMongMuonId { get; set; }

    [Required(ErrorMessage = "Ngày mong muốn không được để trống.")]
    public DateOnly NgayMongMuon { get; set; }

    [MaxLength(1000, ErrorMessage = "Lý do tối đa 1000 ký tự.")]
    public string? LyDo { get; set; }
}

public sealed class DuyetYeuCauChuyenPhongRequest
{
    [MaxLength(1000, ErrorMessage = "Ghi chú duyệt tối đa 1000 ký tự.")]
    public string? GhiChuDuyet { get; set; }
}

public sealed class TuChoiYeuCauChuyenPhongRequest
{
    [Required(ErrorMessage = "Lý do từ chối không được để trống.")]
    [MaxLength(1000, ErrorMessage = "Lý do từ chối tối đa 1000 ký tự.")]
    public string LyDoTuChoi { get; set; } = string.Empty;
}
