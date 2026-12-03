using System.Data;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public sealed class PhanCongMonHocModel
{
    public int NguoiDungId { get; set; }
    public int MonHocId { get; set; }
    public bool DangHoatDong { get; set; } = true;
    public string VaiTroNguoiDung { get; set; } = "";
    public DataTable PhanCong { get; set; } = new();
    [BindNever] public List<SelectListItem> NguoiDungs { get; } = new();
    [BindNever] public List<SelectListItem> MonHocs { get; } = new();
}
