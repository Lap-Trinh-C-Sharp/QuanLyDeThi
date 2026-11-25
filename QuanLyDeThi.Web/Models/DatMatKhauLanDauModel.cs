using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThi.Web.Models;

public class DatMatKhauLanDauModel
{
    [Display(Name = "Mật khẩu mới")]
    [Required(ErrorMessage = "Hãy nhập mật khẩu mới.")]
    [StringLength(256, MinimumLength = 12, ErrorMessage = "Mật khẩu mới cần từ 12 đến 256 ký tự.")]
    public string? MatKhauMoi { get; set; }

    [Display(Name = "Nhập lại mật khẩu mới")]
    [Required(ErrorMessage = "Hãy nhập lại mật khẩu mới.")]
    [Compare(nameof(MatKhauMoi), ErrorMessage = "Hai mật khẩu không khớp.")]
    public string? NhapLai { get; set; }
}
