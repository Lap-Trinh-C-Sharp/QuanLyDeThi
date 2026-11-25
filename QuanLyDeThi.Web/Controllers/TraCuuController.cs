using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.DAL;
using QuanLyDeThi.Web.Models;
using QuanLyDeThi.Web.Security;

namespace QuanLyDeThi.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class TraCuuController(TheoDoiService service) : Controller
{
    [HttpGet, Authorize(Roles = "GiaoVien,TruongBoMon")]
    public IActionResult Bai([FromQuery] string? tuKhoa, int? monHocId, int? chuongId, int? mucDo,
        string? trangThai, string? loaiBai)
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        if (nguoi is null) return Forbid();
        var model = new TraCuuBaiModel
        { TuKhoa = tuKhoa, MonHocId = monHocId, ChuongId = chuongId, MucDo = mucDo, TrangThai = trangThai, LoaiBai = loaiBai };
        if (loaiBai is not null && !HinhThucBai.HopLe(loaiBai))
            ModelState.AddModelError("", "Loại bài phải là Tự luận hoặc Trắc nghiệm.");
        if (tuKhoa?.Length > 150) ModelState.AddModelError("", "Từ khóa tối đa 150 ký tự.");
        if (ModelState.IsValid)
            model.Bang = service.TimBai(nguoi, tuKhoa, monHocId, chuongId, mucDo, trangThai, loaiBai);
        foreach (DataRow mon in service.LayMonHoc(nguoi).Rows)
            model.MonHocs.Add(new SelectListItem($"{mon["MaMon"]} - {mon["TenMon"]}", mon["MonHocId"].ToString()));
        if (monHocId is int monId)
            foreach (DataRow c in service.LayChuong(nguoi, monId).Rows)
                model.Chuongs.Add(new SelectListItem($"Chương {c["SoChuong"]} – {c["TenChuong"]}", c["ChuongId"].ToString()));
        return View(model);
    }

    [HttpGet, Authorize(Roles = "GiaoVien,TruongBoMon")]
    public IActionResult BaiChiTiet([FromRoute] int id)
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        if (nguoi is null) return Forbid();
        var bai = service.TimChiTietBai(nguoi, id);
        return bai is null ? NotFound() : View(bai);
    }

    [HttpGet, Authorize(Roles = "KhaoThi")]
    public IActionResult De(string? tuKhoa, int? monHocId, string? trangThai, DateTime? tuNgay, DateTime? denNgay)
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        if (nguoi is null) return Forbid();
        var model = new TraCuuDeModel
        { TuKhoa = tuKhoa, MonHocId = monHocId, TrangThai = trangThai, TuNgay = tuNgay, DenNgay = denNgay };
        var loi = TheoDoiService.KiemTraNgay(tuNgay, denNgay);
        if (loi is not null) ModelState.AddModelError("", loi);
        if (tuKhoa?.Length > 150) ModelState.AddModelError("", "Từ khóa tối đa 150 ký tự.");
        if (ModelState.IsValid)
            model.Bang = service.TimDe(nguoi, tuKhoa, monHocId, trangThai, tuNgay, denNgay);
        foreach (DataRow mon in service.LayMonHoc(nguoi).Rows)
            model.MonHocs.Add(new SelectListItem($"{mon["MaMon"]} - {mon["TenMon"]}", mon["MonHocId"].ToString()));
        return View(model);
    }
}
