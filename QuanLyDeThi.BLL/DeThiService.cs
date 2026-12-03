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
    public DataTable LayMaTran(int monHocId) => repository.LayMaTran(monHocId);

    public (int? DeThiId, string? Loi) TaoNgauNhien(
        int nguoiTaoId, int? monHocId, string? tenDe, string? namHoc,
        int? hocKy, int? thoiGianLamBai, string? thangDiem,
        IReadOnlyList<(string LoaiBai, int MucDo, string? TongDiem)> diemTheoNhom,
        IReadOnlyList<(int ChuongId, string LoaiBai, int MucDo, int SoLuong)> maTran,
        string loaiDe = HinhThucBai.TuLuan)
    {
        if (!HinhThucBai.HopLeLoaiDe(loaiDe))
            return (null, "Hãy chọn loại đề Tự luận, Trắc nghiệm hoặc Hỗn hợp.");

        var cacLoaiBai = HinhThucBai.LoaiBaiTrongDe(loaiDe);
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
        if (!ThuDocDiem(thangDiem, out var thang) || thang == 0)
            return (null, "Thang điểm phải từ 0,01 đến 999,99, tối đa hai chữ số thập phân.");

        if (maTran.Count == 0 || maTran.Any(n => n.ChuongId <= 0
                || !cacLoaiBai.Contains(n.LoaiBai, StringComparer.Ordinal)
                || n.MucDo is < 1 or > 3 || n.SoLuong < 0))
            return (null, "Cấu hình loại bài, chương hoặc mức độ không hợp lệ. Hãy chọn lại môn học.");
        if (maTran.GroupBy(n => (n.ChuongId, n.LoaiBai, n.MucDo)).Any(n => n.Count() > 1))
            return (null, "Cấu hình chương, loại bài hoặc mức độ bị lặp. Hãy chọn lại môn học.");

        var tongSoBai = maTran.Sum(n => (long)n.SoLuong);
        if (tongSoBai is <= 0 or > 500)
            return (null, "Hãy chọn tổng số bài từ 1 đến 500.");
        if (loaiDe == HinhThucBai.HonHop && cacLoaiBai.Any(loaiBai =>
                maTran.Where(n => n.LoaiBai == loaiBai).Sum(n => n.SoLuong) == 0))
            return (null, "Đề hỗn hợp cần có ít nhất một câu trắc nghiệm và một bài tự luận.");

        if (diemTheoNhom.Count != cacLoaiBai.Length * 3
            || diemTheoNhom.Any(n => !cacLoaiBai.Contains(n.LoaiBai, StringComparer.Ordinal) || n.MucDo is < 1 or > 3)
            || diemTheoNhom.GroupBy(n => (n.LoaiBai, n.MucDo)).Any(n => n.Count() > 1))
            return (null, "Bảng điểm theo loại bài và mức độ không hợp lệ. Hãy tải lại trang tạo đề.");

        var diemDaDoc = new Dictionary<(string LoaiBai, int MucDo), decimal>();
        foreach (var nhomDiem in diemTheoNhom)
        {
            if (!ThuDocDiem(nhomDiem.TongDiem, out var giaTri))
                return (null, "Điểm phân bổ phải từ 0 đến 999,99, tối đa hai chữ số thập phân.");
            diemDaDoc[(nhomDiem.LoaiBai, nhomDiem.MucDo)] = giaTri;
        }

        var tongDiemPhanBo = diemDaDoc.Values.Sum();
        if (tongDiemPhanBo != thang)
            return (null, $"Tổng điểm phân bổ là {tongDiemPhanBo:0.##}, phải bằng thang điểm {thang:0.##}.");

        foreach (var loaiBai in cacLoaiBai)
        {
            for (var mucDo = 1; mucDo <= 3; mucDo++)
            {
                var soBai = maTran.Where(n => n.LoaiBai == loaiBai && n.MucDo == mucDo)
                    .Sum(n => n.SoLuong);
                var tongDiemNhom = diemDaDoc[(loaiBai, mucDo)];
                if (soBai == 0 && tongDiemNhom != 0)
                    return (null, $"{HinhThucBai.TenHienThi(loaiBai)}, mức {mucDo} chưa chọn bài nên điểm phân bổ phải bằng 0.");
                if (soBai > 0 && tongDiemNhom == 0)
                    return (null, $"Bạn đã chọn {HinhThucBai.TenHienThi(loaiBai).ToLowerInvariant()} mức {mucDo}; hãy phân bổ điểm cho nhóm này.");
                if (soBai > 0 && tongDiemNhom * 100m < soBai)
                    return (null, $"Tổng điểm nhóm {HinhThucBai.TenHienThi(loaiBai).ToLowerInvariant()} mức {mucDo} không đủ để mỗi bài nhận tối thiểu 0,01 điểm.");
            }
        }

        var daChon = new List<(int ChuongId, string LoaiBai, int MucDo, int ViTri, decimal Diem)>((int)tongSoBai);
        foreach (var loaiBai in cacLoaiBai)
        {
            for (var mucDo = 1; mucDo <= 3; mucDo++)
            {
                var soBaiNhom = maTran.Where(n => n.LoaiBai == loaiBai && n.MucDo == mucDo)
                    .Sum(n => n.SoLuong);
                if (soBaiNhom == 0)
                    continue;

                var tongCent = decimal.ToInt64(diemDaDoc[(loaiBai, mucDo)] * 100m);
                var diemCoBan = tongCent / soBaiNhom;
                var soBaiDuocThemMotCent = tongCent % soBaiNhom;
                var viTriNhom = 0;
                foreach (var nhom in maTran.Where(n => n.LoaiBai == loaiBai && n.MucDo == mucDo && n.SoLuong > 0))
                {
                    for (var viTri = 1; viTri <= nhom.SoLuong; viTri++)
                    {
                        var diemTheoCent = diemCoBan + (viTriNhom < soBaiDuocThemMotCent ? 1 : 0);
                        daChon.Add((nhom.ChuongId, loaiBai, mucDo, viTri, diemTheoCent / 100m));
                        viTriNhom++;
                    }
                }
            }
        }

        return repository.TaoNgauNhien(monHocId.Value, nguoiTaoId, ten, nam, (byte)hocKy.Value,
            thoiGianLamBai.Value, thang, daChon, loaiDe);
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
