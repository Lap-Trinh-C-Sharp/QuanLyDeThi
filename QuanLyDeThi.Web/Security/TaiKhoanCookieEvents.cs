using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.Web.Security;

public class TaiKhoanCookieEvents(QuanTriTaiKhoanRepository repository) : CookieAuthenticationEvents
{
    private const string TenPhien = "TaiKhoanPhien";

    public static AuthenticationProperties ThuocTinhDangNhap(DateTime? thuHoiPhienLuc)
        => new() { Items = { [TenPhien] = PhienTrongDuLieu(thuHoiPhienLuc) } };

    public override Task SigningIn(CookieSigningInContext context)
    {
        if (context.Properties.Items.ContainsKey(TenPhien)) return Task.CompletedTask;
        if (int.TryParse(context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id))
        {
            var taiKhoan = repository.TimTheoId(id);
            if (taiKhoan is not null)
                context.Properties.Items[TenPhien] = PhienTrongDuLieu(taiKhoan["ThuHoiPhienLuc"]);
        }
        return Task.CompletedTask;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        var idHopLe = int.TryParse(principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id);
        var taiKhoan = idHopLe ? repository.TimTheoId(id) : null;
        var hopLe = taiKhoan is not null && !(bool)taiKhoan["BiKhoa"] && !(bool)taiKhoan["CanDatMatKhau"]
            && principal?.FindFirst(ClaimTypes.Role)?.Value == (string)taiKhoan["VaiTro"]
            && principal?.FindFirst("BoMonId")?.Value ==
                (taiKhoan["BoMonId"] as int?)?.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (hopLe)
        {
            var phienHienTai = PhienTrongDuLieu(taiKhoan!["ThuHoiPhienLuc"]);
            if (context.Properties.Items.TryGetValue(TenPhien, out var phienTrongCookie))
                hopLe = phienTrongCookie == phienHienTai;
            else if (phienHienTai == "0")
            {
                context.Properties.Items[TenPhien] = phienHienTai;
                context.ShouldRenew = true;
            }
            else
                hopLe = false;
        }
        if (!hopLe)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(context.Scheme.Name);
            return;
        }

        NguoiDungHienTai.DatTenHienThi(context.HttpContext, taiKhoan!["HoTen"] as string);
    }

    private static string PhienTrongDuLieu(object? giaTri)
        => giaTri is DateTime thoiDiem
            ? thoiDiem.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : "0";
}
