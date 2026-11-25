using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class MonHocService(MonHocRepository repository)
{
    public DataTable LayDanhSach(string? tuKhoa = null, int? boMonId = null)
    => repository.LayDanhSach(tuKhoa?.Trim(), boMonId);

    public DataTable LayBoMon() => repository.LayBoMon();

    public DataRow? TimTheoId(int id, int boMonId)
    => repository.TimTheoId(id, boMonId);

    public string? Them(string? maMon, string? tenMon, int? soTinChi, int? boMonId)
        => Luu(null, maMon, tenMon, soTinChi, boMonId);

    public string? Sua(int id, string? maMon, string? tenMon, int? soTinChi, int? boMonId)
        => Luu(id, maMon, tenMon, soTinChi, boMonId);

    private string? Luu(int? id, string? maMon, string? tenMon, int? soTinChi, int? boMonId)
    {
        var ma = maMon?.Trim() ?? "";
        var ten = tenMon?.Trim() ?? "";

        if (ma.Length == 0 || ma.Length > 20)
            return "Mã môn phải có từ 1 đến 20 ký tự.";

        if (ten.Length == 0 || ten.Length > 150)
            return "Tên môn phải có từ 1 đến 150 ký tự.";

        if (soTinChi is null or <= 0)
            return "Số tín chỉ phải lớn hơn 0.";

        if (boMonId is null or <= 0)
            return "Bạn cần chọn bộ môn.";

        return id.HasValue
            ? repository.Sua(id.Value, ma, ten, soTinChi.Value, boMonId.Value)
            : repository.Them(ma, ten, soTinChi.Value, boMonId.Value);
    }
    public string? Xoa(int id, int boMonId)
    {
        if (id <= 0)
            return "Môn học không hợp lệ.";

        return repository.Xoa(id, boMonId);
    }
}