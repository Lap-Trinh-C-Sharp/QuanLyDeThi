using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "QuanTriVien,TruongBoMon")]
public sealed class PhanCongMonHocController(PhanCongMonHocService service) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (!LayNguoiHienTai(out var actorId, out var role)) return Forbid();
        if (role == "QuanTriVien") return RedirectToAction("Index", "MonHoc");
        return View(TaoModel(actorId, role));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CapNhat(PhanCongMonHocModel model)
    {
        if (!LayNguoiHienTai(out var actorId, out var role)) return Forbid();
        var loi = ModelState.IsValid
            ? service.CapNhat(actorId, role, model.NguoiDungId, model.MonHocId, model.DangHoatDong)
            : "Dữ liệu phân công không hợp lệ.";
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ??
            (model.DangHoatDong ? "Đã cấp quyền theo môn học." : "Đã thu hồi quyền theo môn học.");
        return RedirectToAction(nameof(Index));
    }

    private PhanCongMonHocModel TaoModel(int actorId, string role)
    {
        var targetRole = role == "QuanTriVien" ? "TruongBoMon" : "GiaoVien";
        int? chairScope = role == "TruongBoMon" ? actorId : null;
        var model = new PhanCongMonHocModel
        {
            VaiTroNguoiDung = targetRole,
            PhanCong = service.LayPhanCong(actorId, role, null)
        };

        foreach (DataRow row in service.LayTaiKhoanDuocPhanCong(null, targetRole).Rows)
        {
            var name = row["HoTen"] as string;
            var login = (string)row["TenDangNhap"];
            model.NguoiDungs.Add(new SelectListItem
            {
                Value = ((int)row["TaiKhoanId"]).ToString(),
                Text = string.IsNullOrWhiteSpace(name) ? login : $"{name} ({login})"
            });
        }

        foreach (DataRow row in service.LayMonHocDePhanCong(null, chairScope).Rows)
        {
            model.MonHocs.Add(new SelectListItem
            {
                Value = ((int)row["MonHocId"]).ToString(),
                Text = $"{row["MaMon"]} – {row["TenMon"]} · {row["TenBoMon"]}"
            });
        }
        return model;
    }

    private bool LayNguoiHienTai(out int id, out string role)
    {
        id = 0;
        role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id)
            && id > 0 && role is "QuanTriVien" or "TruongBoMon";
    }
}
