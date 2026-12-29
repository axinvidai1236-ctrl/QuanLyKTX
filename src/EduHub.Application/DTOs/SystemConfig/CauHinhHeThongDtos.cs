using System.ComponentModel.DataAnnotations;

namespace EduHub.Application.DTOs.SystemConfig;

public sealed record CauHinhHeThongResponse(
    Guid Id,
    decimal DonGiaDien,
    decimal DonGiaNuoc,
    decimal PhiDichVuMoiSv,
    decimal SoThangDatCoc,
    int SoThangHopDong,
    int SoNgayHanHoaDon,
    string? TenNganHang,
    string? SoTaiKhoan,
    string? TenChuTaiKhoan,
    string? SoDienThoaiHoTro,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record UpdateCauHinhHeThongRequest(
    [param: Range(0, double.MaxValue, ErrorMessage = "Đơn giá điện phải >= 0.")]
    decimal DonGiaDien,
    [param: Range(0, double.MaxValue, ErrorMessage = "Đơn giá nước phải >= 0.")]
    decimal DonGiaNuoc,
    [param: Range(0, double.MaxValue, ErrorMessage = "Phí dịch vụ mỗi sinh viên phải >= 0.")]
    decimal PhiDichVuMoiSv,
    [param: Range(0, double.MaxValue, ErrorMessage = "Số tháng đặt cọc phải >= 0.")]
    decimal SoThangDatCoc,
    [param: Range(0, int.MaxValue, ErrorMessage = "Số tháng hợp đồng phải >= 0.")]
    int SoThangHopDong,
    [param: Range(0, int.MaxValue, ErrorMessage = "Số ngày hạn hóa đơn phải >= 0.")]
    int SoNgayHanHoaDon,
    [param: MaxLength(150, ErrorMessage = "Tên ngân hàng tối đa 150 ký tự.")]
    string? TenNganHang = null,
    [param: MaxLength(50, ErrorMessage = "Số tài khoản tối đa 50 ký tự.")]
    string? SoTaiKhoan = null,
    [param: MaxLength(200, ErrorMessage = "Tên chủ tài khoản tối đa 200 ký tự.")]
    string? TenChuTaiKhoan = null,
    [param: MaxLength(30, ErrorMessage = "Số điện thoại hỗ trợ tối đa 30 ký tự.")]
    string? SoDienThoaiHoTro = null);
