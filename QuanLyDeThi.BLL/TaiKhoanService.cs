using Microsoft.AspNetCore.Identity;
using QuanLyDeThi.DAL;
using System.Security.Cryptography;

namespace QuanLyDeThi.BLL;

public record NguoiDungDangNhap(int Id, string TenDangNhap, string VaiTro, int? BoMonId, DateTime? MatKhauTamDen = null,
    DateTime? ThuHoiPhienLuc = null);
public sealed class ThuTaiKhoan(int id, string tenDangNhap, string email, string ma, DateTime hetHan)
{
    public int Id { get; } = id;
    public string TenDangNhap { get; } = tenDangNhap;
    public string Email { get; } = email;
    public string Ma { get; } = ma;
    public DateTime HetHan { get; } = hetHan;
}

public class TaiKhoanService(TaiKhoanRepository repository)
{
    private readonly PasswordHasher<string> boBamMatKhau = new();

    public void TaoTaiKhoanMau(
        string tenDangNhap, string matKhau, string vaiTro, int? boMonId)
    {
        if (vaiTro is not ("GiaoVien" or "TruongBoMon" or "KhaoThi"))
            throw new ArgumentException("Chỉ tạo tài khoản mẫu cho vai trò nghiệp vụ.", nameof(vaiTro));

        if (repository.TimTheoTen(tenDangNhap) is not null)
            return;

        var hash = boBamMatKhau.HashPassword(tenDangNhap, matKhau);
        repository.ThemNeuChuaCo(tenDangNhap, hash, vaiTro, boMonId);
    }

    public NguoiDungDangNhap? KiemTra(string? tenDangNhap, string? matKhau)
    {
        var dinhDanh = tenDangNhap?.Trim() ?? "";

        if (dinhDanh.Length is 0 or > 254 || string.IsNullOrEmpty(matKhau) || matKhau.Length > 256)
            return null;

        var row = dinhDanh.Length <= 50 ? repository.TimTheoTen(dinhDanh.ToLowerInvariant()) : null;
        if (row is null && dinhDanh.Contains('@'))
            row = repository.TimTheoEmail(dinhDanh);

        if (row is null || (bool)row["BiKhoa"])
            return null;
        var ten = (string)row["TenDangNhap"];
        var canDatMatKhau = (bool)row["CanDatMatKhau"];
        var hetHan = row["MatKhauTamDen"] as DateTime?;
        if (canDatMatKhau && (hetHan is null || hetHan <= DateTime.UtcNow))
            return null;

        var ketQua = boBamMatKhau.VerifyHashedPassword(
            ten, (string)row["MatKhauHash"], matKhau);

        if (ketQua == PasswordVerificationResult.Failed)
            return null;

        return new NguoiDungDangNhap(
            (int)row["TaiKhoanId"],
            ten,
            (string)row["VaiTro"],
            row["BoMonId"] as int?,
            canDatMatKhau ? hetHan : null,
            row["ThuHoiPhienLuc"] as DateTime?);
    }

    public ThuTaiKhoan? CapMatKhauTam(string tenDangNhap, bool guiLai = false)
    {
        var ten = tenDangNhap.Trim().ToLowerInvariant();
        if (ten.Length is 0 or > 50) return null;

        const string kyTuMatKhauTam = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";
        var matKhau = RandomNumberGenerator.GetString(kyTuMatKhauTam, 12);
        var row = repository.CapMatKhauTam(ten, boBamMatKhau.HashPassword(ten, matKhau), guiLai);
        return row is null ? null : new ThuTaiKhoan((int)row["TaiKhoanId"], (string)row["TenDangNhap"],
            (string)row["Email"], matKhau, (DateTime)row["MatKhauTamDen"]);
    }

    public void HuyMatKhauTam(ThuTaiKhoan thu) => repository.HuyMatKhauTam(thu.Id, thu.HetHan);

    public ThuTaiKhoan? CapMaDatLai(string tenDangNhap)
    {
        var ten = tenDangNhap.Trim().ToLowerInvariant();
        if (ten.Length is 0 or > 50) return null;

        var ma = RandomNumberGenerator.GetHexString(32);
        var row = repository.CapMaDatLai(ten, BamMaDatLai(ma));
        return row is null ? null : new ThuTaiKhoan((int)row["TaiKhoanId"], (string)row["TenDangNhap"],
            (string)row["Email"], ma, (DateTime)row["MaDatLaiDen"]);
    }

    public void HuyMaDatLai(ThuTaiKhoan thu) => repository.HuyMaDatLai(thu.Id, BamMaDatLai(thu.Ma));

    public string? DatLaiMatKhau(string? tenDangNhap, string? maDatLai, string? matKhauMoi)
    {
        const string loiMa = "Tên đăng nhập hoặc mã đặt lại không hợp lệ, hoặc mã đã hết hạn.";
        var ten = tenDangNhap?.Trim().ToLowerInvariant() ?? "";
        var ma = maDatLai?.Trim() ?? "";
        if (ten.Length is 0 or > 50 || ma.Length != 32 || !ma.All(Uri.IsHexDigit))
            return loiMa;
        if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length is < 12 or > 256)
            return "Mật khẩu mới cần từ 12 đến 256 ký tự.";
        if (string.Equals(matKhauMoi, ma, StringComparison.OrdinalIgnoreCase))
            return "Hãy chọn mật khẩu riêng khác mã nhận qua email.";

        var maHash = BamMaDatLai(ma);
        if (!repository.CoMaDatLai(ten, maHash)) return loiMa;
        var matKhauHash = boBamMatKhau.HashPassword(ten, matKhauMoi);
        return repository.DatLaiMatKhau(ten, maHash, matKhauHash) ? null : loiMa;
    }

    private static byte[] BamMaDatLai(string ma) => SHA256.HashData(Convert.FromHexString(ma));

    public string? DatMatKhauLanDau(int id, DateTime hetHan, string? matKhauMoi, out string? tenDangNhap)
    {
        const string loiPhien = "Mật khẩu tạm đã hết hạn hoặc đã được thay thế. Hãy quay lại trang đăng nhập để thử lại.";
        tenDangNhap = null;
        if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length is < 12 or > 256)
            return "Mật khẩu mới cần từ 12 đến 256 ký tự.";

        var row = repository.TimMatKhauTam(id, hetHan);
        if (row is null) return loiPhien;
        var ten = (string)row["TenDangNhap"];
        if (boBamMatKhau.VerifyHashedPassword(ten, (string)row["MatKhauHash"], matKhauMoi) != PasswordVerificationResult.Failed)
            return "Hãy chọn mật khẩu khác mật khẩu tạm thời.";
        if (!repository.DatMatKhauLanDau(id, hetHan, boBamMatKhau.HashPassword(ten, matKhauMoi)))
            return loiPhien;

        tenDangNhap = ten;
        return null;
    }
}
