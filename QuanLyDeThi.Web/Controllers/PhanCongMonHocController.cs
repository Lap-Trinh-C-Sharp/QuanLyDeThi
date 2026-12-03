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
        if (!LayNguoiHienTai(out var actorId, out var role, out var boMonId))
            return Forbid();
        if (role == "QuanTriVien") return RedirectToAction("Index", "MonHoc");

        return View(TaoModel(actorId, role, boMonId));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult CapNhat(PhanCongMonHocModel model)
    {
        if (!LayNguoiHienTai(out var actorId, out var role, out _))
            return Forbid();

        var loi = ModelState.IsValid
            ? service.CapNhat(actorId, role, model.NguoiDungId, model.MonHocId, model.DangHoatDong)
            : "Dữ liệu phân công không hợp lệ.";

        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ??
            (model.DangHoatDong
                ? "Đã cấp quyền theo môn học."
                : "Đã thu hồi quyền theo môn học.");

        return RedirectToAction(nameof(Index));
    }

    private PhanCongMonHocModel TaoModel(int actorId, string role, int? boMonId)
    {
        var targetRole = role == "QuanTriVien" ? "TruongBoMon" : "GiaoVien";
        int? chairScope = role == "QuanTriVien" ? null : actorId;

        var model = new PhanCongMonHocModel
        {
            VaiTroNguoiDung = targetRole,
            PhanCong = service.LayPhanCong(actorId, role, boMonId)
        };

        foreach (DataRow row in service
            .LayTaiKhoanDuocPhanCong(role == "QuanTriVien" ? null : boMonId, targetRole)
            .Rows)
        {
            var name = row["HoTen"] as string;
            var dept = row["TenBoMon"] is string tenBoMon ? $" · {tenBoMon}" : "";

            model.NguoiDungs.Add(new SelectListItem
            {
                Value = ((int)row["TaiKhoanId"]).ToString(),
                Text = string.IsNullOrWhiteSpace(name)
                    ? (string)row["TenDangNhap"] + dept
                    : name + " (" + row["TenDangNhap"] + ")" + dept
            });
        }

        foreach (DataRow row in service
            .LayMonHocDePhanCong(
                role == "QuanTriVien" ? null : boMonId,
                chairScope)
            .Rows)
        {
            model.MonHocs.Add(new SelectListItem
            {
                Value = ((int)row["MonHocId"]).ToString(),
                Text = $"{row["MaMon"]} – {row["TenMon"]} · {row["TenBoMon"]}"
            });
        }

        return model;
    }

    private bool LayNguoiHienTai(out int id, out string role, out int? boMonId)
    {
        id = 0;
        role = User.FindFirstValue(ClaimTypes.Role) ?? "";
        boMonId = null;

        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id) || id <= 0)
            return false;

        if (role == "QuanTriVien")
            return true;

        if (role != "TruongBoMon" ||
            !int.TryParse(User.FindFirst("BoMonId")?.Value, out var deptId) ||
            deptId <= 0)
        {
            return false;
        }

        boMonId = deptId;
        return true;
    }
}