using System;

namespace QuanLyDeThi.Web.Models;

public static class HienThi
{
    public static string LoaiBai(string? giaTri)
        => giaTri == QuanLyDeThi.DAL.HinhThucBai.HonHop
            ? "Hỗn hợp (trắc nghiệm và tự luận)"
            : (giaTri == QuanLyDeThi.DAL.HinhThucBai.TracNghiem ? "Trắc nghiệm" : "Tự luận");

    public static string VaiTro(string? giaTri) => giaTri switch
    {
        "GiaoVien" => "Giáo viên",
        "TruongBoMon" => "Trưởng bộ môn",
        "KhaoThi" => "Khảo thí",
        "QuanTriVien" => "Quản trị viên",
        _ => giaTri ?? ""
    };
    public static string TrangThaiBai(string? giaTri) => giaTri switch
    {
        "Nhap" => "Nháp",
        "ChoDuyet" => "Chờ duyệt",
        "YeuCauSua" => "Yêu cầu sửa",
        "SanSang" => "Sẵn sàng",
        "NgungSuDung" => "Ngừng sử dụng",
        _ => giaTri ?? ""
    };
    public static string HanhDong(string? giaTri) => giaTri switch
    {
        "ThemBai" => "Thêm bài nháp",
        "SuaBai" => "Sửa bài",
        "XoaBai" => "Xóa bài chưa sử dụng",
        "GuiDuyetBai" => "Gửi duyệt bài",
        "DuyetBai" => "Duyệt bài",
        "TraBai" => "Yêu cầu sửa bài",
        "DeNghiNgungSuDung" => "Đề nghị ngừng sử dụng bài",
        "NgungSuDungBai" => "Chấp thuận ngừng sử dụng bài",
        "TuChoiNgungSuDungBai" => "Từ chối ngừng sử dụng bài",
        "TaoDeTheoChuong" => "Tạo đề theo chương",
        "ChotDe" => "Chốt đề",
        "MoBanInDe" => "Mở bản in đề",
        "MoBanInDapAn" => "Mở bản in đáp án",
        "ThemTaiKhoan" => "Thêm tài khoản",
        "SuaTaiKhoan" => "Sửa tài khoản",
        "KhoaTaiKhoan" => "Khóa tài khoản",
        "MoKhoaTaiKhoan" => "Mở khóa tài khoản",
        "ThemBoMon" => "Thêm ngành",
        "SuaBoMon" => "Sửa ngành",
        "XoaBoMon" => "Xóa ngành",
        "ThemNganh" => "Thêm ngành",
        "SuaNganh" => "Sửa ngành",
        "XoaNganh" => "Xóa ngành",
        "GuiDuyet" => "Gửi duyệt đề theo luồng cũ",
        _ => giaTri ?? ""
    };
    public static string GioVietNam(object giaTri)
    {
        if (giaTri is not DateTime thoiDiem) return "";
        var muiGio = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(thoiDiem, DateTimeKind.Utc), muiGio)
            .ToString("dd/MM/yyyy HH:mm");
    }
}
