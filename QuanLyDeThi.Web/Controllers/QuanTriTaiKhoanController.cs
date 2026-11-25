using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;
using QuanLyDeThi.Web.Services;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "QuanTriVien")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class QuanTriTaiKhoanController(QuanTriTaiKhoanService service, GuiMatKhauTam guiThu) : Controller
{
    private int? NguoiThucHienId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id > 0 ? id : null;

    [HttpGet]
    public IActionResult Index(string? tuKhoa, string? vaiTro, int? boMonId, bool? biKhoa)
    {
        var model = new QuanTriTaiKhoanDanhSachModel(service.LayDanhSach(tuKhoa, vaiTro, boMonId, biKhoa))
        { TuKhoa = tuKhoa, VaiTro = vaiTro, BoMonId = boMonId, BiKhoa = biKhoa };
        DienBoMon(model.BoMons);
        return View(model);
    }

    [HttpGet] public IActionResult Create() => HienThiForm(new QuanTriTaiKhoanModel());
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Create(QuanTriTaiKhoanModel model) => Luu(null, model);

    [HttpGet]
    public IActionResult Edit([FromRoute] int id)
    {
        var row = service.TimTheoId(id);
        if (row is null) return NotFound();
        if (row["VaiTro"] is "QuanTriVien") return Forbid();
        return HienThiForm(new QuanTriTaiKhoanModel
        {
            TaiKhoanId = id,
            TenDangNhap = (string)row["TenDangNhap"],
            HoTen = row["HoTen"] as string,
            Email = row["Email"] as string,
            VaiTro = (string)row["VaiTro"],
            BoMonId = row["BoMonId"] as int?
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id, QuanTriTaiKhoanModel model)
        => id <= 0 ? NotFound() : await Luu(id, model);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GuiLaiThuKichHoat([FromRoute] int id)
    {
        if (NguoiThucHienId is null) return Forbid();
        var row = service.TimTheoId(id);
        if (row is null) return NotFound();
        if (row["VaiTro"] is "QuanTriVien") return Forbid();
        if (row["CanDatMatKhau"] is not true || row["BiKhoa"] is true)
            TempData["Loi"] = "Chỉ gửi lại thư cho tài khoản đang chờ đặt mật khẩu và không bị khóa.";
        else
            BaoKetQuaGui(await guiThu.GuiKichHoat((string)row["TenDangNhap"], guiLai: true), vuaTao: false);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DatKhoa([FromRoute] int id, [FromForm] bool? biKhoa)
    {
        if (NguoiThucHienId is not int actor) return Forbid();
        if (!ModelState.IsValid || biKhoa is null) return BadRequest();
        var loi = service.DatKhoa(id, biKhoa.Value, actor);
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? (biKhoa.Value ? "Đã khóa tài khoản." : "Đã mở khóa tài khoản.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Luu(int? id, QuanTriTaiKhoanModel model)
    {
        if (NguoiThucHienId is not int actor) return Forbid();
        model.TaiKhoanId = id;
        if (ModelState.IsValid)
        {
            var loi = service.Luu(id, model.TenDangNhap, model.VaiTro, model.BoMonId, actor,
                model.HoTen, model.Email);
            if (loi is null)
            {
                if (id.HasValue)
                    TempData["ThanhCong"] = "Đã cập nhật tài khoản.";
                else
                    BaoKetQuaGui(await guiThu.GuiKichHoat(model.TenDangNhap!), vuaTao: true);
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", loi);
        }
        if (id is int ma)
        {
            var row = service.TimTheoId(ma);
            if (row is null) return NotFound();
            if (row["VaiTro"] is "QuanTriVien") return Forbid();
            model.TenDangNhap = (string)row["TenDangNhap"];
            ModelState.Remove(nameof(model.TenDangNhap));
        }
        return HienThiForm(model);
    }

    private void BaoKetQuaGui(KetQuaGuiThuKichHoat ketQua, bool vuaTao)
    {
        var tienTo = vuaTao ? "Đã thêm tài khoản. " : "";
        if (ketQua == KetQuaGuiThuKichHoat.DaGui)
        {
            TempData["ThanhCong"] = tienTo + "Đã gửi thư chứa mật khẩu tạm thời.";
            return;
        }

        TempData["Loi"] = tienTo + (ketQua switch
        {
            KetQuaGuiThuKichHoat.ChuaCauHinh =>
                "Chức năng gửi thư chưa được cấu hình. Hãy cấu hình ThuDienTu rồi bấm Gửi lại thư.",
            KetQuaGuiThuKichHoat.ChuaCapDuoc =>
                "Chưa cấp được mật khẩu tạm. Kiểm tra trạng thái tài khoản hoặc thử lại sau 2 phút.",
            _ => "Chưa gửi được thư. Kiểm tra cấu hình gửi thư rồi bấm Gửi lại thư sau 2 phút."
        });
    }

    private IActionResult HienThiForm(QuanTriTaiKhoanModel model)
    {
        DienBoMon(model.BoMons);
        return View("Create", model);
    }
    private void DienBoMon(List<SelectListItem> ds)
    {
        ds.Clear();
        foreach (DataRow row in service.LayBoMon().Rows)
            ds.Add(new SelectListItem((string)row["TenBoMon"], ((int)row["BoMonId"]).ToString()));
    }
}
