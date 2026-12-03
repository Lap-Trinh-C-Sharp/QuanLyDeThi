using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public class MonHocCreateModel
{
    public string? MaMon { get; set; }
    public string? TenMon { get; set; }
    public int? SoTinChi { get; set; } = 3;
    public int? BoMonId { get; set; }

    [BindNever]
    public List<SelectListItem> BoMons { get; set; } = new();

    [BindNever]
    public int? MonHocId { get; set; }
}
