using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public class TraCuuBaiModel
{
    public string? LoaiBai { get; set; }
    public string? TuKhoa { get; set; }
    public int? MonHocId { get; set; }
    public int? ChuongId { get; set; }
    public int? MucDo { get; set; }
    public string? TrangThai { get; set; }
    public DataTable Bang { get; set; } = new();
    public List<SelectListItem> MonHocs { get; } = new();
    public List<SelectListItem> Chuongs { get; } = new();
}

public class TraCuuDeModel
{
    public string? TuKhoa { get; set; }
    public int? MonHocId { get; set; }
    public string? TrangThai { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public DataTable Bang { get; set; } = new();
    public List<SelectListItem> MonHocs { get; } = new();
}

public class BaoCaoModel
{
    public int? MonHocId { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public string VaiTro { get; set; } = "";
    public DataTable Bai { get; set; } = new();
    public DataTable DongGop { get; set; } = new();
    public DataTable De { get; set; } = new();
    public List<SelectListItem> MonHocs { get; } = new();
}
