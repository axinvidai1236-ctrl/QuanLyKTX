namespace EduHub.Application.Common;

public static class AppRoles
{
    public const string SinhVien = "Sinh viên";
    public const string NhanVien = "Nhân viên";
    public const string QuanTriVien = "Quản trị viên";

    public const string QuanLy = QuanTriVien + "," + NhanVien;

    public static readonly IReadOnlyList<string> All =
    [
        SinhVien,
        NhanVien,
        QuanTriVien
    ];

    public static bool TryNormalize(string? role, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(role))
        {
            return false;
        }

        var trimmed = role.Trim();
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
