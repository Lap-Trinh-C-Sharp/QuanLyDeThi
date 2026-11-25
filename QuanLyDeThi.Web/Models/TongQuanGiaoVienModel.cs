using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace QuanLyDeThi.Web.Models;

public record BaiCanXuLy(int BaiId, string TomTat, string MaMon, int? SoChuong, byte MucDo, string TrangThai);

public record HoatDongGiaoVien(int BaiId, string HanhDong, string TenDoiTuong, string NguoiThucHien, string ThoiDiem);

public sealed class TongQuanGiaoVienModel
{
    public long TongBai { get; }
    public int SoMon { get; }
    public IReadOnlyList<TrangThaiTongQuan> TrangThais { get; }
    public IReadOnlyList<BaiCanXuLy> Viec { get; }
    public IReadOnlyList<HoatDongGiaoVien> HoatDong { get; }
    public string? VongTrangThai { get; }

    public TongQuanGiaoVienModel(DataTable theoMon, DataTable viec, DataTable hoatDong)
    {
        var thongKe = theoMon.Rows.Cast<DataRow>().ToArray();
        long Dem(string cot) => thongKe.Sum(row => (long)row.Field<int>(cot));
        TongBai = Dem("TongBai");
        SoMon = thongKe.Length;

        var trangThais = new List<TrangThaiTongQuan>
        {
            new("SanSang", "Đã duyệt", "ready", Dem("SanSang")),
            new("ChoDuyet", "Chờ duyệt", "pending", Dem("ChoDuyet")),
            new("YeuCauSua", "Yêu cầu sửa", "returned", Dem("YeuCauSua")),
            new("Nhap", "Bản nháp", "draft", Dem("Nhap"))
        };
        var ngungSuDung = Dem("NgungSuDung");
        if (ngungSuDung > 0)
            trangThais.Add(new("NgungSuDung", "Ngừng sử dụng", "inactive", ngungSuDung));
        var khac = TongBai - trangThais.Sum(trangThai => trangThai.SoBai);
        if (khac > 0)
            trangThais.Add(new("", "Trạng thái khác", "other", khac));

        TrangThais = trangThais;
        VongTrangThai = HienThiTongQuan.TaoVongTrangThai(TongBai, trangThais);
        Viec = viec.Rows.Cast<DataRow>().Select(row => new BaiCanXuLy(
            row.Field<int>("BaiId"), HienThiTongQuan.RutGon(row.Field<string>("TomTat")), row.Field<string>("MaMon") ?? "",
            row.Field<int?>("SoChuong"), row.Field<byte>("MucDo"), row.Field<string>("TrangThai") ?? "")).ToArray();
        HoatDong = hoatDong.Rows.Cast<DataRow>().Select(row => new HoatDongGiaoVien(
            row.Field<int>("DoiTuongId"), row.Field<string>("HanhDong") ?? "", HienThiTongQuan.RutGon(row.Field<string>("TenDoiTuong")),
            row.Field<string>("NguoiThucHien") ?? "", HienThi.GioVietNam(row["ThoiDiem"]))).ToArray();
    }

    public long DemTrangThai(string ma) => TrangThais.First(trangThai => trangThai.Ma == ma).SoBai;

}
