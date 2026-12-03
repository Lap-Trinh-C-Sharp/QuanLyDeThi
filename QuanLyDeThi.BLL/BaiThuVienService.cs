using System.Collections.Generic;
using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class BaiThuVienService(
    BaiThuVienRepository repository, MonHocRepository monHocRepository)
{
    public DataTable LayDanhSach(int nguoiTaoId, int? boMonId, string? loaiBai = null)
        => repository.LayDanhSach(nguoiTaoId, boMonId, loaiBai);

    public string? Xoa(int baiId, int nguoiTaoId, int? boMonId)
        => baiId <= 0 ? "Mã bài không hợp lệ." : repository.Xoa(baiId, nguoiTaoId, boMonId);

    public DataTable LayMonHoc()
        => monHocRepository.LayDanhSach();

    public DataTable LayMonHoc(int boMonId)
        => monHocRepository.LayDanhSach(boMonId: boMonId);

    public DataTable LayChuong(int monHocId, int? boMonId, int nguoiId, string vaiTro = "GiaoVien")
        => repository.LayChuong(monHocId, boMonId, nguoiId, vaiTro);

    public DataTable LayChuong(int monHocId, int boMonId)
        => repository.LayChuong(monHocId, boMonId);

    public DataRow? TimBaiDeSua(int baiId, int nguoiTaoId, int? boMonId)
        => repository.TimBaiDeSua(baiId, nguoiTaoId, boMonId);

    public string? LuuBai(int? baiId, int nguoiTaoId, int? boMonId,
        int? monHocId, int? chuongId, int? mucDo, string? noiDung, string? dapAn,
        string? huongDanCham, bool guiDuyet, string loaiBai = HinhThucBai.TuLuan,
        PhuongAnTracNghiem? phuongAn = null)
    {
        if (!HinhThucBai.HopLe(loaiBai))
            return "Hãy chọn Tự luận hoặc Trắc nghiệm.";

        if (monHocId is null or <= 0)
            return "Bạn cần chọn môn học.";

        if (chuongId is null or <= 0)
            return "Bạn cần chọn chương thuộc môn học.";

        if (mucDo is null or < 1 or > 3)
            return "Bạn cần chọn mức độ từ 1 đến 3.";

        if (loaiBai == HinhThucBai.TracNghiem)
        {
            dapAn = string.IsNullOrWhiteSpace(dapAn) ? null : dapAn.Trim().ToUpperInvariant();
            if (dapAn is not null and not ("A" or "B" or "C" or "D"))
                return "Đáp án trắc nghiệm phải là A, B, C hoặc D.";
            if (guiDuyet && (phuongAn is null || string.IsNullOrWhiteSpace(phuongAn.A)
                || string.IsNullOrWhiteSpace(phuongAn.B) || string.IsNullOrWhiteSpace(phuongAn.C)
                || string.IsNullOrWhiteSpace(phuongAn.D) || dapAn is null))
                return "Nhập đủ bốn phương án và chọn một đáp án đúng trước khi gửi duyệt.";
        }
        else
        {
            phuongAn = null;
        }

        if (guiDuyet && (string.IsNullOrWhiteSpace(noiDung) ||
            string.IsNullOrWhiteSpace(dapAn) || string.IsNullOrWhiteSpace(huongDanCham)))
        {
            return loaiBai == HinhThucBai.TracNghiem
                ? "Điền nội dung và lời giải chi tiết trước khi gửi duyệt."
                : "Điền đủ nội dung, đáp án và hướng dẫn chấm trước khi gửi duyệt.";
        }

        var daLuu = repository.LuuBai(
            baiId, nguoiTaoId, boMonId, monHocId.Value, chuongId.Value, (byte)mucDo.Value,
            noiDung, dapAn, huongDanCham, guiDuyet, loaiBai, phuongAn);

        return daLuu ? null : "Không lưu được. Hãy kiểm tra môn học, chương và trạng thái của bài.";
    }

    public string? LuuNhieuBai(int nguoiTaoId, int? boMonId, int? monHocId, int? chuongId,
        string loaiBai, IReadOnlyCollection<BaiThuVienInput> danhSach, bool guiDuyet)
    {
        if (!HinhThucBai.HopLe(loaiBai))
            return "Hãy chọn Tự luận hoặc Trắc nghiệm.";
        if (monHocId is null or <= 0)
            return "Bạn cần chọn môn học.";
        if (chuongId is null or <= 0)
            return "Bạn cần chọn chương thuộc môn học.";
        if (danhSach is null || danhSach.Count is < 1 or > 50)
            return "Mỗi lần nhập cần có từ 1 đến 50 bài.";

        var daChuanHoa = new List<BaiThuVienInput>(danhSach.Count);
        var viTri = 0;
        foreach (var bai in danhSach)
        {
            viTri++;
            if (bai is null)
                return "Bài thứ " + viTri + ": dữ liệu bài bị thiếu.";
            if (bai.MucDo is < 1 or > 3)
                return "Bài thứ " + viTri + ": hãy chọn mức độ từ 1 đến 3.";

            var dapAn = bai.DapAn?.Trim();
            PhuongAnTracNghiem? phuongAn = bai.PhuongAn;
            if (loaiBai == HinhThucBai.TracNghiem)
            {
                dapAn = string.IsNullOrWhiteSpace(dapAn) ? null : dapAn.ToUpperInvariant();
                if (dapAn is not null and not ("A" or "B" or "C" or "D"))
                    return "Bài thứ " + viTri + ": đáp án trắc nghiệm phải là A, B, C hoặc D.";
                if (guiDuyet && (phuongAn is null || string.IsNullOrWhiteSpace(phuongAn.A)
                    || string.IsNullOrWhiteSpace(phuongAn.B) || string.IsNullOrWhiteSpace(phuongAn.C)
                    || string.IsNullOrWhiteSpace(phuongAn.D) || dapAn is null))
                    return "Bài thứ " + viTri + ": nhập đủ bốn phương án và chọn đáp án đúng trước khi gửi duyệt.";
            }
            else
            {
                phuongAn = null;
            }

            if (guiDuyet && (string.IsNullOrWhiteSpace(bai.NoiDung)
                || string.IsNullOrWhiteSpace(dapAn) || string.IsNullOrWhiteSpace(bai.HuongDanCham)))
                return "Bài thứ " + viTri + ": điền đủ nội dung, đáp án và hướng dẫn chấm trước khi gửi duyệt.";

            daChuanHoa.Add(bai with { DapAn = dapAn, PhuongAn = phuongAn });
        }

        return repository.LuuNhieuBai(nguoiTaoId, boMonId, monHocId.Value, chuongId.Value,
            loaiBai, daChuanHoa, guiDuyet)
            ? null
            : "Không lưu được đợt bài. Hãy kiểm tra môn học và chương thuộc phạm vi được phân công.";
    }

    public DataTable LayChoDuyet(int? boMonId, int nguoiDuyetId, int? gioiHan = null)
        => repository.LayChoDuyet(boMonId, nguoiDuyetId, gioiHan);

    public DataRow? TimBaiChoDuyet(int baiId, int? boMonId, int nguoiDuyetId)
        => repository.TimBaiChoDuyet(baiId, boMonId, nguoiDuyetId);

    public DataRow? TimBaiDeNghiNgungSuDung(int baiId, int nguoiTaoId, int? boMonId)
        => repository.TimBaiDeNghiNgungSuDung(baiId, nguoiTaoId, boMonId);

    public string? GuiDeNghiNgungSuDung(int baiId, int nguoiTaoId, int? boMonId, string? lyDo)
    {
        var noiDung = lyDo?.Trim();
        if (string.IsNullOrEmpty(noiDung) || noiDung.Length > 500)
            return "Nhập lý do đề nghị ngừng sử dụng, tối đa 500 ký tự.";

        return repository.GuiDeNghiNgungSuDung(baiId, nguoiTaoId, boMonId, noiDung)
            ? null
            : "Bài không còn ở trạng thái Sẵn sàng hoặc đã có đề nghị chờ xử lý.";
    }

    public DataTable LayDeNghiNgungSuDung(int? boMonId, int nguoiDuyetId)
        => repository.LayDeNghiNgungSuDung(boMonId, nguoiDuyetId);

    public string? XuLyDeNghiNgungSuDung(int deNghiId, int? boMonId, int nguoiDuyetId, bool chapThuan, string? lyDo)
    {
        var ghiChu = lyDo?.Trim();
        if (ghiChu?.Length > 500)
            return "Ghi chú xử lý có tối đa 500 ký tự.";
        if (!chapThuan && string.IsNullOrEmpty(ghiChu))
            return "Nhập lý do trước khi từ chối đề nghị.";

        return repository.XuLyDeNghiNgungSuDung(deNghiId, boMonId, nguoiDuyetId, chapThuan,
            string.IsNullOrEmpty(ghiChu) ? null : ghiChu)
            ? null
            : "Đề nghị không còn chờ xử lý hoặc nằm ngoài phạm vi môn học được giao.";
    }

    public string? XuLyDuyet(int baiId, int luotGui, int? boMonId, int nguoiDuyetId,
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
