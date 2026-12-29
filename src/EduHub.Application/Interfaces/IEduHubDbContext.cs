using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace EduHub.Application.Interfaces;

public interface IEduHubDbContext
{
    DbSet<CauHinhHeThong> CauHinhHeThongs { get; }
    DbSet<NguoiDung> NguoiDungs { get; }
    DbSet<HoSoSinhVien> HoSoSinhViens { get; }
    DbSet<ToaNha> ToaNhas { get; }
    DbSet<Tang> Tangs { get; }
    DbSet<Phong> Phongs { get; }
    DbSet<Giuong> Giuongs { get; }
    DbSet<DonDangKy> DonDangKys { get; }
    DbSet<PhanBoO> PhanBoOs { get; }
    DbSet<HopDong> HopDongs { get; }
    DbSet<ChiSoDienNuoc> ChiSoDienNuocs { get; }
    DbSet<HoaDon> HoaDons { get; }
    DbSet<ThanhToan> ThanhToans { get; }
    DbSet<YeuCauSuaChua> YeuCauSuaChuas { get; }
    DbSet<YeuCauChuyenPhong> YeuCauChuyenPhongs { get; }
    DbSet<ThongBao> ThongBaos { get; }
    DbSet<KhachTham> KhachThams { get; }
    DbSet<NhatKyRaVao> NhatKyRaVaos { get; }
    DbSet<NhatKyHeThong> NhatKyHeThongs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
