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
        if (!LayNguoiHienTai(out var actorId, out var role)) return Forbid();
        var bang = service.LayDanhSach(tuKhoa);
        if (role == "TruongBoMon") bang = LocTheoMonDuocGiao(bang, actorId);
        var model = new MonHocDanhSachModel(bang) { TuKhoa = tuKhoa };

        if (role == "QuanTriVien")
        {
            var taiKhoan = phanCong.LayTaiKhoanDuocPhanCong(null, "TruongBoMon");
            foreach (DataRow mon in bang.Rows)
            {
                var ds = new List<SelectListItem>();
                foreach (DataRow row in taiKhoan.Rows)
                {
                    var ten = row["HoTen"] as string;
                    var dangNhap = (string)row["TenDangNhap"];
                    ds.Add(new SelectListItem(
                        string.IsNullOrWhiteSpace(ten) ? dangNhap : $"{ten} ({dangNhap})",
                        ((int)row["TaiKhoanId"]).ToString()));
                }
                model.TruongBoMonsTheoMon[(int)mon["MonHocId"]] = ds;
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
        if (!LayNguoiHienTai(out var actorId, out var role) || role != "QuanTriVien") return Forbid();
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
            var loi = service.Them(model.MaMon, model.TenMon, model.SoTinChi, model.NganhIds);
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
        var model = new MonHocCreateModel
        {
            MonHocId = id,
            MaMon = (string)row["MaMon"],
            TenMon = (string)row["TenMon"],
            SoTinChi = (int)row["SoTinChi"],
            NganhIds = service.LayNganhIds(id).ToList()
        };
        return HienThiForm(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, MonHocCreateModel model)
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        if (id <= 0) return NotFound();
        if (TimMonHoc(id) is null) return NotFound();
        model.MonHocId = id;
        if (ModelState.IsValid)
        {
            var loi = service.Sua(id, model.MaMon, model.TenMon, model.SoTinChi, model.NganhIds);
            if (loi is null) return RedirectToAction(nameof(Index));
            ModelState.AddModelError("", loi);
        }
        return HienThiForm(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id)
    {
        if (!User.IsInRole("QuanTriVien")) return Forbid();
        var loi = service.Xoa(id);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? "Đã xóa môn học.";
        return RedirectToAction(nameof(Index));
    }

    private IActionResult HienThiForm(MonHocCreateModel model)
    {
        model.Nganhs.Clear();
        var daChon = model.NganhIds.ToHashSet();
        foreach (DataRow row in service.LayBoMon().Rows)
        {
            var id = (int)row["BoMonId"];
            model.Nganhs.Add(new SelectListItem
            {
                Value = id.ToString(),
                Text = (string)row["TenBoMon"],
                Selected = daChon.Contains(id)
            });
        }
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

    private bool LayNguoiHienTai(out int actorId, out string role)
    {
        actorId = 0;
        role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actorId)
            && actorId > 0 && role is "QuanTriVien" or "TruongBoMon";
    }
}
