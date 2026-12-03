using System.Data;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.DAL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

// Chỉ Giáo viên được soạn và gửi nhiều bài. Trưởng bộ môn chỉ duyệt trong DuyetBai.
[Authorize(Roles = "GiaoVien")]
public sealed class BaiThuVienNhieuController(
    BaiThuVienService service,
    PhanCongMonHocService phanCong) : Controller
{
    [HttpGet]
    public IActionResult Create([FromQuery] string? loaiBai)
    {
        if (LayThongTinNguoiDung() is not { } giaoVien)
            return Forbid();

        var loai = HinhThucBai.HopLe(loaiBai) ? loaiBai! : HinhThucBai.TuLuan;
        return HienThiForm(new BaiThuVienBatchCreateModel { LoaiBai = loai }, giaoVien);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(BaiThuVienBatchCreateModel model, [FromForm] bool guiDuyet)
    {
        if (LayThongTinNguoiDung() is not { } giaoVien)
            return Forbid();

        model.Items ??= new();
        if (!HinhThucBai.HopLe(model.LoaiBai))
            ModelState.AddModelError(nameof(model.LoaiBai), "Hãy chọn Tự luận hoặc Trắc nghiệm.");

        if (model.MonHocId is not int monHocId || !phanCong.CoQuyen(giaoVien.Id, "GiaoVien", monHocId))
            ModelState.AddModelError(nameof(model.MonHocId), "Môn học này chưa được phân công cho tài khoản của bạn.");

        if (ModelState.IsValid)
        {
            var danhSach = model.Items.Select(item => new BaiThuVienInput(
                item.MucDo ?? 0,
                item.NoiDung,
                item.DapAn,
                item.HuongDanCham,
                model.LoaiBai == HinhThucBai.TracNghiem
                    ? new PhuongAnTracNghiem(item.PhuongAnA, item.PhuongAnB, item.PhuongAnC, item.PhuongAnD)
                    : null)).ToList();

            var loi = service.LuuNhieuBai(giaoVien.Id, giaoVien.BoMonId, model.MonHocId,
                model.ChuongId, model.LoaiBai, danhSach, guiDuyet);
            if (loi is null)
            {
                TempData["ThanhCong"] = guiDuyet
                    ? $"Đã gửi {danhSach.Count} bài cho Trưởng bộ môn duyệt."
                    : $"Đã lưu {danhSach.Count} bài nháp.";
                return RedirectToAction("Index", "BaiThuVien", new { loaiBai = model.LoaiBai });
            }

            ModelState.AddModelError(string.Empty, loi);
        }
        else if (!ModelState.ContainsKey(string.Empty))
        {
            ModelState.AddModelError(string.Empty, "Dữ liệu chưa hợp lệ. Kiểm tra các trường trong từng bài.");
        }

        return HienThiForm(model, giaoVien);
    }

    [HttpGet]
    public IActionResult Chuongs([FromQuery] int monHocId)
    {
        if (LayThongTinNguoiDung() is not { } giaoVien)
            return Forbid();
        if (monHocId <= 0)
            return BadRequest();
        if (!phanCong.CoQuyen(giaoVien.Id, "GiaoVien", monHocId))
            return Forbid();

        var chuongs = service.LayChuong(monHocId, giaoVien.BoMonId, giaoVien.Id, "GiaoVien");
        return Json(chuongs.Rows.Cast<DataRow>().Select(row => new
        {
            id = (int)row["ChuongId"],
            ten = $"Chương {row["SoChuong"]} – {row["TenChuong"]}"
        }));
    }

    private IActionResult HienThiForm(BaiThuVienBatchCreateModel model, (int Id, int? BoMonId) giaoVien)
    {
        model.MonHocs.Clear();
        foreach (DataRow row in phanCong.LayMonDuocGiao(giaoVien.Id, "GiaoVien").Rows)
        {
            model.MonHocs.Add(new SelectListItem
            {
                Value = ((int)row["MonHocId"]).ToString(),
                Text = $"{row["MaMon"]} - {row["TenMon"]}"
            });
        }

        model.Chuongs.Clear();
        if (model.MonHocId is int monHocId && monHocId > 0)
        {
            if (!phanCong.CoQuyen(giaoVien.Id, "GiaoVien", monHocId))
            {
                model.MonHocId = null;
                model.ChuongId = null;
                ModelState.AddModelError(nameof(model.MonHocId), "Môn học này chưa được phân công cho tài khoản của bạn.");
            }
            else
            {
                foreach (DataRow row in service.LayChuong(monHocId, giaoVien.BoMonId, giaoVien.Id, "GiaoVien").Rows)
                {
                    model.Chuongs.Add(new SelectListItem
                    {
                        Value = ((int)row["ChuongId"]).ToString(),
                        Text = $"Chương {row["SoChuong"]} – {row["TenChuong"]}"
                    });
                }
            }
        }

        if (model.Items.Count == 0)
            model.Items.Add(new BaiThuVienBatchItemModel());

        return View(model);
    }

    private (int Id, int? BoMonId)? LayThongTinNguoiDung()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) || id <= 0)
            return null;

        int? boMonId = int.TryParse(User.FindFirst("BoMonId")?.Value, out var parsedBoMonId)
            && parsedBoMonId > 0 ? parsedBoMonId : null;
        return (id, boMonId);
    }
}
