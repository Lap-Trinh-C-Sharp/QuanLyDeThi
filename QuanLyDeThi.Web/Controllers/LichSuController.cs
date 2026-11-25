using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Security;

namespace QuanLyDeThi.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class LichSuController(TheoDoiService service) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        return nguoi is null ? Forbid() : View(service.LichSu(nguoi));
    }
    [HttpGet, Authorize(Roles = "GiaoVien,TruongBoMon")]
    public IActionResult Bai([FromRoute] int id)
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        if (nguoi is null) return Forbid();
        if (service.TimChiTietBai(nguoi, id) is null) return NotFound();
        ViewData["DoiTuong"] = $"Lịch sử bài {id}";
        return View("Index", service.LichSu(nguoi, baiId: id));
    }
    [HttpGet, Authorize(Roles = "KhaoThi")]
    public IActionResult De([FromRoute] int id)
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        if (nguoi is null) return Forbid();
        if (service.TimChiTietDe(nguoi, id) is null) return NotFound();
        ViewData["DoiTuong"] = $"Lịch sử đề {id}";
        return View("Index", service.LichSu(nguoi, deThiId: id));
    }
}
