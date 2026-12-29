namespace EduHub.Application.DTOs.Catalog;

public sealed record CauHinhHeThongDto(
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

public sealed record NguoiDungDto(
    Guid Id,
    string Email,
    string HoTen,
    string VaiTro,
    bool DangHoatDong,
    DateTimeOffset NgayTao,
    DateTimeOffset? NgayCapNhat);

public sealed record HoSoSinhVienDto(
    Guid Id,
    Guid NguoiDungId,
    string? HoTen,
    string? Email,
    string MaSinhVien,
    DateOnly? NgaySinh,
    string GioiTinh,
    string SoDienThoai,
    string Khoa,
    string Lop,
    DateTimeOffset NgayTao);

public sealed record ToaNhaDto(
    Guid Id,
    string MaToaNha,
    string TenToaNha,
    string? DiaChi,
    bool DangHoatDong);

public sealed record TangDto(
    Guid Id,
    Guid ToaNhaId,
    string? MaToaNha,
    string? TenToaNha,
    int SoTang,
    string? TenTang);

public sealed record PhongDto(
    Guid Id,
    string MaPhong,
    string LoaiPhong,
    int SucChua,
    decimal GiaThueThang,
    string TrangThai,
    string? ToaNha,
    int? SoTang);

public sealed record GiuongDto(
    Guid Id,
    Guid PhongId,
    string? MaPhong,
    string MaGiuong,
    string TrangThai);

public sealed record DonDangKyDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    Guid? PhongMongMuonId,
    string? PhongMongMuon,
    Guid? GiuongMongMuonId,
    string? GiuongMongMuon,
    string TrangThai,
    string? GhiChu,
    string? LyDoTuChoi,
    Guid? NguoiDuyetId,
    DateTimeOffset? ThoiGianDuyet,
    DateTimeOffset NgayTao);

public sealed record PhanBoODto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    Guid GiuongId,
    string? MaGiuong,
    string? MaPhong,
    DateOnly NgayBatDau,
    DateOnly? NgayKetThuc,
    string TrangThai);

public sealed record HopDongDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    Guid PhanBoOId,
    string SoHopDong,
    DateOnly NgayBatDau,
    DateOnly NgayKetThuc,
    decimal TienPhongThang,
    decimal TienCoc,
    string TrangThai);

public sealed record ChiSoDienNuocDto(
    Guid Id,
    Guid PhongId,
    string? MaPhong,
    string KyTinhTien,
    int ChiSoDienCu,
    int ChiSoDienMoi,
    int SoDienTieuThu,
    decimal DonGiaDien,
    int ChiSoNuocCu,
    int ChiSoNuocMoi,
    int SoNuocTieuThu,
    decimal DonGiaNuoc,
    Guid NguoiGhiId,
    string? NguoiGhi,
    DateTimeOffset NgayTao);

public sealed record HoaDonDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    Guid? HopDongId,
    Guid? ChiSoDienNuocId,
    string KyHoaDon,
    decimal TienPhong,
    decimal TienDien,
    decimal TienNuoc,
    decimal PhiDichVu,
    decimal TongTien,
    DateOnly HanThanhToan,
    string TrangThai);

public sealed record ThanhToanDto(
    Guid Id,
    Guid HoaDonId,
    decimal SoTien,
    string PhuongThuc,
    string TrangThai,
    string? MaGiaoDich,
    string? GhiChu,
    DateTimeOffset? ThoiGianThanhToan,
    Guid? NguoiXacNhanId,
    string? NguoiXacNhan);

public sealed record YeuCauSuaChuaDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    Guid PhongId,
    string? MaPhong,
    string TieuDe,
    string MoTa,
    string MucDoUuTien,
    string TrangThai,
    string? NguoiPhuTrach,
    string? GhiChuXuLy,
    decimal ChiPhi,
    DateTimeOffset? ThoiGianHoanThanh,
    DateTimeOffset NgayTao);

public sealed record YeuCauChuyenPhongDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    Guid PhanBoHienTaiId,
    string LoaiYeuCau,
    string? PhongMongMuon,
    string? GiuongMongMuon,
    DateOnly? NgayMongMuon,
    string? LyDo,
    string TrangThai,
    string? GhiChuDuyet,
    string? NguoiDuyet,
    DateTimeOffset? ThoiGianDuyet,
    DateTimeOffset NgayTao);

public sealed record ThongBaoDto(
    Guid Id,
    Guid NguoiDungId,
    string? NguoiNhan,
    string TieuDe,
    string NoiDung,
    string Loai,
    bool DaDoc,
    string? DuongDan,
    DateTimeOffset NgayTao);

public sealed record KhachThamDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    string HoTenKhach,
    string? SoDienThoaiKhach,
    string? SoCccd,
    string MucDich,
    DateTimeOffset ThoiGianVao,
    DateTimeOffset? ThoiGianRa,
    string? NguoiGhiNhan);

public sealed record NhatKyRaVaoDto(
    Guid Id,
    Guid SinhVienId,
    string? MaSinhVien,
    DateTimeOffset ThoiGian,
    string Loai,
    string Cong,
    string KetQua);

public sealed record NhatKyHeThongDto(
    Guid Id,
    Guid? NguoiThucHienId,
    string HanhDong,
    string TenBang,
    string MaBanGhi,
    string ChiTiet,
    DateTimeOffset NgayTao);
