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

    public string? TongDiemTuLuanMuc1 { get; set; } = "0";
    public string? TongDiemTuLuanMuc2 { get; set; } = "0";
    public string? TongDiemTuLuanMuc3 { get; set; } = "0";
    public string? TongDiemTracNghiemMuc1 { get; set; } = "0";
    public string? TongDiemTracNghiemMuc2 { get; set; } = "0";
    public string? TongDiemTracNghiemMuc3 { get; set; } = "0";

    public List<ChuongDeModel> Chuongs { get; set; } = new();

    [BindNever]
    public List<SelectListItem> MonHocs { get; } = new();
}

public class ChuongDeModel
{
    public int ChuongId { get; set; }
    public int SoBaiTuLuanMuc1 { get; set; }
    public int SoBaiTuLuanMuc2 { get; set; }
    public int SoBaiTuLuanMuc3 { get; set; }
    public int SoCauTracNghiemMuc1 { get; set; }
    public int SoCauTracNghiemMuc2 { get; set; }
    public int SoCauTracNghiemMuc3 { get; set; }

    [BindNever] public int SoChuong { get; set; }
    [BindNever] public string TenChuong { get; set; } = "";
    [BindNever] public int CoTuLuanMuc1 { get; set; }
    [BindNever] public int CoTuLuanMuc2 { get; set; }
    [BindNever] public int CoTuLuanMuc3 { get; set; }
    [BindNever] public int CoTracNghiemMuc1 { get; set; }
    [BindNever] public int CoTracNghiemMuc2 { get; set; }
    [BindNever] public int CoTracNghiemMuc3 { get; set; }
}
