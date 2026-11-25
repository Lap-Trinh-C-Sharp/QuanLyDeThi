using Microsoft.AspNetCore.Mvc;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;
using QuanLyDeThi.Web.Security;

namespace QuanLyDeThi.Web.ViewComponents;

public sealed class TongQuanGiaoVienViewComponent(TheoDoiService service) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var nguoi = NguoiDungHienTai.Lay(UserClaimsPrincipal);
        if (nguoi is not { VaiTro: "GiaoVien" })
            return Content("Không xác định được tài khoản Giáo viên. Hãy đăng xuất rồi đăng nhập lại.");

        // Dashboard content contains private question summaries.
        HttpContext.Response.Headers.CacheControl = "no-store";
        var (theoMon, viec, hoatDong) = service.LayTongQuanGiaoVien(nguoi);
        return View(new TongQuanGiaoVienModel(theoMon, viec, hoatDong));
    }
}
