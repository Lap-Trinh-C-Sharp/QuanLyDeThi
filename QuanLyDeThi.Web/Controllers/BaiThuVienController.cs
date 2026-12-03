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

[Authorize(Roles = "GiaoVien")]
public class BaiThuVienController(BaiThuVienService service, PhanCongMonHocService phanCong) : Controller
{
    [HttpGet]
    public IActionResult Index([FromQuery] string? loaiBai)
    {
        if (LayThongTinGiaoVien() is not { } giaoVien)
            return Forbid();

        loaiBai = ChuanHoaLoaiBai(loaiBai);
        ViewData["LoaiBai"] = loaiBai;
        return View(service.LayDanhSach(giaoVien.NguoiTaoId, giaoVien.BoMonId, loaiBai));
    }

    [HttpGet]
    public IActionResult Create([FromQuery] string? loaiBai)
    {
        if (LayThongTinGiaoVien() is not { } giaoVien)
            return Forbid();

        return HienThiForm(new BaiThuVienCreateModel
        {
            LoaiBai = ChuanHoaLoaiBai(loaiBai)
        }, giaoVien.NguoiTaoId, giaoVien.BoMonId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete([FromRoute] int id, [FromQuery] string? loaiBai)
    {
        if (LayThongTinGiaoVien() is not { } giaoVien)
            return Forbid();
        var loi = service.Xoa(id, giaoVien.NguoiTaoId, giaoVien.BoMonId);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? "Đã xóa bài chưa sử dụng.";
        return RedirectToAction(nameof(Index), new { loaiBai = ChuanHoaLoaiBai(loaiBai) });
    }

    [HttpGet]
    public IActionResult Chuongs([FromQuery] int monHocId)
    {
        if (LayThongTinGiaoVien() is not { } giaoVien)
            return Forbid();

        if (monHocId <= 0)
            return BadRequest();

        var chuongs = service.LayChuong(monHocId, giaoVien.BoMonId, giaoVien.NguoiTaoId, "GiaoVien");
        return Json(chuongs.Rows.Cast<DataRow>().Select(row => new
        {
            id = (int)row["ChuongId"],
            ten = $"Chương {row["SoChuong"]} – {row["TenChuong"]}"
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(BaiThuVienCreateModel model, [FromForm] bool guiDuyet)
        => Luu(null, model, guiDuyet);

    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        if (LayThongTinGiaoVien() is not { } giaoVien)
            return Forbid();

        var row = service.TimBaiDeSua(id, giaoVien.NguoiTaoId, giaoVien.BoMonId);
        if (row is null)
            return NotFound();

        return HienThiForm(new BaiThuVienCreateModel
        {
            BaiId = id,
            MonHocId = (int)row["MonHocId"],
            ChuongId = row["ChuongId"] is int chuongId ? chuongId : null,
            MucDo = (byte)row["MucDo"],
            LoaiBai = row["LoaiBai"] as string ?? HinhThucBai.TuLuan,
            NoiDung = row["NoiDung"] as string,
            PhuongAnA = row["PhuongAnA"] as string,
            PhuongAnB = row["PhuongAnB"] as string,
            PhuongAnC = row["PhuongAnC"] as string,
            PhuongAnD = row["PhuongAnD"] as string,
            DapAn = row["DapAn"] as string,
            HuongDanCham = row["HuongDanCham"] as string,
            LyDoYeuCauSua = row["LyDoYeuCauSua"] as string
        }, giaoVien.NguoiTaoId, giaoVien.BoMonId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit([FromRoute] int id, BaiThuVienCreateModel model,
        [FromForm] bool guiDuyet)
    {
        if (id <= 0)
            return NotFound();

        return Luu(id, model, guiDuyet);
    }

    private IActionResult Luu(int? baiId, BaiThuVienCreateModel model, bool guiDuyet)
    {
        if (LayThongTinGiaoVien() is not { } giaoVien)
            return Forbid();

        model.BaiId = baiId;

        if (ModelState.IsValid)
        {
            var phuongAn = model.LoaiBai == HinhThucBai.TracNghiem
                ? new PhuongAnTracNghiem(model.PhuongAnA, model.PhuongAnB, model.PhuongAnC, model.PhuongAnD)
                : null;
            var loi = service.LuuBai(
                baiId, giaoVien.NguoiTaoId, giaoVien.BoMonId, model.MonHocId, model.ChuongId,
                model.MucDo, model.NoiDung, model.DapAn, model.HuongDanCham, guiDuyet,
                model.LoaiBai, phuongAn);

            if (loi is null)
            {
                TempData["ThanhCong"] = guiDuyet ? "Đã gửi bài cho Trưởng bộ môn duyệt." : "Đã lưu bài.";
                return RedirectToAction(nameof(Index), new { loaiBai = ChuanHoaLoaiBai(model.LoaiBai) });
            }

            ModelState.AddModelError("", loi);
        }

        if (baiId is int id)
        {
            var bai = service.TimBaiDeSua(id, giaoVien.NguoiTaoId, giaoVien.BoMonId);
            if (bai is null)
            {
                TempData["Loi"] = "Bài không còn ở trạng thái có thể sửa.";
                return RedirectToAction(nameof(Index), new { loaiBai = ChuanHoaLoaiBai(model.LoaiBai) });
            }
            model.LyDoYeuCauSua = bai["LyDoYeuCauSua"] as string;
        }

        return HienThiForm(model, giaoVien.NguoiTaoId, giaoVien.BoMonId);
    }

    private static string ChuanHoaLoaiBai(string? loaiBai)
        => HinhThucBai.HopLe(loaiBai) ? loaiBai! : HinhThucBai.TuLuan;

    private (int NguoiTaoId, int BoMonId)? LayThongTinGiaoVien()
    {
        if (!int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var nguoiTaoId)
            || nguoiTaoId <= 0)
            return null;

        if (!int.TryParse(User.FindFirst("BoMonId")?.Value, out var boMonId) || boMonId <= 0)
            return null;

        return (nguoiTaoId, boMonId);
    }

    private IActionResult HienThiForm(BaiThuVienCreateModel model, int nguoiTaoId, int boMonId)
    {
        model.MonHocs.Clear();
        foreach (DataRow row in phanCong.LayMonDuocGiao(nguoiTaoId, "GiaoVien").Rows)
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
            foreach (DataRow row in service.LayChuong(monHocId, boMonId, nguoiTaoId, "GiaoVien").Rows)
            {
                model.Chuongs.Add(new SelectListItem
                {
                    Value = ((int)row["ChuongId"]).ToString(),
                    Text = $"Chương {row["SoChuong"]} – {row["TenChuong"]}"
                });
            }
        }

        return View("Create", model);
    }
}
