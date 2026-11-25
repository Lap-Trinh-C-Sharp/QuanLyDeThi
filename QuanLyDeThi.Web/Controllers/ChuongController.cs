using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "TruongBoMon,QuanTriVien")]
public class ChuongController(ChuongService service) : Controller
{
    [HttpGet]
    public IActionResult Index(int? monHocId)
    {
        if (!ThuLayPhamVi(out var boMonId))
            return Forbid();

        var model = new ChuongDanhSachModel(service.LayDanhSach(monHocId, boMonId), monHocId);
        DienMonHoc(model.MonHocs, boMonId);
        return View(model);
    }

    [HttpGet]
    public IActionResult Create(int? monHocId)
    {
        if (!ThuLayPhamVi(out var boMonId))
            return Forbid();

        return HienThiForm(new ChuongModel { MonHocId = monHocId }, boMonId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(ChuongModel model) => Luu(null, model);

    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        if (!ThuLayPhamVi(out var boMonId))
            return Forbid();

        var chuong = service.TimTheoId(id, boMonId);
        if (chuong is null)
            return NotFound();

        return HienThiForm(new ChuongModel
        {
            ChuongId = id,
            MonHocId = (int)chuong["MonHocId"],
            SoChuong = (int)chuong["SoChuong"],
            TenChuong = (string)chuong["TenChuong"]
        }, boMonId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, ChuongModel model)
        => id <= 0 ? NotFound() : Luu(id, model);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id, [FromForm] int? monHocId)
    {
        if (!ThuLayPhamVi(out var boMonId))
            return Forbid();

        var loi = service.Xoa(id, boMonId);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? "Đã xóa chương.";
        return RedirectToAction(nameof(Index), new { monHocId });
    }

    private IActionResult Luu(int? chuongId, ChuongModel model)
    {
        if (!ThuLayPhamVi(out var boMonId))
            return Forbid();

        model.ChuongId = chuongId;
        if (chuongId is int id && service.TimTheoId(id, boMonId) is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            var loi = service.Luu(chuongId, boMonId, model.MonHocId, model.SoChuong, model.TenChuong);
            if (loi is null)
            {
                TempData["ThanhCong"] = chuongId.HasValue ? "Đã cập nhật chương." : "Đã thêm chương.";
                return RedirectToAction(nameof(Index), new { monHocId = model.MonHocId });
            }

            ModelState.AddModelError("", loi);
        }

        return HienThiForm(model, boMonId);
    }

    private IActionResult HienThiForm(ChuongModel model, int? boMonId)
    {
        DienMonHoc(model.MonHocs, boMonId);
        return View("Create", model);
    }

    private void DienMonHoc(List<SelectListItem> danhSach, int? boMonId)
    {
        danhSach.Clear();
        foreach (DataRow row in service.LayMonHoc(boMonId).Rows)
        {
            danhSach.Add(new SelectListItem
            {
                Value = ((int)row["MonHocId"]).ToString(),
                Text = $"{row["MaMon"]} - {row["TenMon"]}"
            });
        }
    }

    private bool ThuLayPhamVi(out int? boMonId)
    {
        boMonId = null;
        if (User.IsInRole("QuanTriVien"))
            return true;

        if (!int.TryParse(User.FindFirst("BoMonId")?.Value, out var id) || id <= 0)
            return false;

        boMonId = id;
        return true;
    }
}
