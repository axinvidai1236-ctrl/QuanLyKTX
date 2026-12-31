using EduHub.Application.Interfaces;
using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EduHub.Infrastructure.Persistence;

/// <summary>
/// Tự động ghi NhatKyHeThong cho các thao tác quan trọng trên mọi module (A và B)
/// trước khi EF Core lưu thay đổi, không cần sửa từng controller.
/// </summary>
public sealed class AuditSaveChangesInterceptor(IAuditActor actor) : SaveChangesInterceptor
{
    private const int MaxDetailLength = 1000;

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        WriteAuditEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        WriteAuditEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void WriteAuditEntries(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        // Chụp danh sách trước khi thêm bản ghi audit để tránh đệ quy.
        var entries = context.ChangeTracker.Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        // Bỏ qua seed / thao tác nền không có người thực hiện (HttpContext = null).
        var actorId = actor.UserId;
        if (actorId is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var entry in entries)
        {
            var (action, table, detail) = Describe(entry);
            if (action is null)
            {
                continue;
            }

            context.Set<NhatKyHeThong>().Add(new NhatKyHeThong
            {
                NguoiThucHienId = actorId,
                HanhDong = action,
                TenBang = table,
                MaBanGhi = GetRecordId(entry),
                ChiTiet = detail,
                NgayTao = now
            });
        }
    }

    private static (string? Action, string Table, string? Detail) Describe(EntityEntry entry) => entry.Entity switch
    {
        DonDangKy => DescribeDonDangKy(entry),
        CauHinhHeThong when entry.State == EntityState.Modified =>
            ("Cập nhật cấu hình hệ thống", "cau_hinh_he_thong", BuildDetail(entry)),
        ThanhToan when entry.State == EntityState.Modified => DescribeThanhToan(entry),
        HoaDon when entry.State == EntityState.Modified && IsChanged(entry, "TrangThai") =>
            ("Cập nhật trạng thái hóa đơn", "hoa_don", BuildDetail(entry)),
        YeuCauSuaChua when entry.State == EntityState.Modified =>
            ("Xử lý yêu cầu sửa chữa", "yeu_cau_sua_chua", BuildDetail(entry)),
        YeuCauChuyenPhong when entry.State == EntityState.Modified => DescribeYeuCauChuyenPhong(entry),
        ThongBao when entry.State == EntityState.Added =>
            ("Gửi thông báo", "thong_bao", BuildDetail(entry)),
        KhachTham => DescribeKhachTham(entry),
        NhatKyRaVao when entry.State == EntityState.Added =>
            ("Ghi nhận ra/vào cổng", "nhat_ky_ra_vao", BuildDetail(entry)),
        ChiSoDienNuoc when entry.State is EntityState.Added or EntityState.Modified =>
            ("Nhập chỉ số điện nước", "chi_so_dien_nuoc", BuildDetail(entry)),
        NguoiDung when entry.State == EntityState.Modified &&
                       (IsChanged(entry, "VaiTro") || IsChanged(entry, "DangHoatDong")) =>
            ("Cập nhật tài khoản", "nguoi_dung", BuildChangedColumns(entry)),
        Phong when entry.State == EntityState.Modified =>
            ("Cập nhật phòng", "phong", BuildDetail(entry)),
        Giuong when entry.State == EntityState.Modified =>
            ("Cập nhật giường", "giuong", BuildDetail(entry)),
        ToaNha when entry.State == EntityState.Modified =>
            ("Cập nhật tòa nhà", "toa_nha", BuildDetail(entry)),
        Tang when entry.State == EntityState.Modified =>
            ("Cập nhật tầng", "tang", BuildDetail(entry)),
        PhanBoO when entry.State == EntityState.Modified =>
            ("Cập nhật phân bổ ở", "phan_bo_o", BuildDetail(entry)),
        HopDong when entry.State == EntityState.Modified =>
            ("Cập nhật hợp đồng", "hop_dong", BuildDetail(entry)),
        _ => (null, string.Empty, null)
    };

