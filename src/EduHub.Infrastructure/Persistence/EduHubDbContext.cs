using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Infrastructure.Persistence;

public class EduHubDbContext : DbContext, IEduHubDbContext
{
    public EduHubDbContext(DbContextOptions<EduHubDbContext> options) : base(options) { }

    public DbSet<CauHinhHeThong> CauHinhHeThongs => Set<CauHinhHeThong>();
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<HoSoSinhVien> HoSoSinhViens => Set<HoSoSinhVien>();
    public DbSet<ToaNha> ToaNhas => Set<ToaNha>();
    public DbSet<Tang> Tangs => Set<Tang>();
    public DbSet<Phong> Phongs => Set<Phong>();
    public DbSet<Giuong> Giuongs => Set<Giuong>();
    public DbSet<DonDangKy> DonDangKys => Set<DonDangKy>();
    public DbSet<PhanBoO> PhanBoOs => Set<PhanBoO>();
    public DbSet<HopDong> HopDongs => Set<HopDong>();
    public DbSet<ChiSoDienNuoc> ChiSoDienNuocs => Set<ChiSoDienNuoc>();
    public DbSet<HoaDon> HoaDons => Set<HoaDon>();
    public DbSet<ThanhToan> ThanhToans => Set<ThanhToan>();
    public DbSet<YeuCauSuaChua> YeuCauSuaChuas => Set<YeuCauSuaChua>();
    public DbSet<YeuCauChuyenPhong> YeuCauChuyenPhongs => Set<YeuCauChuyenPhong>();
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
    public DbSet<KhachTham> KhachThams => Set<KhachTham>();
    public DbSet<NhatKyRaVao> NhatKyRaVaos => Set<NhatKyRaVao>();
    public DbSet<NhatKyHeThong> NhatKyHeThongs => Set<NhatKyHeThong>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CauHinhHeThong>(e =>
        {
            e.ToTable("cau_hinh_he_thong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DonGiaDien).HasColumnName("don_gia_dien").HasColumnType("numeric(18,2)");
            e.Property(x => x.DonGiaNuoc).HasColumnName("don_gia_nuoc").HasColumnType("numeric(18,2)");
            e.Property(x => x.PhiDichVuMoiSv).HasColumnName("phi_dich_vu_moi_sv").HasColumnType("numeric(18,2)");
            e.Property(x => x.SoThangDatCoc).HasColumnName("so_thang_dat_coc").HasColumnType("numeric(18,2)");
            e.Property(x => x.SoThangHopDong).HasColumnName("so_thang_hop_dong");
            e.Property(x => x.SoNgayHanHoaDon).HasColumnName("so_ngay_han_hoa_don");
            e.Property(x => x.TenNganHang).HasColumnName("ten_ngan_hang").HasMaxLength(150);
            e.Property(x => x.SoTaiKhoan).HasColumnName("so_tai_khoan").HasMaxLength(50);
            e.Property(x => x.TenChuTaiKhoan).HasColumnName("ten_chu_tai_khoan").HasMaxLength(200);
            e.Property(x => x.SoDienThoaiHoTro).HasColumnName("so_dien_thoai_ho_tro").HasMaxLength(30);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
        });

        modelBuilder.Entity<NguoiDung>(e =>
        {
            e.ToTable("nguoi_dung");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(200).IsRequired();
            e.Property(x => x.MatKhauHash).HasColumnName("mat_khau_hash").IsRequired();
            e.Property(x => x.HoTen).HasColumnName("ho_ten").HasMaxLength(200).IsRequired();
            e.Property(x => x.VaiTro).HasColumnName("vai_tro").HasMaxLength(20).IsRequired();
            e.Property(x => x.DangHoatDong).HasColumnName("dang_hoat_dong");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<HoSoSinhVien>(e =>
        {
            e.ToTable("ho_so_sinh_vien");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.NguoiDungId).HasColumnName("nguoi_dung_id");
            e.Property(x => x.MaSinhVien).HasColumnName("ma_sinh_vien").HasMaxLength(50).IsRequired();
            e.Property(x => x.NgaySinh).HasColumnName("ngay_sinh");
            e.Property(x => x.GioiTinh).HasColumnName("gioi_tinh").HasMaxLength(10).IsRequired();
            e.Property(x => x.SoDienThoai).HasColumnName("so_dien_thoai").HasMaxLength(20).IsRequired();
            e.Property(x => x.Khoa).HasColumnName("khoa").HasMaxLength(150).IsRequired();
            e.Property(x => x.Lop).HasColumnName("lop").HasMaxLength(50).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.NguoiDungId).IsUnique();
            e.HasIndex(x => x.MaSinhVien).IsUnique();
            e.HasOne(x => x.NguoiDung).WithOne(x => x.HoSoSinhVien).HasForeignKey<HoSoSinhVien>(x => x.NguoiDungId);
        });

        modelBuilder.Entity<ToaNha>(e =>
        {
            e.ToTable("toa_nha");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.MaToaNha).HasColumnName("ma_toa_nha").HasMaxLength(20).IsRequired();
            e.Property(x => x.TenToaNha).HasColumnName("ten_toa_nha").HasMaxLength(200).IsRequired();
            e.Property(x => x.DiaChi).HasColumnName("dia_chi");
            e.Property(x => x.DangHoatDong).HasColumnName("dang_hoat_dong");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.MaToaNha).IsUnique();
        });

        modelBuilder.Entity<Tang>(e =>
        {
            e.ToTable("tang");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.ToaNhaId).HasColumnName("toa_nha_id");
            e.Property(x => x.SoTang).HasColumnName("so_tang");
            e.Property(x => x.TenTang).HasColumnName("ten_tang").HasMaxLength(100);
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => new { x.ToaNhaId, x.SoTang }).IsUnique();
            e.HasOne(x => x.ToaNha).WithMany(x => x.Tangs).HasForeignKey(x => x.ToaNhaId);
        });

        modelBuilder.Entity<Phong>(e =>
        {
            e.ToTable("phong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.TangId).HasColumnName("tang_id");
            e.Property(x => x.MaPhong).HasColumnName("ma_phong").HasMaxLength(30).IsRequired();
            e.Property(x => x.LoaiPhong).HasColumnName("loai_phong").HasMaxLength(20).IsRequired();
            e.Property(x => x.SucChua).HasColumnName("suc_chua");
            e.Property(x => x.GiaThueThang).HasColumnName("gia_thue_thang").HasColumnType("numeric(18,2)");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => new { x.TangId, x.MaPhong }).IsUnique();
            e.HasOne(x => x.Tang).WithMany(x => x.Phongs).HasForeignKey(x => x.TangId);
        });

        modelBuilder.Entity<Giuong>(e =>
        {
            e.ToTable("giuong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PhongId).HasColumnName("phong_id");
            e.Property(x => x.MaGiuong).HasColumnName("ma_giuong").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => new { x.PhongId, x.MaGiuong }).IsUnique();
            e.HasOne(x => x.Phong).WithMany(x => x.Giuongs).HasForeignKey(x => x.PhongId);
        });

        modelBuilder.Entity<DonDangKy>(e =>
        {
            e.ToTable("don_dang_ky");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.PhongMongMuonId).HasColumnName("phong_mong_muon_id");
            e.Property(x => x.GiuongMongMuonId).HasColumnName("giuong_mong_muon_id");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu");
            e.Property(x => x.LyDoTuChoi).HasColumnName("ly_do_tu_choi");
            e.Property(x => x.NguoiDuyetId).HasColumnName("nguoi_duyet_id");
            e.Property(x => x.ThoiGianDuyet).HasColumnName("thoi_gian_duyet");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.DonDangKys).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PhongMongMuon).WithMany().HasForeignKey(x => x.PhongMongMuonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GiuongMongMuon).WithMany().HasForeignKey(x => x.GiuongMongMuonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiDuyet).WithMany().HasForeignKey(x => x.NguoiDuyetId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PhanBoO>(e =>
        {
            e.ToTable("phan_bo_o");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.GiuongId).HasColumnName("giuong_id");
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau");
            e.Property(x => x.NgayKetThuc).HasColumnName("ngay_ket_thuc");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.PhanBoOs).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Giuong).WithMany(x => x.PhanBoOs).HasForeignKey(x => x.GiuongId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HopDong>(e =>
        {
            e.ToTable("hop_dong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.PhanBoOId).HasColumnName("phan_bo_o_id");
            e.Property(x => x.SoHopDong).HasColumnName("so_hop_dong").HasMaxLength(50).IsRequired();
            e.Property(x => x.NgayBatDau).HasColumnName("ngay_bat_dau");
            e.Property(x => x.NgayKetThuc).HasColumnName("ngay_ket_thuc");
            e.Property(x => x.TienPhongThang).HasColumnName("tien_phong_thang").HasColumnType("numeric(18,2)");
            e.Property(x => x.TienCoc).HasColumnName("tien_coc").HasColumnType("numeric(18,2)");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => x.SoHopDong).IsUnique();
            e.HasIndex(x => x.PhanBoOId).IsUnique();
            e.HasOne(x => x.SinhVien).WithMany(x => x.HopDongs).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PhanBoO).WithOne(x => x.HopDong).HasForeignKey<HopDong>(x => x.PhanBoOId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ChiSoDienNuoc>(e =>
        {
            e.ToTable("chi_so_dien_nuoc");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.PhongId).HasColumnName("phong_id");
            e.Property(x => x.KyTinhTien).HasColumnName("ky_tinh_tien").HasMaxLength(7).IsRequired();
            e.Property(x => x.ChiSoDienCu).HasColumnName("chi_so_dien_cu");
            e.Property(x => x.ChiSoDienMoi).HasColumnName("chi_so_dien_moi");
            e.Property(x => x.SoDienTieuThu).HasColumnName("so_dien_tieu_thu");
            e.Property(x => x.DonGiaDien).HasColumnName("don_gia_dien").HasColumnType("numeric(18,2)");
            e.Property(x => x.ChiSoNuocCu).HasColumnName("chi_so_nuoc_cu");
            e.Property(x => x.ChiSoNuocMoi).HasColumnName("chi_so_nuoc_moi");
            e.Property(x => x.SoNuocTieuThu).HasColumnName("so_nuoc_tieu_thu");
            e.Property(x => x.DonGiaNuoc).HasColumnName("don_gia_nuoc").HasColumnType("numeric(18,2)");
            e.Property(x => x.NguoiGhiId).HasColumnName("nguoi_ghi_id");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasIndex(x => new { x.PhongId, x.KyTinhTien }).IsUnique();
            e.HasOne(x => x.Phong).WithMany().HasForeignKey(x => x.PhongId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiGhi).WithMany().HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HoaDon>(e =>
        {
            e.ToTable("hoa_don");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.HopDongId).HasColumnName("hop_dong_id");
            e.Property(x => x.ChiSoDienNuocId).HasColumnName("chi_so_dien_nuoc_id");
            e.Property(x => x.KyHoaDon).HasColumnName("ky_hoa_don").HasMaxLength(7).IsRequired();
            e.Property(x => x.TienPhong).HasColumnName("tien_phong").HasColumnType("numeric(18,2)");
            e.Property(x => x.TienDien).HasColumnName("tien_dien").HasColumnType("numeric(18,2)");
            e.Property(x => x.TienNuoc).HasColumnName("tien_nuoc").HasColumnType("numeric(18,2)");
            e.Property(x => x.PhiDichVu).HasColumnName("phi_dich_vu").HasColumnType("numeric(18,2)");
            e.Property(x => x.TongTien).HasColumnName("tong_tien").HasColumnType("numeric(18,2)");
            e.Property(x => x.HanThanhToan).HasColumnName("han_thanh_toan");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(25).IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.HoaDons).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.HopDong).WithMany().HasForeignKey(x => x.HopDongId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ChiSoDienNuoc).WithMany().HasForeignKey(x => x.ChiSoDienNuocId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ThanhToan>(e =>
        {
            e.ToTable("thanh_toan");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.HoaDonId).HasColumnName("hoa_don_id");
            e.Property(x => x.SoTien).HasColumnName("so_tien").HasColumnType("numeric(18,2)");
            e.Property(x => x.PhuongThuc).HasColumnName("phuong_thuc").HasMaxLength(25).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.MaGiaoDich).HasColumnName("ma_giao_dich").HasMaxLength(100);
            e.Property(x => x.GhiChu).HasColumnName("ghi_chu");
            e.Property(x => x.ThoiGianThanhToan).HasColumnName("thoi_gian_thanh_toan");
            e.Property(x => x.NguoiXacNhanId).HasColumnName("nguoi_xac_nhan_id");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.HoaDon).WithMany(x => x.ThanhToans).HasForeignKey(x => x.HoaDonId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.NguoiXacNhan).WithMany().HasForeignKey(x => x.NguoiXacNhanId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<YeuCauSuaChua>(e =>
        {
            e.ToTable("yeu_cau_sua_chua");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.PhongId).HasColumnName("phong_id");
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(200).IsRequired();
            e.Property(x => x.MoTa).HasColumnName("mo_ta").IsRequired();
            e.Property(x => x.MucDoUuTien).HasColumnName("muc_do_uu_tien").HasMaxLength(20).IsRequired();
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.NguoiPhuTrachId).HasColumnName("nguoi_phu_trach_id");
            e.Property(x => x.GhiChuXuLy).HasColumnName("ghi_chu_xu_ly");
            e.Property(x => x.ChiPhi).HasColumnName("chi_phi").HasColumnType("numeric(18,2)");
            e.Property(x => x.ThoiGianHoanThanh).HasColumnName("thoi_gian_hoan_thanh");
            e.Property(x => x.DanhSachAnhJson).HasColumnName("danh_sach_anh_json");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.YeuCauSuaChuas).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Phong).WithMany().HasForeignKey(x => x.PhongId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiPhuTrach).WithMany().HasForeignKey(x => x.NguoiPhuTrachId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<YeuCauChuyenPhong>(e =>
        {
            e.ToTable("yeu_cau_chuyen_phong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.PhanBoHienTaiId).HasColumnName("phan_bo_hien_tai_id");
            e.Property(x => x.LoaiYeuCau).HasColumnName("loai_yeu_cau").HasMaxLength(20).IsRequired();
            e.Property(x => x.PhongMongMuonId).HasColumnName("phong_mong_muon_id");
            e.Property(x => x.GiuongMongMuonId).HasColumnName("giuong_mong_muon_id");
            e.Property(x => x.NgayMongMuon).HasColumnName("ngay_mong_muon");
            e.Property(x => x.LyDo).HasColumnName("ly_do");
            e.Property(x => x.TrangThai).HasColumnName("trang_thai").HasMaxLength(20).IsRequired();
            e.Property(x => x.GhiChuDuyet).HasColumnName("ghi_chu_duyet");
            e.Property(x => x.NguoiDuyetId).HasColumnName("nguoi_duyet_id");
            e.Property(x => x.ThoiGianDuyet).HasColumnName("thoi_gian_duyet");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.YeuCauChuyenPhongs).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PhanBoHienTai).WithMany().HasForeignKey(x => x.PhanBoHienTaiId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.PhongMongMuon).WithMany().HasForeignKey(x => x.PhongMongMuonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GiuongMongMuon).WithMany().HasForeignKey(x => x.GiuongMongMuonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiDuyet).WithMany().HasForeignKey(x => x.NguoiDuyetId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ThongBao>(e =>
        {
            e.ToTable("thong_bao");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.NguoiDungId).HasColumnName("nguoi_dung_id");
            e.Property(x => x.TieuDe).HasColumnName("tieu_de").HasMaxLength(200).IsRequired();
            e.Property(x => x.NoiDung).HasColumnName("noi_dung").HasMaxLength(1000).IsRequired();
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(20).IsRequired();
            e.Property(x => x.DaDoc).HasColumnName("da_doc");
            e.Property(x => x.DuongDan).HasColumnName("duong_dan");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.NguoiDung).WithMany(x => x.ThongBaos).HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<KhachTham>(e =>
        {
            e.ToTable("khach_tham");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.HoTenKhach).HasColumnName("ho_ten_khach").HasMaxLength(200).IsRequired();
            e.Property(x => x.SoDienThoaiKhach).HasColumnName("so_dien_thoai_khach").HasMaxLength(20);
            e.Property(x => x.SoCccd).HasColumnName("so_cccd").HasMaxLength(30);
            e.Property(x => x.MucDich).HasColumnName("muc_dich").HasMaxLength(300).IsRequired();
            e.Property(x => x.ThoiGianVao).HasColumnName("thoi_gian_vao");
            e.Property(x => x.ThoiGianRa).HasColumnName("thoi_gian_ra");
            e.Property(x => x.NguoiGhiNhanId).HasColumnName("nguoi_ghi_nhan_id");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.KhachThams).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiGhiNhan).WithMany().HasForeignKey(x => x.NguoiGhiNhanId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NhatKyRaVao>(e =>
        {
            e.ToTable("nhat_ky_ra_vao");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SinhVienId).HasColumnName("sinh_vien_id");
            e.Property(x => x.ThoiGian).HasColumnName("thoi_gian");
            e.Property(x => x.Loai).HasColumnName("loai").HasMaxLength(10).IsRequired();
            e.Property(x => x.Cong).HasColumnName("cong").HasMaxLength(100).IsRequired();
            e.Property(x => x.KetQua).HasColumnName("ket_qua").HasMaxLength(100).IsRequired();
            e.Property(x => x.DuLieuGoc).HasColumnName("du_lieu_goc");
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne(x => x.SinhVien).WithMany(x => x.NhatKyRaVaos).HasForeignKey(x => x.SinhVienId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NhatKyHeThong>(e =>
        {
            e.ToTable("nhat_ky_he_thong");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.NguoiThucHienId).HasColumnName("nguoi_thuc_hien_id");
            e.Property(x => x.HanhDong).HasColumnName("hanh_dong").HasMaxLength(200).IsRequired();
            e.Property(x => x.TenBang).HasColumnName("ten_bang").HasMaxLength(100).IsRequired();
            e.Property(x => x.MaBanGhi).HasColumnName("ma_ban_ghi").HasMaxLength(100).IsRequired();
            e.Property(x => x.ChiTiet).HasColumnName("chi_tiet").IsRequired();
            e.Property(x => x.NgayTao).HasColumnName("ngay_tao");
            e.Property(x => x.NgayCapNhat).HasColumnName("ngay_cap_nhat");
            e.HasOne<NguoiDung>().WithMany().HasForeignKey(x => x.NguoiThucHienId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
