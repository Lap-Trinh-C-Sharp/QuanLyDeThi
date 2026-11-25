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
        IReadOnlyList<(int ChuongId, int MucDo, int SoLuong)> maTran)
    {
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
        if (tongSoBai is <= 0 or > int.MaxValue)
            return (null, "Hãy chọn tổng số bài từ 1 đến 2.147.483.647.");

        var daChon = maTran.Where(n => n.SoLuong > 0).ToList();
        return repository.TaoNgauNhien(monHocId.Value, nguoiTaoId, ten, nam, (byte)hocKy.Value,
            thoiGianLamBai.Value, diem, daChon);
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
