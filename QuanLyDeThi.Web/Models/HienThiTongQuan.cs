using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace QuanLyDeThi.Web.Models;

public record TrangThaiTongQuan(string Ma, string Ten, string Mau, long SoBai);

internal static class HienThiTongQuan
{
    public static string? TaoVongTrangThai(long tong, IEnumerable<TrangThaiTongQuan> trangThais)
    {
        if (tong == 0) return null;
        var coSoLieu = trangThais.Where(muc => muc.SoBai > 0).ToArray();
        if (coSoLieu.Length == 0) return null;
        if (coSoLieu.Length == 1) return $"var(--overview-{coSoLieu[0].Mau})";

        var khoangMau = new List<string>();
        long luyKe = 0;
        string PhanTram(long soLuong) => (100m * soLuong / tong).ToString("0.####", CultureInfo.InvariantCulture);
        foreach (var muc in coSoLieu)
        {
            var dau = PhanTram(luyKe);
            luyKe += muc.SoBai;
            khoangMau.Add($"var(--overview-{muc.Mau}) {dau}% {PhanTram(luyKe)}%");
        }
        return $"conic-gradient({string.Join(", ", khoangMau)})";
    }

    public static string RutGon(string? noiDung)
        => string.Join(" ", (noiDung ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
