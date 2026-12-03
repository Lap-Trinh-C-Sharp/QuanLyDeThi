using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "TruongBoMon,QuanTriVien")]
public class MonHocController(MonHocService service, PhanCongMonHocService phanCong) : Controller
{
    [HttpGet]
    public IActionResult Index([FromQuery] string? tuKhoa)
    {
        if (!LayNguoiHienTai(out var actorId, out var role, out var boMonId)) return Forbid();
        var bang = service.LayDanhSach(tuKhoa, role == "QuanTriVien" ? null : boMonId);
        if (role == "TruongBoMon") bang = LocTheoMonDuocGiao(bang, actorId);
        var model = new MonHocDanhSachModel(bang) { TuKhoa = tuKhoa };
        if (role == "QuanTriVien")
        {
            var taiKhoan = phanCong.LayTaiKhoanDuocPhanCong(null, "TruongBoMon");
            foreach (var nganhId in bang.Rows.Cast<DataRow>().Select(row => (int)row["BoMonId"]).Distinct())
            {
                var danhSach = new List<SelectListItem>();
                foreach (DataRow row in taiKhoan.Rows)
                {
                    if (row["BoMonId"] is not int taiKhoanNganh || taiKhoanNganh != nganhId) continue;
                    var ten = row["HoTen"] as string;
                    var dangNhap = (string)row["TenDangNhap"];
                    danhSach.Add(new SelectListItem(
                        string.IsNullOrWhiteSpace(ten) ? dangNhap : $"{ten} ({dangNhap})",
                        ((int)row["TaiKhoanId"]).ToString()));
                }
                model.TruongBoMonsTheoNganh[nganhId] = danhSach;
            }

            foreach (DataRow row in phanCong.LayPhanCong(actorId, role, null).Rows)
            {
                if (row["VaiTroMonHoc"] is not string vaiTroMon || vaiTroMon != "TruongBoMon"
                    || row["DangHoatDong"] is not true) continue;
                var ten = row["HoTen"] as string;
                var dangNhap = (string)row["TenDangNhap"];
                model.TruongBoMonTheoMon[(int)row["MonHocId"]] = new TruongBoMonMonHoc(
                    (int)row["NguoiDungId"], string.IsNullOrWhiteSpace(ten) ? dangNhap : $"{ten} ({dangNhap})");
            }
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CapNhatTruongBoMon(int monHocId, int truongBoMonId, bool dangHoatDong)
    {
        if (!LayNguoiHienTai(out var actorId, out var role, out _) || role != "QuanTriVien") return Forbid();
        var loi = phanCong.CapNhat(actorId, role, truongBoMonId, monHocId, dangHoatDong);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ??
            (dangHoatDong ? "Đã giao Trưởng bộ môn phụ trách môn học." : "Đã gỡ Trưởng bộ môn khỏi môn học.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Create()
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        return HienThiForm(new MonHocCreateModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(MonHocCreateModel model)
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        if (ModelState.IsValid)
        {
            var loi = service.Them(model.MaMon, model.TenMon, model.SoTinChi, model.BoMonId);
            if (loi is null) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", loi);
        }
        return HienThiForm(model);
    }

    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        var row = TimMonHoc(id);
        if (row is null) return NotFound();
        return HienThiForm(new MonHocCreateModel
        {
            MonHocId = id,
            MaMon = (string)row["MaMon"],
            TenMon = (string)row["TenMon"],
            SoTinChi = (int)row["SoTinChi"],
            BoMonId = (int)row["BoMonId"]
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, MonHocCreateModel model)
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        if (id <= 0) return NotFound();
        var row = TimMonHoc(id);
        if (row is null) return NotFound();
        model.MonHocId = id;
        var boMonId = (int)row["BoMonId"];
        ModelState.Remove(nameof(MonHocCreateModel.BoMonId));
        if (ModelState.IsValid)
        {
            var loi = service.Sua(id, model.MaMon, model.TenMon, model.SoTinChi, boMonId);
            if (loi is null) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", loi);
        }
        model.BoMonId = boMonId;
        return HienThiForm(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id)
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        var row = TimMonHoc(id);
        if (row is null) return NotFound();
        var loi = service.Xoa(id, (int)row["BoMonId"]);
        if (loi is null) TempData["ThanhCong"] = "Đã xóa môn học.";
        else TempData["Loi"] = loi;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult HienThiForm(MonHocCreateModel model)
    {
        model.BoMons.Clear();
        foreach (DataRow row in service.LayBoMon().Rows)
            model.BoMons.Add(new SelectListItem
            {
                Value = ((int)row["BoMonId"]).ToString(),
                Text = (string)row["TenBoMon"]
            });
        return View("Create", model);
    }

    private DataRow? TimMonHoc(int id)
        => id <= 0 ? null : service.LayDanhSach().Rows.Cast<DataRow>()
            .FirstOrDefault(row => (int)row["MonHocId"] == id);

    private DataTable LocTheoMonDuocGiao(DataTable bang, int actorId)
    {
        var allowed = phanCong.LayMonDuocGiao(actorId, "TruongBoMon").Rows.Cast<DataRow>()
            .Select(row => (int)row["MonHocId"]).ToHashSet();
        var ketQua = bang.Clone();
        foreach (DataRow row in bang.Rows)
            if (allowed.Contains((int)row["MonHocId"])) ketQua.ImportRow(row);
        return ketQua;
    }

    private bool LayNguoiHienTai(out int actorId, out string role, out int? boMonId)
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
