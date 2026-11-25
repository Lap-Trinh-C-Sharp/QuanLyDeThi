using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class QuanTriTaiKhoanService(QuanTriTaiKhoanRepository repository, MonHocRepository monHocRepository)
{
    private readonly PasswordHasher<string> boBam = new();
    public DataTable LayBoMon() => monHocRepository.LayBoMon();
    public DataTable LayDanhSach(string? tuKhoa, string? vaiTro, int? boMonId, bool? biKhoa)
        => repository.LayDanhSach(tuKhoa, vaiTro, boMonId, biKhoa);
    public DataRow? TimTheoId(int id) => repository.TimTheoId(id);

    public string? Luu(int? id, string? tenDangNhap, string? vaiTro, int? boMonId,
        int nguoiThucHienId, string? hoTen, string? email)
    {
        var ten = tenDangNhap?.Trim().ToLowerInvariant() ?? "";
        if (id is int ma)
        {
            var cu = repository.TimTheoId(ma);
            if (cu is null) return "Tài khoản không còn tồn tại.";
            if (cu["VaiTro"] is "QuanTriVien") return "Tài khoản quản trị gốc được bảo vệ và không thể sửa tại đây.";
            ten = (string)cu["TenDangNhap"];
        }
        if (ten.Length is 0 or > 50) return "Tên đăng nhập phải có từ 1 đến 50 ký tự.";
        if (vaiTro is not ("GiaoVien" or "TruongBoMon" or "KhaoThi"))
            return "Chỉ có thể cấp vai trò Giáo viên, Trưởng bộ môn hoặc Khảo thí tại đây.";
        if (boMonId is <= 0 || (boMonId is null && vaiTro != "KhaoThi"))
            return "Bạn cần chọn bộ môn hợp lệ.";
        hoTen = string.IsNullOrWhiteSpace(hoTen) ? null : hoTen.Trim();
        email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (hoTen is null && id is null) return "Bạn cần nhập họ và tên.";
        if (hoTen is { Length: > 150 }) return "Họ và tên có tối đa 150 ký tự.";
        if (email is null && id is null) return "Bạn cần nhập email.";
        if (email is not null && (email.Length > 254 || email.Any(char.IsWhiteSpace)
            || !new EmailAddressAttribute().IsValid(email)))
            return "Email không hợp lệ hoặc dài hơn 254 ký tự.";
        var hash = id is null ? boBam.HashPassword(ten, RandomNumberGenerator.GetHexString(32)) : null;
        return repository.Luu(id, ten, hash, vaiTro, boMonId, nguoiThucHienId, hoTen, email);
    }

    public string? DatKhoa(int id, bool biKhoa, int nguoiThucHienId)
        => id <= 0 ? "Mã tài khoản không hợp lệ." : repository.DatKhoa(id, biKhoa, nguoiThucHienId);

    public string? KhoiPhucQuanTriGoc(string tenDangNhap, string matKhauMoi)
    {
        var ten = tenDangNhap.Trim().ToLowerInvariant();
        if (ten.Length is 0 or > 50 || string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length is < 12 or > 256)
            return "Nhập đúng tên tài khoản và mật khẩu mới dài từ 12 đến 256 ký tự.";
        return repository.KhoiPhucQuanTriGoc(ten, boBam.HashPassword(ten, matKhauMoi));
    }
}
