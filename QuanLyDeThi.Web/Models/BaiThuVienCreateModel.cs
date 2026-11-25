using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public class BaiThuVienCreateModel
{
    [BindNever]
    public int? BaiId { get; set; }

    public int? MonHocId { get; set; }
    public int? ChuongId { get; set; }
    public int? MucDo { get; set; }
    public string? NoiDung { get; set; }
    public string? DapAn { get; set; }
    public string? HuongDanCham { get; set; }

    [BindNever]
    public string? LyDoYeuCauSua { get; set; }

    [BindNever]
    public List<SelectListItem> MonHocs { get; } = new();

    [BindNever]
    public List<SelectListItem> Chuongs { get; } = new();
}
