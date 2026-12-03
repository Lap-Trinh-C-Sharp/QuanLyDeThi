using System.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public sealed class MonHocDanhSachModel(DataTable bang)
{
    public DataTable Bang { get; } = bang;
    public string? TuKhoa { get; set; }
    public Dictionary<int, TruongBoMonMonHoc> TruongBoMonTheoMon { get; } = new();
    public Dictionary<int, List<SelectListItem>> TruongBoMonsTheoNganh { get; } = new();
}

public sealed record TruongBoMonMonHoc(int TaiKhoanId, string TenHienThi);
