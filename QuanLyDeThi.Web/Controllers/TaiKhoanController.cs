using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;
using QuanLyDeThi.Web.Security;
using QuanLyDeThi.Web.Services;
using System.Globalization;

namespace QuanLyDeThi.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class TaiKhoanController(TaiKhoanService service, GuiMatKhauTam guiThu) : Controller
{
    public const string PhienDatMatKhau = "DatMatKhauLanDau";
    public const string GioiHanGui = "YeuCauDatLaiMatKhau";
    public const string GioiHanDatLai = "DatLaiMatKhau";
    private const string HanPhien = "MatKhauTamDen";

    [AllowAnonymous]
    [HttpGet]
    public IActionResult DangNhap() => View();

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangNhap(string? tenDangNhap, string? matKhau)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        var nguoiDung = service.KiemTra(tenDangNhap, matKhau);

        if (nguoiDung is null)
        {
            ViewData["TenDangNhap"] = tenDangNhap;
            ViewData["Loi"] = "Thông tin đăng nhập không hợp lệ.";
            return View();
        }

        if (nguoiDung.MatKhauTamDen is DateTime hetHan)
        {
            var danhTinhTam = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, nguoiDung.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(HanPhien, hetHan.Ticks.ToString(CultureInfo.InvariantCulture))
            }, PhienDatMatKhau);
            await HttpContext.SignInAsync(PhienDatMatKhau, new ClaimsPrincipal(danhTinhTam),
                new AuthenticationProperties { ExpiresUtc = new DateTimeOffset(DateTime.SpecifyKind(hetHan, DateTimeKind.Utc)) });
            return RedirectToAction(nameof(DatMatKhau));
        }

        return await DangNhapDayDu(nguoiDung);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult QuenMatKhau() => View();

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting(GioiHanGui)]
    public IActionResult QuenMatKhau(string? tenDangNhap)
    {
        var ten = tenDangNhap?.Trim() ?? "";
        if (ten.Length is 0 or > 50)
        {
            ViewData["Loi"] = "Hãy nhập tên đăng nhập có tối đa 50 ký tự.";
            return View();
        }
        if (!guiThu.DaCauHinh)
        {
            ViewData["Loi"] = "Chức năng gửi thư chưa được cấu hình. Hãy liên hệ người vận hành hệ thống.";
            return View();
        }
        if (!guiThu.NhanYeuCauDatLai(ten))
        {
            ViewData["Loi"] = "Hệ thống đang xử lý nhiều yêu cầu. Hãy thử lại sau ít phút.";
            return View();
        }

        TempData["TenDatLaiMatKhau"] = ten;
        return RedirectToAction(nameof(DatLaiMatKhau));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult DatLaiMatKhau()
    {
        var ten = TempData["TenDatLaiMatKhau"] as string;
        ViewData["DaYeuCauDatLai"] = ten is not null;
        return View(new DatLaiMatKhauModel { TenDangNhap = ten });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken, EnableRateLimiting(GioiHanDatLai)]
    public async Task<IActionResult> DatLaiMatKhau(DatLaiMatKhauModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var loi = service.DatLaiMatKhau(model.TenDangNhap, model.MaDatLai, model.MatKhauMoi);
        if (loi is not null)
        {
            ModelState.AddModelError("", loi);
            return View(model);
        }

        await HttpContext.SignOutAsync(PhienDatMatKhau);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["DaDatLaiMatKhau"] = true;
        return RedirectToAction(nameof(DangNhap));
    }

    [AllowAnonymous, HttpGet]
    public async Task<IActionResult> DatMatKhau()
        => await LayPhienDatMatKhau() is not null
            ? View(new DatMatKhauLanDauModel()) : RedirectToAction(nameof(DangNhap));

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatMatKhau(DatMatKhauLanDauModel model)
    {
        if (await LayPhienDatMatKhau() is not { } phien) return RedirectToAction(nameof(DangNhap));
        if (!ModelState.IsValid) return View(model);

        var loi = service.DatMatKhauLanDau(phien.Id, phien.HetHan, model.MatKhauMoi, out var tenDangNhap);
        if (loi is not null)
        {
            ModelState.AddModelError("", loi);
            return View(model);
        }

        var nguoiDung = service.KiemTra(tenDangNhap, model.MatKhauMoi);
        if (nguoiDung is { MatKhauTamDen: null })
            return await DangNhapDayDu(nguoiDung);

        await HttpContext.SignOutAsync(PhienDatMatKhau);
        return RedirectToAction(nameof(DangNhap));
    }

    private async Task<(int Id, DateTime HetHan)?> LayPhienDatMatKhau()
    {
        if (User.Identity?.IsAuthenticated == true) return null;
        var phien = await HttpContext.AuthenticateAsync(PhienDatMatKhau);
        if (!phien.Succeeded
            || !int.TryParse(phien.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) || id <= 0
            || !long.TryParse(phien.Principal?.FindFirstValue(HanPhien), out var ticks)
            || ticks <= DateTime.UtcNow.Ticks || ticks > DateTime.MaxValue.Ticks)
            return null;
        return (id, new DateTime(ticks, DateTimeKind.Utc));
    }

    private async Task<IActionResult> DangNhapDayDu(NguoiDungDangNhap nguoiDung)
    {
        await HttpContext.SignOutAsync(PhienDatMatKhau);
        var thongTin = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, nguoiDung.Id.ToString()),
            new Claim(ClaimTypes.Name, nguoiDung.TenDangNhap),
            new Claim(ClaimTypes.Role, nguoiDung.VaiTro)
        };
        if (nguoiDung.BoMonId is int boMonId)
            thongTin.Add(new Claim("BoMonId", boMonId.ToString(System.Globalization.CultureInfo.InvariantCulture)));

        var danhTinh = new ClaimsIdentity(
            thongTin, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(danhTinh),
            TaiKhoanCookieEvents.ThuocTinhDangNhap(nguoiDung.ThuHoiPhienLuc));

        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(DangNhap));
    }

    [HttpGet]
    public IActionResult TuChoiTruyCap()
    => StatusCode(403, "Bạn không có quyền truy cập chức năng này.");
}
