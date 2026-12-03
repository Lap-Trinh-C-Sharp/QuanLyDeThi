using System.Data;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public sealed class BoMonPhuTrachModel
{
    [BindNever] public int? BoMonPhuTrachId { get; set; }
    public int? NganhId { get; set; }
    public string? TenBoMon { get; set; }
    [BindNever] public List<SelectListItem> Nganhs { get; } = new();
}
