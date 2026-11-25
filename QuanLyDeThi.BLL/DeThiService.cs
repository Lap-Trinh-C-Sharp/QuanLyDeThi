using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public class DeThiService(DeThiRepository repository, MonHocRepository monHocRepository)
{
    public DataTable LayMonHoc() => monHocRepository.LayDanhSach();
    public DataTable LayMaTran(int monHocId, string loaiDe = HinhThucBai.TuLuan) => repository.LayMaTran(monHocId, loaiDe);

    public (int? DeThiId, string? Loi) TaoNgauNhien(
        int nguoiTaoId, int? monHocId, string? tenDe, string? namHoc,
        int? hocKy, int? thoiGianLamBai, string? thangDiem,
        string? tongDiemMuc1, string? tongDiemMuc2, string? tongDiemMuc3,
        IReadOnlyList<(int ChuongId, int MucDo, int SoLuong)> maTran,
        string loaiDe = HinhThucBai.TuLuan)
    {
        if (!HinhThucBai.HopLe(loaiDe))
            return (null, "Hãy chọn loại đề Tự luận hoặc Trắc nghiệm.");

        if (monHocId is null or <= 0)
            return (null, "Bạn cần chọn môn học.");
        var ten = tenDe?.Trim() ?? "";
        if (ten.Length is 0 or > 200)
            return (null, "Tên đề phải có từ 1 đến 200 ký tự.");
        var nam = namHoc?.Trim() ?? "";
        if (nam.Length is 0 or > 20)
            return (null, "Năm học phải có từ 1 đến 20 ký tự.");
        if (hocKy is null or < 1 or > 3)
            return (null, "Bạn cần chọn học kỳ từ 1 đến 3.");
        if (thoiGianLamBai is null or <= 0)
            return (null, "Thời gian làm bài phải lớn hơn 0 phút.");
        if (!ThuDocDiem(thangDiem, out var diem) || diem == 0)
            return (null, "Thang điểm phải từ 0,01 đến 999,99, tối đa hai chữ số thập phân.");

        if (maTran.Count == 0 || maTran.Any(n => n.ChuongId <= 0 || n.MucDo is < 1 or > 3 || n.SoLuong < 0))
            return (null, "Số bài từng mức phải là số nguyên từ 0 trở lên.");
        if (maTran.GroupBy(n => (n.ChuongId, n.MucDo)).Any(n => n.Count() > 1))
            return (null, "Cấu hình có chương hoặc mức độ bị lặp. Hãy chọn lại môn học.");
        var tongSoBai = maTran.Sum(n => (long)n.SoLuong);
        if (tongSoBai is <= 0 or > 500)
            return (null, "Hãy chọn tổng số bài từ 1 đến 500.");

        if (!ThuDocDiem(tongDiemMuc1, out var diemMuc1)
            || !ThuDocDiem(tongDiemMuc2, out var diemMuc2)
            || !ThuDocDiem(tongDiemMuc3, out var diemMuc3))
            return (null, "Điểm phân bổ cho mỗi mức phải từ 0 đến 999,99, tối đa hai chữ số thập phân.");

        var diemTheoMuc = new[] { 0m, diemMuc1, diemMuc2, diemMuc3 };
        var soBaiTheoMuc = new int[4];
        foreach (var muc in maTran)
            soBaiTheoMuc[muc.MucDo] += muc.SoLuong;

        if (diemMuc1 + diemMuc2 + diemMuc3 != diem)
            return (null, $"Tổng điểm ba mức là {diemMuc1 + diemMuc2 + diemMuc3:0.##}, phải bằng thang điểm {diem:0.##}.");

        for (var mucDo = 1; mucDo <= 3; mucDo++)
        {
            var tongDiemMuc = diemTheoMuc[mucDo];
            var soBai = soBaiTheoMuc[mucDo];
            if (soBai == 0 && tongDiemMuc != 0)
                return (null, $"Mức {mucDo} chưa chọn bài nên điểm phân bổ phải bằng 0.");
            if (soBai > 0 && tongDiemMuc == 0)
                return (null, $"Bạn đã chọn bài mức {mucDo}; hãy phân bổ điểm cho mức này.");
            if (soBai > 0 && tongDiemMuc * 100m < soBai)
                return (null, $"Tổng điểm mức {mucDo} không đủ để mỗi bài nhận tối thiểu 0,01 điểm.");
        }

        var daChon = new List<(int ChuongId, int MucDo, int ViTri, decimal Diem)>((int)tongSoBai);
        for (var mucDo = 1; mucDo <= 3; mucDo++)
        {
            var soBaiMuc = soBaiTheoMuc[mucDo];
            if (soBaiMuc == 0)
                continue;

            var tongCent = decimal.ToInt64(diemTheoMuc[mucDo] * 100m);
            var diemCoBan = tongCent / soBaiMuc;
            var soBaiDuocThemMotCent = tongCent % soBaiMuc;
            var viTriMuc = 0;
            foreach (var nhom in maTran.Where(n => n.MucDo == mucDo && n.SoLuong > 0))
            {
                for (var viTri = 1; viTri <= nhom.SoLuong; viTri++)
                {
                    var diemTheoCent = diemCoBan + (viTriMuc < soBaiDuocThemMotCent ? 1 : 0);
                    daChon.Add((nhom.ChuongId, mucDo, viTri, diemTheoCent / 100m));
                    viTriMuc++;
                }
            }
        }

        return repository.TaoNgauNhien(monHocId.Value, nguoiTaoId, ten, nam, (byte)hocKy.Value,
            thoiGianLamBai.Value, diem, daChon, loaiDe);
    }

    public DataTable LayBanXemTruoc(int deThiId, int nguoiTaoId)
        => repository.LayBanXemTruoc(deThiId, nguoiTaoId);
    public DataTable LayDanhSach(int nguoiTaoId) => repository.LayDanhSach(nguoiTaoId);
    public DataTable LayBanIn(int deThiId, int nguoiTaoId, bool laDapAn)
        => repository.LayBanIn(deThiId, nguoiTaoId, laDapAn);

    public string? LuuDiem(int deThiId, int nguoiTaoId,
        IReadOnlyList<(int ThuTu, string? Diem)> diem, bool chotDe)
    {
        if (diem.Count == 0 || diem.Any(b => b.ThuTu <= 0)
            || diem.GroupBy(b => b.ThuTu).Any(n => n.Count() > 1))
            return "Danh sách bài không hợp lệ. Hãy mở lại trang xem đề.";

        var daDoc = new List<(int ThuTu, decimal? Diem)>();
        foreach (var bai in diem)
        {
            if (string.IsNullOrWhiteSpace(bai.Diem))
            {
                if (chotDe)
                    return $"Bạn cần nhập điểm bài {bai.ThuTu} trước khi chốt.";
                daDoc.Add((bai.ThuTu, null));
                continue;
            }
            if (!ThuDocDiem(bai.Diem, out var giaTri))
                return $"Điểm bài {bai.ThuTu} phải từ 0 đến 999,99, tối đa hai chữ số thập phân.";
            daDoc.Add((bai.ThuTu, giaTri));
        }
        return repository.LuuDiem(deThiId, nguoiTaoId, daDoc, chotDe);
    }

    private static bool ThuDocDiem(string? giaTri, out decimal diem)
    {
        var chuoi = giaTri?.Trim().Replace(',', '.');
        return decimal.TryParse(chuoi, NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out diem)
            && diem is >= 0m and <= 999.99m && decimal.Round(diem, 2) == diem;
    }
}
