using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.Web.Models;

public sealed class BaiThuVienBatchCreateModel
{
    public int? MonHocId { get; set; }
    public int? ChuongId { get; set; }
    public string LoaiBai { get; set; } = HinhThucBai.TuLuan;
    public List<BaiThuVienBatchItemModel> Items { get; set; } = new() { new() };

    [BindNever]
    public List<SelectListItem> MonHocs { get; } = new();

    [BindNever]
    public List<SelectListItem> Chuongs { get; } = new();
}

public sealed class BaiThuVienBatchItemModel
{
    public int? MucDo { get; set; }
    public string? NoiDung { get; set; }
    public string? PhuongAnA { get; set; }
    public string? PhuongAnB { get; set; }
    public string? PhuongAnC { get; set; }
    public string? PhuongAnD { get; set; }
    public string? DapAn { get; set; }
    public string? HuongDanCham { get; set; }
}
