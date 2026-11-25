using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class BoMonService(BoMonRepository repository)
{
    public DataTable LayDanhSach(string? tuKhoa = null) => repository.LayDanhSach(tuKhoa);
    public DataRow? TimTheoId(int id) => repository.TimTheoId(id);
    public string? Luu(int? id, string? ten, int nguoiThucHienId)
    {
        var tenBoMon = ten?.Trim() ?? "";
        return tenBoMon.Length is 0 or > 100
            ? "Tên bộ môn phải có từ 1 đến 100 ký tự."
            : repository.Luu(id, tenBoMon, nguoiThucHienId);
    }
    public string? Xoa(int id, int nguoiThucHienId)
        => id <= 0 ? "Mã bộ môn không hợp lệ." : repository.Xoa(id, nguoiThucHienId);
}
