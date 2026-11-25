using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace QuanLyDeThi.Web.Models;

public record DichTongQuan(string Controller, string Action, string Ten, int? Id = null,
    string? TrangThai = null, string? BiKhoa = null);

public record ChiSoTongQuan(string Ten, long GiaTri, string BieuTuong, string Mau, DichTongQuan? Dich = null);
public record ViecTongQuan(string TieuDe, string MoTa, string Mau, string BieuTuong, DichTongQuan Dich);
public record HoatDongTongQuan(string TieuDe, string TomTat, string NguoiThucHien, string ThoiDiem);

public sealed class TongQuanVaiTroModel
{
    public required string TieuDe { get; init; }
    public required string PhamVi { get; init; }
    public required IReadOnlyList<ChiSoTongQuan> ChiSo { get; init; }
    public required string TieuDeViec { get; init; }
    public required string KhongCoViec { get; init; }
    public required IReadOnlyList<ViecTongQuan> Viec { get; init; }
    public required DichTongQuan TatCaViec { get; init; }
    public required string TieuDeBieuDo { get; init; }
    public required string DonVi { get; init; }
    public required long TongBieuDo { get; init; }
    public required IReadOnlyList<TrangThaiTongQuan> TrangThais { get; init; }
    public required IReadOnlyList<HoatDongTongQuan> HoatDong { get; init; }
    public required IReadOnlyList<MucDieuHuong> ThaoTac { get; init; }
    public string? VongTrangThai => HienThiTongQuan.TaoVongTrangThai(TongBieuDo, TrangThais);

    public static TongQuanVaiTroModel ChoTruongBoMon(DataTable theoMon, DataTable choDuyet, DataTable lichSu)
    {
        var rows = theoMon.Rows.Cast<DataRow>().ToArray();
        long Dem(string cot) => rows.Sum(row => (long)row.Field<int>(cot));
        var tong = Dem("TongBai");
        var daDuyet = Dem("SanSang");
        var yeuCauSua = Dem("YeuCauSua");
        var tongChoDuyet = choDuyet.Rows.Count == 0 ? 0 : choDuyet.Rows[0].Field<long>("TongChoDuyet");
        var trangThais = new List<TrangThaiTongQuan>
        {
            new("SanSang", "Đã duyệt", "ready", daDuyet),
            new("ChoDuyet", "Chờ duyệt trong bộ môn", "pending", Dem("ChoDuyet")),
            new("YeuCauSua", "Yêu cầu sửa", "returned", yeuCauSua),
            new("Nhap", "Bản nháp", "draft", Dem("Nhap"))
        };
        var ngungSuDung = Dem("NgungSuDung");
        if (ngungSuDung > 0) trangThais.Add(new("NgungSuDung", "Ngừng sử dụng", "inactive", ngungSuDung));
        var khac = tong - trangThais.Sum(muc => muc.SoBai);
        if (khac > 0) trangThais.Add(new("", "Trạng thái khác", "other", khac));

        return new TongQuanVaiTroModel
        {
            TieuDe = "Tổng quan bộ môn",
            PhamVi = "Thư viện bài và hàng chờ duyệt trong bộ môn của bạn.",
            ChiSo = new[]
            {
                new ChiSoTongQuan("Bài trong bộ môn", tong, "book", "all", new("TraCuu", "Bai", "Tra cứu thư viện")),
                new ChiSoTongQuan("Bài cần bạn duyệt", tongChoDuyet, "history", "pending", new("DuyetBai", "Index", "Bài chờ duyệt")),
                new ChiSoTongQuan("Đã duyệt", daDuyet, "check", "ready", new("TraCuu", "Bai", "Bài đã duyệt", TrangThai: "SanSang")),
                new ChiSoTongQuan("Yêu cầu sửa", yeuCauSua, "file", "returned", new("TraCuu", "Bai", "Bài yêu cầu sửa", TrangThai: "YeuCauSua"))
            },
            TieuDeViec = "Bài cần bạn duyệt",
            KhongCoViec = "Hiện chưa có bài nào cần bạn duyệt.",
            TatCaViec = new("DuyetBai", "Index", "Mở hàng chờ duyệt"),
            Viec = choDuyet.Rows.Cast<DataRow>().Select(row =>
            {
                var id = row.Field<int>("BaiId");
                var chuong = row.Field<int?>("SoChuong") is int so ? $"Chương {so}" : "Chưa chọn chương";
                return new ViecTongQuan(TenHoacMa(row.Field<string>("TomTat"), $"Bài #{id}"),
                    $"Bài #{id} · {row["MaMon"]} · {chuong} · Mức {row["MucDo"]} · {row["TenDangNhap"]}",
                    "pending", "file", new("DuyetBai", "ChiTiet", "Xem để duyệt", id));
            }).ToArray(),
            TieuDeBieuDo = "Trạng thái thư viện bộ môn",
            DonVi = "bài",
            TongBieuDo = tong,
            TrangThais = trangThais,
            HoatDong = DocLichSu(lichSu),
            ThaoTac = LayThaoTac("TruongBoMon", "DuyetBai")
        };
    }

