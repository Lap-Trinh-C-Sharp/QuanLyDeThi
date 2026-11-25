using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "TruongBoMon")]
public class DuyetBaiController(BaiThuVienService service) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (LayNguoiDuyet() is not { } nguoiDuyet)
            return Forbid();

        return View(service.LayChoDuyet(nguoiDuyet.BoMonId, nguoiDuyet.Id));
    }

    [HttpGet]
    public IActionResult DeNghiNgungSuDung()
    {
        if (LayNguoiDuyet() is not { } nguoiDuyet)
            return Forbid();

        return View(service.LayDeNghiNgungSuDung(nguoiDuyet.BoMonId, nguoiDuyet.Id));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult XuLyDeNghiNgungSuDung([FromRoute] int id, [FromForm] bool? chapThuan, [FromForm] string? lyDo)
    {
        if (LayNguoiDuyet() is not { } nguoiDuyet)
            return Forbid();

        var loi = ModelState.IsValid && id > 0 && chapThuan is bool duyet
            ? service.XuLyDeNghiNgungSuDung(id, nguoiDuyet.BoMonId, nguoiDuyet.Id, duyet, lyDo)
            : "Hãy chọn Chấp thuận hoặc Từ chối trên một đề nghị đang chờ xử lý.";
        TempData[loi is null ? "ThanhCong" : "Loi"] = loi ?? (chapThuan == true
            ? "Đã chấp thuận. Bài đã chuyển sang Ngừng sử dụng."
            : "Đã từ chối đề nghị. Bài vẫn ở trạng thái Sẵn sàng.");
        return RedirectToAction(nameof(DeNghiNgungSuDung));
    }

    [HttpGet]
    public IActionResult ChiTiet([FromRoute] int id)
    {
        if (LayNguoiDuyet() is not { } nguoiDuyet)
            return Forbid();

        var bai = service.TimBaiChoDuyet(id, nguoiDuyet.BoMonId, nguoiDuyet.Id);

        if (bai is null)
        {
            TempData["ThanhCong"] =
                "Bài không còn trong danh sách chờ duyệt. Có thể bài đã được xử lý trước đó.";
            return RedirectToAction(nameof(Index));
        }

        return HienThiChiTiet(bai);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XuLy([FromRoute] int id, [FromForm] int luotGui,
        [FromForm] bool? chapNhan, [FromForm] string? lyDo)
    {
        if (LayNguoiDuyet() is not { } nguoiDuyet)
            return Forbid();

        if (ModelState.IsValid && chapNhan is bool duyet)
        {
            var loi = service.XuLyDuyet(id, luotGui, nguoiDuyet.BoMonId, nguoiDuyet.Id, duyet, lyDo);
            if (loi is null)
            {
                TempData["ThanhCong"] = duyet
                    ? "Đã duyệt bài. Bài đã chuyển sang Sẵn sàng."
                    : "Đã gửi yêu cầu sửa cho Giáo viên.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", loi);
        }
        else
        {
            ModelState.AddModelError("", "Hãy chọn Duyệt bài hoặc Yêu cầu sửa.");
        }

        var bai = service.TimBaiChoDuyet(id, nguoiDuyet.BoMonId, nguoiDuyet.Id);
        if (bai is null || (int)bai["LuotGui"] != luotGui)
        {
            TempData["Loi"] = "Lượt gửi đã thay đổi. Hãy mở lại bài từ danh sách.";
            return RedirectToAction(nameof(Index));
        }

        return HienThiChiTiet(bai, lyDo);
    }

    private IActionResult HienThiChiTiet(DataRow bai, string? lyDo = null)
        => View("ChiTiet", new DuyetBaiModel(bai) { LyDo = lyDo });

    private (int Id, int BoMonId)? LayNguoiDuyet()
    {
        if (!int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) || id <= 0)
            return null;

        if (!int.TryParse(User.FindFirst("BoMonId")?.Value, out var boMonId) || boMonId <= 0)
            return null;

        return (id, boMonId);
    }
}
