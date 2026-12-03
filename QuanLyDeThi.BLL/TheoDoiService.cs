using System;
using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public record NguoiDungTheoDoi(int Id, int? BoMonId, string VaiTro);

public class TheoDoiService(TheoDoiRepository repository, MonHocRepository monHocRepository,
    BaiThuVienRepository baiRepository, PhanCongMonHocRepository phanCongRepository)
{
    public DataTable LayMonHoc(NguoiDungTheoDoi nguoi)
        => nguoi.VaiTro is "GiaoVien" or "TruongBoMon"
            ? phanCongRepository.LayMonDuocGiao(nguoi.Id, nguoi.VaiTro)
            : monHocRepository.LayDanhSach();
    public DataTable LayChuong(NguoiDungTheoDoi nguoi, int monHocId)
        => nguoi.BoMonId is int boMonId
            ? baiRepository.LayChuong(monHocId, boMonId, nguoi.Id, nguoi.VaiTro)
            : new DataTable();
    public DataTable TimBai(NguoiDungTheoDoi nguoi, string? tuKhoa, int? monHocId, int? chuongId, int? mucDo, string? trangThai,
        string? loaiBai = null)
        => repository.TimBai(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, tuKhoa, monHocId, chuongId, mucDo, trangThai, loaiBai);
    public DataRow? TimChiTietBai(NguoiDungTheoDoi nguoi, int id)
        => repository.TimChiTietBai(id, nguoi.Id, nguoi.BoMonId, nguoi.VaiTro);
    public DataRow? TimChiTietDe(NguoiDungTheoDoi nguoi, int id)
        => repository.TimChiTietDe(id, nguoi.Id, nguoi.BoMonId, nguoi.VaiTro);
    public DataTable TimDe(NguoiDungTheoDoi nguoi, string? tuKhoa, int? monHocId, string? trangThai, DateTime? tuNgay, DateTime? denNgay)
        => repository.TimDe(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, tuKhoa, monHocId, trangThai,
            DauNgayUtc(tuNgay), SauNgayUtc(denNgay));
    public DataTable LichSu(NguoiDungTheoDoi nguoi, int? baiId = null, int? deThiId = null)
        => repository.LichSu(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, baiId, deThiId);
    public (DataTable TheoMon, DataTable Viec, DataTable HoatDong) LayTongQuanGiaoVien(NguoiDungTheoDoi nguoi)
    {
        KiemTraVaiTro(nguoi, "GiaoVien");
        return (BaoCaoBai(nguoi, null, null, null), repository.LayViecCuaGiaoVien(nguoi.Id, nguoi.BoMonId),
            LayHoatDongTongQuan(nguoi));
    }

    public (DataTable TheoMon, DataTable ChoDuyet, DataTable HoatDong) LayTongQuanTruongBoMon(NguoiDungTheoDoi nguoi)
    {
        KiemTraVaiTro(nguoi, "TruongBoMon");
        var boMonId = nguoi.BoMonId ?? throw new ArgumentException("Trưởng bộ môn cần có bộ môn.", nameof(nguoi));
        return (BaoCaoBai(nguoi, null, null, null), baiRepository.LayChoDuyet(boMonId, nguoi.Id, gioiHan: 4),
            LayHoatDongTongQuan(nguoi));
    }

    public (DataRow ThongKe, DataTable DeNhap, DataTable HoatDong) LayTongQuanKhaoThi(NguoiDungTheoDoi nguoi)
    {
        KiemTraVaiTro(nguoi, "KhaoThi");
        return (repository.ThongKeTongQuanKhaoThi(nguoi.Id),
            repository.TimDe(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, null, null, "Nhap", null, null, nguonDaDuyet: true, gioiHan: 4),
            LayHoatDongTongQuan(nguoi));
    }

    public (DataRow ThongKe, DataTable TaiKhoanKhoa, DataTable HoatDong) LayTongQuanQuanTri(NguoiDungTheoDoi nguoi)
    {
        KiemTraVaiTro(nguoi, "QuanTriVien");
        return (repository.ThongKeTongQuanQuanTri(nguoi.Id, nguoi.VaiTro), repository.LayTaiKhoanKhoa(nguoi.Id, nguoi.VaiTro),
            LayHoatDongTongQuan(nguoi));
    }

    private DataTable LayHoatDongTongQuan(NguoiDungTheoDoi nguoi)
        => repository.LichSu(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, gioiHan: 4);

    private static void KiemTraVaiTro(NguoiDungTheoDoi nguoi, string vaiTro)
    {
        if (nguoi.VaiTro != vaiTro)
            throw new ArgumentException("Vai trò không phù hợp với dữ liệu tổng quan.", nameof(nguoi));
    }
    public DataTable BaoCaoBai(NguoiDungTheoDoi nguoi, int? monHocId, DateTime? tuNgay, DateTime? denNgay)
        => repository.BaoCaoBai(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, monHocId, DauNgayUtc(tuNgay), SauNgayUtc(denNgay));
    public DataTable BaoCaoDongGop(NguoiDungTheoDoi nguoi, int? monHocId, DateTime? tuNgay, DateTime? denNgay)
        => repository.BaoCaoDongGop(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, monHocId, DauNgayUtc(tuNgay), SauNgayUtc(denNgay));
    public DataTable BaoCaoDe(NguoiDungTheoDoi nguoi, int? monHocId, DateTime? tuNgay, DateTime? denNgay)
        => repository.BaoCaoDe(nguoi.Id, nguoi.BoMonId, nguoi.VaiTro, monHocId, DauNgayUtc(tuNgay), SauNgayUtc(denNgay));
    private static DateTime? DauNgayUtc(DateTime? ngay)
        => ngay.HasValue ? new DateTime(Math.Max(0, ngay.Value.Date.Ticks - TimeSpan.TicksPerHour * 7), DateTimeKind.Utc) : null;
    private static DateTime? SauNgayUtc(DateTime? ngay)
        => ngay.HasValue ? DauNgayUtc(ngay.Value.Date.AddDays(1)) : null;
    public static string? KiemTraNgay(DateTime? tuNgay, DateTime? denNgay)
    {
        if (denNgay?.Date == DateTime.MaxValue.Date) return "Ngày kết thúc cần trước ngày 31/12/9999.";
        return tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date
            ? "Ngày bắt đầu cần nhỏ hơn hoặc bằng ngày kết thúc." : null;
    }
}
