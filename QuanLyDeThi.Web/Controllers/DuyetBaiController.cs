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
        return bai is null ? NotFound() : HienThiChiTiet(bai);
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
                var cacBaiConLai = service.LayChoDuyet(nguoiDuyet.BoMonId, nguoiDuyet.Id);
                var moTa = duyet ? "Đã duyệt bài." : "Đã gửi yêu cầu sửa bài.";
                if (cacBaiConLai.Rows.Count > 0)
                {
                    var baiTiepTheoId = Convert.ToInt32(cacBaiConLai.Rows[0]["BaiId"]);
                    TempData["ThanhCong"] = moTa + " Đang mở bài chờ duyệt tiếp theo.";
                    return RedirectToAction(nameof(ChiTiet), new { id = baiTiepTheoId });
                }

                TempData["ThanhCong"] = moTa + " Hiện không còn bài chờ duyệt.";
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

    private (int Id, int? BoMonId)? LayNguoiDuyet()
    {
        if (!int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) || id <= 0)
            return null;

        int? boMonId = int.TryParse(User.FindFirst("BoMonId")?.Value, out var parsedBoMonId)
            && parsedBoMonId > 0 ? parsedBoMonId : null;
        return (id, boMonId);
    }
}
