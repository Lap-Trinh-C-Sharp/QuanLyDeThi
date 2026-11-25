using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace QuanLyDeThi.Web.Models;

public class QuanTriTaiKhoanModel
{
    [BindNever] public int? TaiKhoanId { get; set; }
    public string? TenDangNhap { get; set; }
    [Display(Name = "Họ và tên")]
    [StringLength(150, ErrorMessage = "Họ và tên có tối đa 150 ký tự.")]
    public string? HoTen { get; set; }
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(254, ErrorMessage = "Email có tối đa 254 ký tự.")]
    public string? Email { get; set; }
    public string? VaiTro { get; set; }
    public int? BoMonId { get; set; }
    [BindNever] public List<SelectListItem> BoMons { get; } = new();
}

public class QuanTriTaiKhoanDanhSachModel(DataTable bang)
{
    public DataTable Bang { get; } = bang;
    public string? TuKhoa { get; set; }
    public string? VaiTro { get; set; }
    public int? BoMonId { get; set; }
    public bool? BiKhoa { get; set; }
    public List<SelectListItem> BoMons { get; } = new();
}

public class BoMonModel
{
    [BindNever] public int? BoMonId { get; set; }
    public string? TenBoMon { get; set; }
}
