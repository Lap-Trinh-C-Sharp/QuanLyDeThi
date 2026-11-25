using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class BaiThuVienService(
    BaiThuVienRepository repository, MonHocRepository monHocRepository)
{
    public DataTable LayDanhSach(int nguoiTaoId, int boMonId)
        => repository.LayDanhSach(nguoiTaoId, boMonId);

    public string? Xoa(int baiId, int nguoiTaoId, int boMonId)
        => baiId <= 0 ? "Mã bài không hợp lệ." : repository.Xoa(baiId, nguoiTaoId, boMonId);

    public DataTable LayMonHoc(int boMonId)
        => monHocRepository.LayDanhSach(boMonId: boMonId);

    public DataTable LayChuong(int monHocId, int boMonId)
        => repository.LayChuong(monHocId, boMonId);

    public DataRow? TimBaiDeSua(int baiId, int nguoiTaoId, int boMonId)
        => repository.TimBaiDeSua(baiId, nguoiTaoId, boMonId);

    public string? LuuBai(int? baiId, int nguoiTaoId, int boMonId,
        int? monHocId, int? chuongId, int? mucDo, string? noiDung, string? dapAn,
        string? huongDanCham, bool guiDuyet)
    {
        if (monHocId is null or <= 0)
            return "Bạn cần chọn môn học.";

        if (chuongId is null or <= 0)
            return "Bạn cần chọn chương thuộc môn học.";

        if (mucDo is null or < 1 or > 3)
            return "Bạn cần chọn mức độ từ 1 đến 3.";

        if (guiDuyet && (string.IsNullOrWhiteSpace(noiDung) ||
            string.IsNullOrWhiteSpace(dapAn) || string.IsNullOrWhiteSpace(huongDanCham)))
        {
            return "Điền đủ nội dung, đáp án và hướng dẫn chấm trước khi gửi duyệt.";
        }

        var daLuu = repository.LuuBai(
            baiId, nguoiTaoId, boMonId, monHocId.Value, chuongId.Value, (byte)mucDo.Value,
            noiDung, dapAn, huongDanCham, guiDuyet);

        return daLuu ? null : "Không lưu được. Hãy kiểm tra môn học, chương và trạng thái của bài.";
    }

    public DataTable LayChoDuyet(int boMonId, int nguoiDuyetId)
        => repository.LayChoDuyet(boMonId, nguoiDuyetId);

    public DataRow? TimBaiChoDuyet(int baiId, int boMonId, int nguoiDuyetId)
        => repository.TimBaiChoDuyet(baiId, boMonId, nguoiDuyetId);

    public string? XuLyDuyet(int baiId, int luotGui, int boMonId, int nguoiDuyetId,
        bool chapNhan, string? lyDo)
    {
        if (baiId <= 0 || luotGui <= 0)
            return "Lượt gửi không hợp lệ. Hãy mở lại bài từ danh sách chờ duyệt.";

        if (chapNhan)
        {
            var bai = repository.TimBaiChoDuyet(baiId, boMonId, nguoiDuyetId);
            if (bai is null || (int)bai["LuotGui"] != luotGui)
                return "Lượt gửi đã thay đổi. Hãy mở lại bài từ danh sách.";

            if (bai["ChuongId"] is not int chuongId || chuongId <= 0)
                return "Bài chưa có chương. Hãy yêu cầu Giáo viên bổ sung chương rồi gửi duyệt lại.";
        }

        var ghiChu = chapNhan ? null : lyDo?.Trim();
        if (!chapNhan && (string.IsNullOrEmpty(ghiChu) || ghiChu.Length > 500))
            return "Nhập lý do yêu cầu sửa, tối đa 500 ký tự.";

        return repository.XuLyDuyet(baiId, luotGui, boMonId, nguoiDuyetId, chapNhan, ghiChu)
            ? null
            : "Lượt gửi này không còn chờ duyệt. Hãy mở lại danh sách.";
    }
}
