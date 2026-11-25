using Microsoft.AspNetCore.Mvc;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;
using QuanLyDeThi.Web.Security;

namespace QuanLyDeThi.Web.ViewComponents;

public sealed class TongQuanVaiTroViewComponent(TheoDoiService service) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var nguoi = NguoiDungHienTai.Lay(UserClaimsPrincipal);
        if (UserClaimsPrincipal.Identity?.IsAuthenticated != true || nguoi is null)
            return Content("Không xác định được tài khoản. Hãy đăng xuất rồi đăng nhập lại.");

        HttpContext.Response.Headers.CacheControl = "no-store";
        switch (nguoi.VaiTro)
        {
            case "TruongBoMon":
                var (theoMon, choDuyet, lichSuDuyet) = service.LayTongQuanTruongBoMon(nguoi);
                return View(TongQuanVaiTroModel.ChoTruongBoMon(theoMon, choDuyet, lichSuDuyet));
            case "KhaoThi":
                var (thongKeDe, deNhap, lichSuDe) = service.LayTongQuanKhaoThi(nguoi);
                return View(TongQuanVaiTroModel.ChoKhaoThi(thongKeDe, deNhap, lichSuDe));
            case "QuanTriVien":
                var (thongKeTaiKhoan, taiKhoanKhoa, lichSuQuanTri) = service.LayTongQuanQuanTri(nguoi);
                return View(TongQuanVaiTroModel.ChoQuanTri(thongKeTaiKhoan, taiKhoanKhoa, lichSuQuanTri));
            default:
                return Content("Tài khoản chưa được gán chức năng tổng quan này.");
        }
    }
}
