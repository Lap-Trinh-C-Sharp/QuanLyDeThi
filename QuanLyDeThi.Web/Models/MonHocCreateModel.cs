using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public class MonHocCreateModel
{
    public string? MaMon { get; set; }
    public string? TenMon { get; set; }
    public int? SoTinChi { get; set; } = 3;
    public List<int> NganhIds { get; set; } = new();

    [BindNever]
    public List<SelectListItem> Nganhs { get; set; } = new();

    [BindNever]
    public int? MonHocId { get; set; }
}