    private static (string? Action, string Table, string? Detail) DescribeDonDangKy(EntityEntry entry)
    {
        var status = entry.State == EntityState.Added
            ? null
            : entry.Property("TrangThai").CurrentValue?.ToString();

        var action = entry.State switch
        {
            EntityState.Added => "Gửi đơn đăng ký phòng",
            _ when status == "Đã duyệt" => "Duyệt đơn đăng ký",
            _ when status == "Từ chối" => "Từ chối đơn đăng ký",
            _ => "Cập nhật đơn đăng ký"
        };

        return (action, "don_dang_ky", BuildDetail(entry));
    }

    private static (string? Action, string Table, string? Detail) DescribeThanhToan(EntityEntry entry)
    {
        var status = IsChanged(entry, "TrangThai")
            ? entry.Property("TrangThai").CurrentValue?.ToString()
            : null;

        var action = status switch
        {
            "Đã xác nhận" => "Xác nhận thanh toán",
            "Thất bại" => "Từ chối thanh toán",
            _ => null
        };

        return (action, "thanh_toan", BuildDetail(entry));
    }

    private static (string? Action, string Table, string? Detail) DescribeYeuCauChuyenPhong(EntityEntry entry)
    {
        var status = IsChanged(entry, "TrangThai")
            ? entry.Property("TrangThai").CurrentValue?.ToString()
            : null;

        var action = status switch
        {
            "Đã duyệt" => "Duyệt yêu cầu chuyển phòng",
            "Từ chối" => "Từ chối yêu cầu chuyển phòng",
            _ => "Cập nhật yêu cầu chuyển phòng"
        };

        return (action, "yeu_cau_chuyen_phong", BuildDetail(entry));
    }

    private static (string? Action, string Table, string? Detail) DescribeKhachTham(EntityEntry entry)
    {
        if (entry.State == EntityState.Added)
        {
            return ("Check-in khách thăm", "khach_tham", BuildDetail(entry));
        }

        return entry.State == EntityState.Modified && IsChanged(entry, "ThoiGianRa")
            ? ("Check-out khách thăm", "khach_tham", BuildDetail(entry))
            : (null, string.Empty, null);
    }

    private static bool IsChanged(EntityEntry entry, string propertyName)
    {
        var property = entry.Property(propertyName);
        if (!property.IsModified)
        {
            return false;
        }

        return !Equals(property.OriginalValue, property.CurrentValue);
    }

    private static string? BuildDetail(EntityEntry entry)
    {
        var parts = new List<string>();
        foreach (var property in entry.Properties.Where(x => x.IsModified))
        {
            if (property.Metadata.Name == "MatKhauHash")
            {
                parts.Add("MatKhauHash: <đã thay đổi>");
                continue;
            }

            if (Equals(property.OriginalValue, property.CurrentValue))
            {
                continue;
            }

            parts.Add($"{property.Metadata.Name}: {Format(property.OriginalValue)} -> {Format(property.CurrentValue)}");
        }

        if (parts.Count == 0)
        {
            return entry.State == EntityState.Added ? "Tạo mới bản ghi" : null;
        }

        var text = string.Join("; ", parts);
        return text.Length <= MaxDetailLength ? text : text[..MaxDetailLength] + "...";
    }

    private static string BuildChangedColumns(EntityEntry entry) =>
        string.Join(", ", entry.Properties
            .Where(x => x.IsModified && !Equals(x.OriginalValue, x.CurrentValue))
            .Select(x => x.Metadata.Name));

    private static string Format(object? value) => value switch
    {
        null => "null",
        DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "null"
    };

    private static string GetRecordId(EntityEntry entry)
    {
        var id = entry.Properties.FirstOrDefault(x => x.Metadata.Name == "Id")?.CurrentValue;
        if (id is not null)
        {
            return id.ToString() ?? string.Empty;
        }

        var key = entry.Metadata.FindPrimaryKey();
        if (key is null)
        {
            return string.Empty;
        }

        return string.Join("|", key.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString() ?? string.Empty));
    }
}
