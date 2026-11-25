using System.Collections.Generic;
using System.Data;

namespace QuanLyDeThi.Web.Models;

public class DiemBaiModel
{
    public int ThuTu { get; set; }
    public string? Diem { get; set; }
}

public class DeThiXemTruocModel(DataTable chiTiet, List<DiemBaiModel> diem)
{
    public DataTable ChiTiet { get; } = chiTiet;
    public List<DiemBaiModel> Diem { get; } = diem;

    public static string TenTrangThai(string? trangThai) => trangThai switch
    {
        "Nhap" => "Nháp",
        "ChoDuyet" => "Chờ duyệt",
        "DaDuyet" => "Đã duyệt",
        "YeuCauSua" => "Yêu cầu sửa",
        "SanSangIn" => "Sẵn sàng in",
        _ => "Chưa xác định"
    };
}
