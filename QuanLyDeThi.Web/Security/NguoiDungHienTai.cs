using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using QuanLyDeThi.BLL;

namespace QuanLyDeThi.Web.Security;

public static class NguoiDungHienTai
{
    private static readonly object KhoaTenHienThi = new();

    internal static void DatTenHienThi(HttpContext context, string? hoTen)
        => context.Items[KhoaTenHienThi] = string.IsNullOrWhiteSpace(hoTen) ? null : hoTen.Trim();

    public static string? LayTenHienThi(HttpContext context)
        => context.Items[KhoaTenHienThi] as string ?? context.User.Identity?.Name;

    public static NguoiDungTheoDoi? Lay(ClaimsPrincipal user)
    {
        var vaiTro = user.FindFirst(ClaimTypes.Role)?.Value;
        if (!int.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) || id <= 0
            || vaiTro is not ("GiaoVien" or "TruongBoMon" or "KhaoThi" or "QuanTriVien"))
            return null;
        // Ignore the legacy claim: account scope is now determined by active course assignments.
        return new NguoiDungTheoDoi(id, null, vaiTro);
    }
}
