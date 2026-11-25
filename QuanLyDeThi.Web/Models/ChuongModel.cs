using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public class ChuongModel
{
    [BindNever]
    public int? ChuongId { get; set; }

    [Required(ErrorMessage = "Bạn cần chọn môn học.")]
    public int? MonHocId { get; set; }

    [Required(ErrorMessage = "Bạn cần nhập số chương.")]
    [Range(1, int.MaxValue, ErrorMessage = "Số chương phải lớn hơn 0.")]
    public int? SoChuong { get; set; }

    [Required(ErrorMessage = "Bạn cần nhập tên chương.")]
    [StringLength(150, ErrorMessage = "Tên chương tối đa 150 ký tự.")]
    public string? TenChuong { get; set; }

    [BindNever]
    public List<SelectListItem> MonHocs { get; } = new();
}

public class ChuongDanhSachModel(DataTable danhSach, int? monHocId)
{
    public DataTable DanhSach { get; } = danhSach;
    public int? MonHocId { get; } = monHocId;
    public List<SelectListItem> MonHocs { get; } = new();
}