    public static TongQuanVaiTroModel ChoKhaoThi(DataRow thongKe, DataTable deNhap, DataTable lichSu)
    {
        var tong = thongKe.Field<long>("TongDe");
        var nhap = thongKe.Field<long>("Nhap");
        var sanSang = thongKe.Field<long>("SanSangIn");
        var khac = tong - nhap - sanSang;
        return new TongQuanVaiTroModel
        {
            TieuDe = "Tổng quan đề thi",
            PhamVi = "Các đề do tài khoản Khảo thí của bạn tạo.",
            ChiSo = new[]
            {
                new ChiSoTongQuan("Tổng đề của tôi", tong, "book", "all", new("DeThi", "DanhSach", "Đề của tôi")),
                new ChiSoTongQuan("Nháp đang làm", nhap, "file", "draft"),
                new ChiSoTongQuan("Sẵn sàng in", sanSang, "check", "ready"),
                new ChiSoTongQuan("Đề cũ hoặc trạng thái khác", khac, "history", "other")
            },
            TieuDeViec = "Đề nháp đang làm",
            KhongCoViec = "Bạn chưa có đề nháp cần tiếp tục.",
            TatCaViec = new("DeThi", "DanhSach", "Mở đề của tôi"),
            Viec = deNhap.Rows.Cast<DataRow>().Select(row =>
            {
                var id = row.Field<int>("DeThiId");
                return new ViecTongQuan(TenHoacMa(row.Field<string>("TenDe"), $"Đề #{id}"),
                    $"Đề #{id} · {row["MaMon"]} · {row["SoBai"]} bài", "draft", "file",
                    new("DeThi", "XemTruoc", "Tiếp tục", id));
            }).ToArray(),
            TieuDeBieuDo = "Trạng thái đề của tôi",
            DonVi = "đề",
            TongBieuDo = tong,
            TrangThais = new[]
            {
                new TrangThaiTongQuan("SanSangIn", "Sẵn sàng in", "ready", sanSang),
                new TrangThaiTongQuan("Nhap", "Nháp đang làm", "draft", nhap),
                new TrangThaiTongQuan("", "Đề cũ hoặc trạng thái khác", "other", khac)
            },
            HoatDong = DocLichSu(lichSu),
            ThaoTac = LayThaoTac("KhaoThi", "DeThi")
        };
    }

    public static TongQuanVaiTroModel ChoQuanTri(DataRow thongKe, DataTable taiKhoanKhoa, DataTable lichSu)
    {
        var tong = thongKe.Field<long>("TongTaiKhoan");
        var daKhoa = thongKe.Field<long>("DaKhoa");
        var dangHoatDong = tong - daKhoa;
        var linkDaKhoa = new DichTongQuan("QuanTriTaiKhoan", "Index", "Xem tài khoản đang khóa", BiKhoa: "true");
        return new TongQuanVaiTroModel
        {
            TieuDe = "Tổng quan quản trị",
            PhamVi = "Tài khoản và bộ môn trong hệ thống.",
            ChiSo = new[]
            {
                new ChiSoTongQuan("Tổng tài khoản", tong, "users", "all", new("QuanTriTaiKhoan", "Index", "Danh sách tài khoản")),
                new ChiSoTongQuan("Đang hoạt động", dangHoatDong, "check", "ready", new("QuanTriTaiKhoan", "Index", "Tài khoản hoạt động", BiKhoa: "false")),
                new ChiSoTongQuan("Đang khóa", daKhoa, "file", "returned", linkDaKhoa),
                new ChiSoTongQuan("Bộ môn", thongKe.Field<long>("TongBoMon"), "building", "draft", new("BoMon", "Index", "Danh sách bộ môn"))
            },
            TieuDeViec = "Tài khoản đang khóa",
            KhongCoViec = "Hiện chưa có tài khoản nào đang khóa.",
            TatCaViec = linkDaKhoa,
            Viec = taiKhoanKhoa.Rows.Cast<DataRow>().Select(row => new ViecTongQuan(
                row.Field<string>("TenDangNhap") ?? "", $"{HienThi.VaiTro(row.Field<string>("VaiTro"))} · {row["TenBoMon"]}",
                "returned", "users", new("QuanTriTaiKhoan", "Edit", "Xem tài khoản", row.Field<int>("TaiKhoanId")))).ToArray(),
            TieuDeBieuDo = "Trạng thái tài khoản",
            DonVi = "tài khoản",
            TongBieuDo = tong,
            TrangThais = new[]
            {
                new TrangThaiTongQuan("HoatDong", "Đang hoạt động", "ready", dangHoatDong),
                new TrangThaiTongQuan("DaKhoa", "Đang khóa", "returned", daKhoa)
            },
            HoatDong = DocLichSu(lichSu),
            ThaoTac = LayThaoTac("QuanTriVien", "QuanTriTaiKhoan")
        };
    }

    private static MucDieuHuong[] LayThaoTac(string vaiTro, string uuTien)
        => DieuHuongUngDung.LayChucNang(vaiTro).Where(muc => muc.Controller != "LichSu")
            .OrderByDescending(muc => muc.Controller == uuTien).ToArray();

    private static HoatDongTongQuan[] DocLichSu(DataTable lichSu)
        => lichSu.Rows.Cast<DataRow>().Select(row =>
        {
            var loai = row.Field<string>("LoaiDoiTuong") switch
            {
                "BaiThuVien" => "Bài",
                "DeThi" => "Đề",
                "TaiKhoan" => "Tài khoản",
                "BoMon" => "Bộ môn",
                _ => "Mục"
            };
            return new HoatDongTongQuan($"{HienThi.HanhDong(row.Field<string>("HanhDong"))} · {loai} #{row["DoiTuongId"]}",
                HienThiTongQuan.RutGon(row.Field<string>("TenDoiTuong")), row.Field<string>("NguoiThucHien") ?? "",
                HienThi.GioVietNam(row["ThoiDiem"]));
        }).ToArray();

    private static string TenHoacMa(string? noiDung, string tenDuPhong)
        => string.IsNullOrWhiteSpace(noiDung) ? tenDuPhong : HienThiTongQuan.RutGon(noiDung);
}
