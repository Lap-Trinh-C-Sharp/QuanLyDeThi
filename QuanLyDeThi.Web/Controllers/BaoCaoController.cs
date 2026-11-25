using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.BLL;
using QuanLyDeThi.Web.Models;
using QuanLyDeThi.Web.Security;

namespace QuanLyDeThi.Web.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class BaoCaoController(TheoDoiService service) : Controller
{
    [HttpGet]
    public IActionResult Index(int? monHocId, DateTime? tuNgay, DateTime? denNgay)
    {
        var nguoi = NguoiDungHienTai.Lay(User);
        if (nguoi is null) return Forbid();
        var model = new BaoCaoModel { MonHocId = monHocId, TuNgay = tuNgay, DenNgay = denNgay, VaiTro = nguoi.VaiTro };
        var loi = TheoDoiService.KiemTraNgay(tuNgay, denNgay);
        if (loi is not null) ModelState.AddModelError("", loi);
        if (ModelState.IsValid)
        {
            if (nguoi.VaiTro is "GiaoVien" or "TruongBoMon" or "QuanTriVien")
            {
                model.Bai = service.BaoCaoBai(nguoi, monHocId, tuNgay, denNgay);
                model.DongGop = service.BaoCaoDongGop(nguoi, monHocId, tuNgay, denNgay);
            }
            if (nguoi.VaiTro is "KhaoThi" or "QuanTriVien")
                model.De = service.BaoCaoDe(nguoi, monHocId, tuNgay, denNgay);
        }
        foreach (DataRow mon in service.LayMonHoc(nguoi).Rows)
            model.MonHocs.Add(new SelectListItem($"{mon["MaMon"]} - {mon["TenMon"]}", mon["MonHocId"].ToString()));
        return View(model);
    }
}
