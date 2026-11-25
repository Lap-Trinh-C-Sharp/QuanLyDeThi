namespace QuanLyDeThi.DAL;

public static class HinhThucBai
{
    public const string TuLuan = "TuLuan";
    public const string TracNghiem = "TracNghiem";

    public static bool HopLe(string? loai) => loai is TuLuan or TracNghiem;
}

public sealed record PhuongAnTracNghiem(string? A, string? B, string? C, string? D);
