using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class ChuongService(ChuongRepository repository, MonHocRepository monHocRepository)
{
    public DataTable LayMonHoc(int? boMonId) => monHocRepository.LayDanhSach(boMonId: boMonId);

    public DataTable LayDanhSach(int? monHocId, int? boMonId) => repository.LayDanhSach(monHocId, boMonId);

    public DataRow? TimTheoId(int chuongId, int? boMonId) => repository.TimTheoId(chuongId, boMonId);

    public string? Luu(int? chuongId, int? boMonId, int? monHocId, int? soChuong, string? tenChuong)
    {
        if (monHocId is null or <= 0)
            return "Bạn cần chọn môn học.";
        if (soChuong is null or <= 0)
            return "Số chương phải là số nguyên lớn hơn 0.";

        var ten = tenChuong?.Trim() ?? "";
        if (ten.Length is 0 or > 150)
            return "Tên chương phải có từ 1 đến 150 ký tự.";

        return repository.Luu(chuongId, boMonId, monHocId.Value, soChuong.Value, ten);
    }

    public string? Xoa(int chuongId, int? boMonId)
        => chuongId <= 0 ? "Mã chương không hợp lệ." : repository.Xoa(chuongId, boMonId);
}
