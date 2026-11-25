using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyDeThi.Web.Controllers;

[Authorize(Roles = "TruongBoMon")]
public class DuyetDeController : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "DuyetBai");
}
