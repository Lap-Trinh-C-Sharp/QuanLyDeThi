using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "TruongBoMon,QuanTriVien")]
public class ChuongController(ChuongService service, PhanCongMonHocService phanCong) : Controller
{
    [HttpGet]
    public IActionResult Index(int? monHocId)
    {
        if (!ThuLayPhamVi(out var actorId, out var role, out var boMonId)) return Forbid();
        if (monHocId is int id && role == "TruongBoMon" && !phanCong.CoQuyen(actorId, role, id)) return Forbid();

        var bang = service.LayDanhSach(monHocId, boMonId);
        if (role == "TruongBoMon") bang = LocTheoMonDuocGiao(bang, actorId);
        var model = new ChuongDanhSachModel(bang, monHocId);
        DienMonHoc(model.MonHocs, actorId, role, boMonId);
        return View(model);
    }

    [HttpGet]
    public IActionResult Create(int? monHocId)
    {
        if (!ThuLayPhamVi(out var actorId, out var role, out var boMonId)) return Forbid();
        if (monHocId is int id && role == "TruongBoMon" && !phanCong.CoQuyen(actorId, role, id)) return Forbid();
        return HienThiForm(new ChuongModel { MonHocId = monHocId }, actorId, role, boMonId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(ChuongModel model) => Luu(null, model);

    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        if (!ThuLayPhamVi(out var actorId, out var role, out var boMonId)) return Forbid();
        var chuong = service.TimTheoId(id, boMonId);
        if (chuong is null) return NotFound();
        if (role == "TruongBoMon" && !phanCong.CoQuyen(actorId, role, (int)chuong["MonHocId"])) return Forbid();
        return HienThiForm(new ChuongModel
        {
            ChuongId = id,
            MonHocId = (int)chuong["MonHocId"],
            SoChuong = (int)chuong["SoChuong"],
            TenChuong = (string)chuong["TenChuong"]
        }, actorId, role, boMonId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, ChuongModel model)
        => id <= 0 ? NotFound() : Luu(id, model);

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id, [FromForm] int? monHocId)
    {
        if (!ThuLayPhamVi(out var actorId, out var role, out var boMonId)) return Forbid();
        var chuong = service.TimTheoId(id, boMonId);
        if (chuong is null) return NotFound();
        if (role == "TruongBoMon" && !phanCong.CoQuyen(actorId, role, (int)chuong["MonHocId"])) return Forbid();
        var loi = service.Xoa(id, boMonId);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? "Đã xóa chương.";
        return RedirectToAction(nameof(Index), new { monHocId });
    }

    private IActionResult Luu(int? chuongId, ChuongModel model)
    {
        if (!ThuLayPhamVi(out var actorId, out var role, out var boMonId)) return Forbid();
        model.ChuongId = chuongId;
        if (role == "TruongBoMon" && (model.MonHocId is not int monId || !phanCong.CoQuyen(actorId, role, monId)))
            return Forbid();
        if (chuongId is int id)
        {
            var old = service.TimTheoId(id, boMonId);
            if (old is null) return NotFound();
            if (role == "TruongBoMon" && !phanCong.CoQuyen(actorId, role, (int)old["MonHocId"])) return Forbid();
        }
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
        return HienThiForm(model, actorId, role, boMonId);
    }

    private IActionResult HienThiForm(ChuongModel model, int actorId, string role, int? boMonId)
    {
        DienMonHoc(model.MonHocs, actorId, role, boMonId);
        return View("Create", model);
    }

    private void DienMonHoc(List<SelectListItem> danhSach, int actorId, string role, int? boMonId)
    {
        danhSach.Clear();
        var bang = role == "TruongBoMon"
            ? phanCong.LayMonDuocGiao(actorId, role)
            : service.LayMonHoc(boMonId);
        foreach (DataRow row in bang.Rows)
            danhSach.Add(new SelectListItem
            {
                Value = ((int)row["MonHocId"]).ToString(),
                Text = $"{row["MaMon"]} - {row["TenMon"]}"
            });
    }

    private DataTable LocTheoMonDuocGiao(DataTable bang, int actorId)
    {
        var allowed = phanCong.LayMonDuocGiao(actorId, "TruongBoMon").Rows.Cast<DataRow>()
            .Select(r => (int)r["MonHocId"]).ToHashSet();
        var ketQua = bang.Clone();
        foreach (DataRow row in bang.Rows)
            if (allowed.Contains((int)row["MonHocId"])) ketQua.ImportRow(row);
        return ketQua;
    }

    private bool ThuLayPhamVi(out int actorId, out string role, out int? boMonId)
    {
        actorId = 0;
        role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        boMonId = null;
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actorId) || actorId <= 0) return false;
        if (role == "QuanTriVien") return true;
        if (role != "TruongBoMon" || !int.TryParse(User.FindFirst("BoMonId")?.Value, out var id) || id <= 0) return false;
        boMonId = id;
        return true;
    }
}
