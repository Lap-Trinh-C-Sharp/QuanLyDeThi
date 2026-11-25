using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "TruongBoMon")]
public class MonHocController(MonHocService service) : Controller
{
    private int? BoMonHienTai =>
        int.TryParse(User.FindFirst("BoMonId")?.Value, out var id) && id > 0
            ? id
            : null;

    [HttpGet]
    public IActionResult Index([FromQuery] string? tuKhoa)
    {
        if (BoMonHienTai is not int boMonId)
            return Forbid();

        ViewData["TuKhoa"] = tuKhoa;
        return View(service.LayDanhSach(tuKhoa, boMonId));
    }

    [HttpGet]
    public IActionResult Create()
    {
        if (BoMonHienTai is not int boMonId)
            return Forbid();

        return HienThiForm(new MonHocCreateModel(), boMonId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(MonHocCreateModel model)
    {
        if (BoMonHienTai is not int boMonId)
            return Forbid();

        ModelState.Remove(nameof(MonHocCreateModel.BoMonId));

        if (ModelState.IsValid)
        {
            var loi = service.Them(
                model.MaMon, model.TenMon, model.SoTinChi, boMonId);

            if (loi is null)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", loi);
        }

        return HienThiForm(model, boMonId);
    }

    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        if (BoMonHienTai is not int boMonId)
            return Forbid();

        var row = service.TimTheoId(id, boMonId);
        if (row is null)
            return NotFound();

        return HienThiForm(new MonHocCreateModel
        {
            MonHocId = id,
            MaMon = (string)row["MaMon"],
            TenMon = (string)row["TenMon"],
            SoTinChi = (int)row["SoTinChi"]
        }, boMonId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, MonHocCreateModel model)
    {
        if (BoMonHienTai is not int boMonId)
            return Forbid();

        if (id <= 0)
            return NotFound();

        model.MonHocId = id;
        ModelState.Remove(nameof(MonHocCreateModel.BoMonId));

        if (ModelState.IsValid)
        {
            var loi = service.Sua(
                id, model.MaMon, model.TenMon, model.SoTinChi, boMonId);

            if (loi is null)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", loi);
        }

        return HienThiForm(model, boMonId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id)
    {
        if (BoMonHienTai is not int boMonId)
            return Forbid();

        var loi = service.Xoa(id, boMonId);

        if (loi is null)
            TempData["ThanhCong"] = "Đã xóa môn học.";
        else
            TempData["Loi"] = loi;

        return RedirectToAction(nameof(Index));
    }

    private IActionResult HienThiForm(MonHocCreateModel model, int boMonId)
    {
        model.BoMonId = boMonId;
        model.BoMons.Clear();

        foreach (DataRow row in service.LayBoMon().Rows)
        {
            if ((int)row["BoMonId"] == boMonId)
            {
                model.BoMons.Add(new SelectListItem
                {
                    Value = boMonId.ToString(),
                    Text = (string)row["TenBoMon"]
                });
                break;
            }
        }

        return View("Create", model);
    }
}