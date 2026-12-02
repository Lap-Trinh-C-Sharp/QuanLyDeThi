using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.Web.Models;

public class DeThiCreateModel
{
    public int? MonHocId { get; set; }
    public string LoaiDe { get; set; } = HinhThucBai.TuLuan;
    public string? TenDe { get; set; }
    public string? NamHoc { get; set; }
    public int? HocKy { get; set; }
    public int? ThoiGianLamBai { get; set; } = 60;
    public string? ThangDiem { get; set; } = "10";
    public string? TongDiemMuc1 { get; set; } = "0";
    public string? TongDiemMuc2 { get; set; } = "0";
    public string? TongDiemMuc3 { get; set; } = "0";
    public List<ChuongDeModel> Chuongs { get; set; } = new();

    [BindNever]
    public List<SelectListItem> MonHocs { get; } = new();
}

public class ChuongDeModel
{
    public int ChuongId { get; set; }
    public int SoBaiMuc1 { get; set; }
    public int SoBaiMuc2 { get; set; }
    public int SoBaiMuc3 { get; set; }

    [BindNever] public int SoChuong { get; set; }
    [BindNever] public string TenChuong { get; set; } = "";
    [BindNever] public int CoMuc1 { get; set; }
    [BindNever] public int CoMuc2 { get; set; }
    [BindNever] public int CoMuc3 { get; set; }
}
