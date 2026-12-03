namespace QuanLyDeThi.DAL;

public static class HinhThucBai
{
    public const string TuLuan = "TuLuan";
    public const string TracNghiem = "TracNghiem";
    public const string HonHop = "HonHop";

    public static bool HopLe(string? loai) => loai is TuLuan or TracNghiem;
    public static bool HopLeLoaiDe(string? loai) => loai is TuLuan or TracNghiem or HonHop;

    public static string[] LoaiBaiTrongDe(string loaiDe) => loaiDe switch
    {
        TuLuan => [TuLuan],
        TracNghiem => [TracNghiem],
        HonHop => [TracNghiem, TuLuan],
        _ => []
    };

    public static string TenHienThi(string? loai) => loai switch
    {
        TuLuan => "Tự luận",
        TracNghiem => "Trắc nghiệm",
        HonHop => "Hỗn hợp (trắc nghiệm và tự luận)",
        _ => "Không xác định"
    };
}

public sealed record PhuongAnTracNghiem(string? A, string? B, string? C, string? D);
