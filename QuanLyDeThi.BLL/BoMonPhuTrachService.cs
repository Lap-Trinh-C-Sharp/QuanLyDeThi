using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public sealed class BoMonPhuTrachService(BoMonPhuTrachRepository repository)
{
    public DataTable LayDanhSach(int? nganhId = null, string? tuKhoa = null) => repository.LayDanhSach(nganhId, tuKhoa);
    public DataRow? TimTheoId(int id) => repository.TimTheoId(id);
    public string? Luu(int? id, int? nganhId, string? ten, int actorId)
    {
        var tenDaTrim = ten?.Trim() ?? "";
        if (nganhId is null or <= 0) return "Bạn cần chọn ngành.";
        if (tenDaTrim.Length is 0 or > 100) return "Tên bộ môn phụ trách phải có từ 1 đến 100 ký tự.";
        return repository.Luu(id, nganhId.Value, tenDaTrim, actorId);
    }
    public string? Xoa(int id, int actorId) => id <= 0 ? "Mã bộ môn phụ trách không hợp lệ." : repository.Xoa(id, actorId);
}
