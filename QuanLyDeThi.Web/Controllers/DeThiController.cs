using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.DAL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "KhaoThi")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DeThiController(DeThiService service) : Controller
{
    private int? NguoiTaoId =>
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) && id > 0 ? id : null;

    [HttpGet]
    public IActionResult Index(int? monHocId, [FromQuery] string? loaiDe)
    {
        if (NguoiTaoId is null)
            return Forbid();
        var loai = loaiDe == HinhThucBai.TracNghiem ? HinhThucBai.TracNghiem : HinhThucBai.TuLuan;
        return HienThiForm(new DeThiCreateModel { MonHocId = monHocId, LoaiDe = loai });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(DeThiCreateModel model)
    {
        if (NguoiTaoId is not int nguoiTaoId)
            return Forbid();

        if (ModelState.IsValid)
        {
            var maTran = model.Chuongs.SelectMany(c => new[]
            {
                (c.ChuongId, MucDo: 1, SoLuong: c.SoBaiMuc1),
                (c.ChuongId, MucDo: 2, SoLuong: c.SoBaiMuc2),
                (c.ChuongId, MucDo: 3, SoLuong: c.SoBaiMuc3)
            }).ToList();
            var ketQua = service.TaoNgauNhien(nguoiTaoId, model.MonHocId,
                model.TenDe, model.NamHoc, model.HocKy, model.ThoiGianLamBai, model.ThangDiem,
                model.TongDiemMuc1, model.TongDiemMuc2, model.TongDiemMuc3, maTran, model.LoaiDe);
            if (ketQua.DeThiId is int id)
                return RedirectToAction(nameof(XemTruoc), new { id });
            ModelState.AddModelError("", ketQua.Loi ?? "Không tạo được đề.");
        }
        return HienThiForm(model);
    }

    [HttpGet]
    public IActionResult DanhSach()
    {
        if (NguoiTaoId is not int nguoiTaoId)
            return Forbid();
        return View(service.LayDanhSach(nguoiTaoId));
    }

    [HttpGet]
    public IActionResult XemTruoc([FromRoute] int id)
    {
        if (NguoiTaoId is not int nguoiTaoId)
            return Forbid();
        return HienThiXemTruoc(id, nguoiTaoId);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult LuuDiem([FromRoute] int id,
        [FromForm] List<DiemBaiModel> diem, [FromForm] bool chotDe)
    {
        if (NguoiTaoId is not int nguoiTaoId)
            return Forbid();
        if (id <= 0)
            return NotFound();

        if (ModelState.IsValid)
        {
            var danhSachDiem = diem.Select(b => (b.ThuTu, b.Diem)).ToList();
            var loi = service.LuuDiem(id, nguoiTaoId, danhSachDiem, chotDe);
            if (loi is null)
            {
                TempData["ThanhCong"] = chotDe
                    ? "Đã chốt đề. Bạn có thể mở bản in đề và đáp án."
                    : "Đã lưu điểm của đề.";
                return RedirectToAction(nameof(XemTruoc), new { id });
            }
            ModelState.AddModelError("", loi);
        }
        return HienThiXemTruoc(id, nguoiTaoId, diem);
    }

    [HttpGet]
    public IActionResult InDe([FromRoute] int id) => HienThiBanIn(id, false);

    [HttpGet]
    public IActionResult InDapAn([FromRoute] int id) => HienThiBanIn(id, true);

    private IActionResult HienThiBanIn(int id, bool laDapAn)
    {
        if (NguoiTaoId is not int nguoiTaoId)
            return Forbid();
        var bang = service.LayBanIn(id, nguoiTaoId, laDapAn);
        if (bang.Rows.Count == 0)
            return NotFound();
        ViewData["LaDapAn"] = laDapAn;
        return View("BanIn", bang);
    }

    private IActionResult HienThiXemTruoc(int id, int nguoiTaoId, List<DiemBaiModel>? diem = null)
    {
        var bang = service.LayBanXemTruoc(id, nguoiTaoId);
        if (bang.Rows.Count == 0 || bang.Rows.Count != (int)bang.Rows[0]["SoBai"])
            return NotFound();
        var baiTheoThuTu = bang.Rows.Cast<DataRow>().ToList();
        var daNhap = (diem ?? new()).ToLookup(b => b.ThuTu);
        var diemHienThi = baiTheoThuTu.Select(b => new DiemBaiModel
        {
            ThuTu = (int)b["ThuTu"],
            Diem = daNhap[(int)b["ThuTu"]].FirstOrDefault()?.Diem
                ?? (b["Diem"] is decimal d ? d.ToString("0.##", CultureInfo.InvariantCulture) : null)
        }).ToList();
        if (diem is not null && !diem.Select(b => b.ThuTu).SequenceEqual(diemHienThi.Select(b => b.ThuTu)))
            XoaGiaTriCu("Diem[");
        return View("XemTruoc", new DeThiXemTruocModel(bang, diemHienThi));
    }

    private IActionResult HienThiForm(DeThiCreateModel model)
    {
        model.MonHocs.Clear();
        foreach (DataRow mon in service.LayMonHoc().Rows)
            model.MonHocs.Add(new SelectListItem
            {
                Value = ((int)mon["MonHocId"]).ToString(),
                Text = $"{mon["MaMon"]} - {mon["TenMon"]}",
                Selected = (int)mon["MonHocId"] == model.MonHocId
            });

        var daNhap = model.Chuongs.ToLookup(c => c.ChuongId);
        var chuongMoi = new List<ChuongDeModel>();
        if (model.MonHocId is int monHocId && monHocId > 0 && HinhThucBai.HopLe(model.LoaiDe))
        {
            foreach (DataRow row in service.LayMaTran(monHocId, model.LoaiDe).Rows)
            {
                var id = (int)row["ChuongId"];
                var cauHinh = daNhap[id].FirstOrDefault();
                chuongMoi.Add(new ChuongDeModel
                {
                    ChuongId = id,
                    SoChuong = (int)row["SoChuong"],
                    TenChuong = (string)row["TenChuong"],
                    CoMuc1 = (int)row["CoMuc1"],
                    CoMuc2 = (int)row["CoMuc2"],
                    CoMuc3 = (int)row["CoMuc3"],
                    SoBaiMuc1 = cauHinh?.SoBaiMuc1 ?? 0,
                    SoBaiMuc2 = cauHinh?.SoBaiMuc2 ?? 0,
                    SoBaiMuc3 = cauHinh?.SoBaiMuc3 ?? 0
                });
            }
        }
        if (!model.Chuongs.Select(c => c.ChuongId).SequenceEqual(chuongMoi.Select(c => c.ChuongId)))
            XoaGiaTriCu("Chuongs[");
        model.Chuongs = chuongMoi;
        return View("Index", model);
    }

    private void XoaGiaTriCu(string tienTo)
    {
        foreach (var key in ModelState.Keys.Where(k => k.StartsWith(tienTo, System.StringComparison.OrdinalIgnoreCase)).ToList())
            ModelState.Remove(key);
    }
}
