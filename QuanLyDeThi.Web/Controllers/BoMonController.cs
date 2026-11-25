using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "QuanTriVien")]
public class BoMonController(BoMonService service) : Controller
{
    private int? NguoiThucHienId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : null;
    [HttpGet]
    public IActionResult Index(string? tuKhoa)
    {
        ViewData["TuKhoa"] = tuKhoa;
        return View(service.LayDanhSach(tuKhoa));
    }
    [HttpGet] public IActionResult Create() => View(new BoMonModel());
    [HttpPost, ValidateAntiForgeryToken] public IActionResult Create(BoMonModel model) => Luu(null, model);
    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        var row = service.TimTheoId(id);
        return row is null ? NotFound() : View("Create", new BoMonModel { BoMonId = id, TenBoMon = (string)row["TenBoMon"] });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, BoMonModel model) => id <= 0 ? NotFound() : Luu(id, model);
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id)
    {
        if (NguoiThucHienId is not int actor) return Forbid();
        var loi = service.Xoa(id, actor);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? "Đã xóa bộ môn.";
        return RedirectToAction(nameof(Index));
    }
    private IActionResult Luu(int? id, BoMonModel model)
    {
        if (NguoiThucHienId is not int actor) return Forbid();
        model.BoMonId = id;
        if (id.HasValue && service.TimTheoId(id.Value) is null) return NotFound();
        if (ModelState.IsValid)
        {
            var loi = service.Luu(id, model.TenBoMon, actor);
            if (loi is null)
            {
                TempData["ThanhCong"] = id.HasValue ? "Đã sửa bộ môn." : "Đã thêm bộ môn.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", loi);
        }
        return View("Create", model);
    }
}
