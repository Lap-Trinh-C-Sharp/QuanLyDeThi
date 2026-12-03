using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class MonHocService(MonHocRepository repository)
{
    public DataTable LayDanhSach(string? tuKhoa = null, int? boMonId = null)
        => repository.LayDanhSach(tuKhoa?.Trim(), boMonId);

    public DataTable LayBoMon() => repository.LayBoMon();

    public IReadOnlyList<int> LayNganhIds(int monHocId)
        => repository.LayNganhIds(monHocId);

    public string? Them(string? maMon, string? tenMon, int? soTinChi, IReadOnlyCollection<int>? nganhIds)
        => Luu(null, maMon, tenMon, soTinChi, nganhIds);

    public string? Sua(int id, string? maMon, string? tenMon, int? soTinChi, IReadOnlyCollection<int>? nganhIds)
        => id <= 0 ? "Môn học không hợp lệ." : Luu(id, maMon, tenMon, soTinChi, nganhIds);

    private string? Luu(int? id, string? maMon, string? tenMon, int? soTinChi,
        IReadOnlyCollection<int>? nganhIds)
    {
        var ma = maMon?.Trim() ?? "";
        var ten = tenMon?.Trim() ?? "";
        if (ma.Length is 0 or > 20) return "Mã môn phải có từ 1 đến 20 ký tự.";
        if (ten.Length is 0 or > 150) return "Tên môn phải có từ 1 đến 150 ký tự.";
        if (soTinChi is null or <= 0) return "Số tín chỉ phải lớn hơn 0.";

        var nganhHopLe = nganhIds?.Where(id => id > 0).Distinct().ToArray() ?? [];
        if (nganhHopLe.Length == 0) return "Hãy chọn ít nhất một ngành áp dụng môn học này.";

        return id.HasValue
            ? repository.Sua(id.Value, ma, ten, soTinChi.Value, nganhHopLe)
            : repository.Them(ma, ten, soTinChi.Value, nganhHopLe);
    }

    public string? Xoa(int id)
        => id <= 0 ? "Mã môn học không hợp lệ." : repository.Xoa(id);
}
