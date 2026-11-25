using System.ComponentModel.DataAnnotations;

namespace QuanLyDeThi.Web.Models;

public class DatLaiMatKhauModel : DatMatKhauLanDauModel
{
    [Display(Name = "Tên đăng nhập")]
    [Required(ErrorMessage = "Hãy nhập tên đăng nhập.")]
    [StringLength(50, ErrorMessage = "Tên đăng nhập có tối đa 50 ký tự.")]
    public string? TenDangNhap { get; set; }

    [Display(Name = "Mã đặt lại mật khẩu")]
    [Required(ErrorMessage = "Hãy nhập mã nhận qua email.")]
    [RegularExpression("^[0-9A-Fa-f]{32}$", ErrorMessage = "Mã đặt lại gồm 32 ký tự như trong email.")]
    public string? MaDatLai { get; set; }
}
