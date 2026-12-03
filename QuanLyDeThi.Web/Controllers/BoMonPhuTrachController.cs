using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "QuanTriVien")]
public sealed class BoMonPhuTrachController(BoMonPhuTrachService service, BoMonService nganhService) : Controller
{
    private int? ActorId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : null;

    [HttpGet]
    public IActionResult Index(int? nganhId, string? tuKhoa)
    {
        ViewData["TuKhoa"] = tuKhoa;
        ViewData["NganhId"] = nganhId;
        return View(service.LayDanhSach(nganhId, tuKhoa));
    }

    [HttpGet]
    public IActionResult Create() => HienThi(new BoMonPhuTrachModel());

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(BoMonPhuTrachModel model) => Luu(null, model);

    [HttpGet]
    public IActionResult Edit(int id)
    {
        var row = service.TimTheoId(id);
        if (row is null) return NotFound();
        return HienThi(new BoMonPhuTrachModel { BoMonPhuTrachId = id, NganhId = (int)row["NganhId"], TenBoMon = (string)row["TenBoMon"] });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit(int id, BoMonPhuTrachModel model) => id <= 0 ? NotFound() : Luu(id, model);

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        if (ActorId is not int actor) return Forbid();
        var error = service.Xoa(id, actor);
        TempData[error is null ? "ThanhCong" : "Loi"] = error ?? "Đã xóa bộ môn phụ trách.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Luu(int? id, BoMonPhuTrachModel model)
    {
        if (ActorId is not int actor) return Forbid();
        model.BoMonPhuTrachId = id;
        if (id.HasValue && service.TimTheoId(id.Value) is null) return NotFound();
        if (ModelState.IsValid)
        {
            var error = service.Luu(id, model.NganhId, model.TenBoMon, actor);
            if (error is null)
            {
                TempData["ThanhCong"] = id.HasValue ? "Đã cập nhật bộ môn phụ trách." : "Đã thêm bộ môn phụ trách.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, error);
        }
        return HienThi(model);
    }

    private IActionResult HienThi(BoMonPhuTrachModel model)
    {
        model.Nganhs.Clear();
        foreach (DataRow row in nganhService.LayDanhSach().Rows)
            model.Nganhs.Add(new SelectListItem((string)row["TenBoMon"], ((int)row["BoMonId"]).ToString()));
        return View("Create", model);
    }
}
