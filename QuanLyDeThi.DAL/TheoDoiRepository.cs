using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class TheoDoiRepository(string connectionString)
{
    private const string PhamViBai = """
        ((@VaiTro = N'GiaoVien' AND b.NguoiTaoId = @NguoiId AND EXISTS (
              SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiId
                AND p.MonHocId=b.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1))
         OR (@VaiTro = N'TruongBoMon' AND EXISTS (
              SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiId
                AND p.MonHocId=b.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1)))
        """;

    public DataTable TimBai(int nguoiId, int? boMonId, string vaiTro, string? tuKhoa,
        int? monHocId, int? chuongId, int? mucDo, string? trangThai, string? loaiBai = null)
    {
        var sql = """
            SELECT b.BaiId, b.MonHocId, m.MaMon, m.TenMon, b.MucDo, b.TrangThai, b.LoaiBai,
                   c.SoChuong, c.TenChuong, tk.TenDangNhap, LEFT(b.NoiDung, 120) AS TomTat
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = b.NguoiTaoId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId
            WHERE
            """ + PhamViBai + """

              AND (@MonHocId IS NULL OR b.MonHocId = @MonHocId)
              AND (@ChuongId IS NULL OR b.ChuongId = @ChuongId)
              AND (@MucDo IS NULL OR b.MucDo = @MucDo)
              AND (@LoaiBai = N'' OR b.LoaiBai = @LoaiBai)
              AND (@TrangThai = N'' OR b.TrangThai = @TrangThai)
              AND (@Tu = N'' OR b.NoiDung LIKE @Mau OR m.MaMon LIKE @Mau OR m.TenMon LIKE @Mau)
            ORDER BY b.BaiId DESC;
            """;
        var tu = tuKhoa?.Trim() ?? "";
        return Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@MonHocId", monHocId),
            SoNguyen("@ChuongId", chuongId), SoNguyen("@MucDo", mucDo),
            VanBan("@TrangThai", 20, trangThai ?? ""), VanBan("@Tu", 150, tu), VanBan("@Mau", 610, MauTim(tu)),
            VanBan("@LoaiBai", 12, loaiBai ?? ""));
    }

    public DataRow? TimChiTietBai(int id, int nguoiId, int? boMonId, string vaiTro)
    {
        var sql = """
            SELECT b.BaiId, b.MonHocId, b.NguoiTaoId, m.MaMon, m.TenMon,
                   b.MucDo, b.TrangThai, b.NoiDung, b.DapAn, b.HuongDanCham,
                   b.LyDoYeuCauSua, b.LuotGui, c.SoChuong, c.TenChuong, tk.TenDangNhap,
                   b.LoaiBai, b.PhuongAnA, b.PhuongAnB, b.PhuongAnC, b.PhuongAnD
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = b.NguoiTaoId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId
            WHERE b.BaiId = @Id AND
            """ + PhamViBai + ";";
        var bang = Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@Id", id));
        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public DataTable TimDe(int nguoiId, int? boMonId, string vaiTro, string? tuKhoa,
        int? monHocId, string? trangThai, DateTime? tuNgay, DateTime? denNgay,
        bool? nguonDaDuyet = null, int? gioiHan = null)
    {
        const string sql = """
            SELECT TOP (@GioiHan) d.DeThiId, d.TenDe, m.MaMon, m.TenMon, d.SoBai, d.TrangThai,
                   d.NguonDaDuyet, d.NamHoc, d.HocKy, d.NgayTao, d.LoaiDe
            FROM dbo.DeThi AS d JOIN dbo.MonHoc AS m ON m.MonHocId = d.MonHocId
            WHERE @VaiTro = N'KhaoThi' AND d.NguoiTaoId = @NguoiId
              AND (@MonHocId IS NULL OR d.MonHocId = @MonHocId)
              AND (@TrangThai = N'' OR d.TrangThai = @TrangThai)
              AND (@NguonDaDuyet IS NULL OR d.NguonDaDuyet = @NguonDaDuyet)
              AND (@Tu = N'' OR d.TenDe LIKE @Mau OR m.MaMon LIKE @Mau OR m.TenMon LIKE @Mau)
              AND (@TuNgay IS NULL OR d.NgayTao >= @TuNgay)
              AND (@DenNgay IS NULL OR d.NgayTao < @DenNgay)
            ORDER BY d.DeThiId DESC;
            """;
        var tu = tuKhoa?.Trim() ?? "";
        return Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@MonHocId", monHocId),
            VanBan("@TrangThai", 20, trangThai ?? ""), VanBan("@Tu", 150, tu), VanBan("@Mau", 610, MauTim(tu)),
            Ngay("@TuNgay", tuNgay), Ngay("@DenNgay", denNgay), SoNguyen("@GioiHan", gioiHan ?? int.MaxValue),
            new SqlParameter("@NguonDaDuyet", SqlDbType.Bit) { Value = (object?)nguonDaDuyet ?? DBNull.Value });
    }

    public DataRow ThongKeTongQuanKhaoThi(int nguoiId)
    {
        const string sql = """
            SELECT COUNT_BIG(*) AS TongDe,
                   COUNT_BIG(CASE WHEN TrangThai = N'Nhap' AND NguonDaDuyet = 1 THEN 1 END) AS Nhap,
                   COUNT_BIG(CASE WHEN TrangThai = N'SanSangIn' AND NguonDaDuyet = 1 THEN 1 END) AS SanSangIn
            FROM dbo.DeThi WHERE NguoiTaoId = @NguoiId;
            """;
        return Doc(sql, nguoiId, null, "KhaoThi").Rows[0];
    }

    public DataRow ThongKeTongQuanQuanTri(int nguoiId, string vaiTro)
    {
        const string sql = """
            SELECT COUNT_BIG(*) AS TongTaiKhoan,
                   COUNT_BIG(CASE WHEN BiKhoa = 1 THEN 1 END) AS DaKhoa,
                   (SELECT COUNT_BIG(*) FROM dbo.BoMon WHERE @VaiTro = N'QuanTriVien') AS TongBoMon
            FROM dbo.TaiKhoan WHERE @VaiTro = N'QuanTriVien';
            """;
        return Doc(sql, nguoiId, null, vaiTro).Rows[0];
    }

    public DataTable LayTaiKhoanKhoa(int nguoiId, string vaiTro)
    {
        const string sql = """
            SELECT TOP (4) t.TaiKhoanId, t.TenDangNhap, t.VaiTro, COALESCE(bm.TenBoMon, N'Toàn hệ thống') AS TenBoMon
            FROM dbo.TaiKhoan AS t LEFT JOIN dbo.BoMon AS bm ON bm.BoMonId = t.BoMonId
            WHERE @VaiTro = N'QuanTriVien' AND t.BiKhoa = 1
            ORDER BY t.TenDangNhap, t.TaiKhoanId;
            """;
        return Doc(sql, nguoiId, null, vaiTro);
    }

    public DataRow? TimChiTietDe(int id, int nguoiId, int? boMonId, string vaiTro)
    {
        const string sql = """
            SELECT DeThiId, TenDe FROM dbo.DeThi
            WHERE DeThiId = @Id AND NguoiTaoId = @NguoiId AND @VaiTro = N'KhaoThi';
            """;
        var bang = Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@Id", id));
        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public DataTable LayViecCuaGiaoVien(int nguoiId, int? boMonId)
    {
        const string sql = """
            WITH Viec AS (
                SELECT b.BaiId, m.MaMon, c.SoChuong, b.MucDo, b.TrangThai,
                       LEFT(b.NoiDung, 100) AS TomTat,
                       ROW_NUMBER() OVER (PARTITION BY b.TrangThai ORDER BY b.BaiId DESC) AS ThuTu
                FROM dbo.BaiTrongThuVien AS b
                JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
                LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
                WHERE b.NguoiTaoId = @NguoiId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
                  AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiId
                    AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1)
                  AND b.TrangThai IN (N'Nhap', N'YeuCauSua')
            )
            SELECT BaiId, MaMon, SoChuong, MucDo, TrangThai, TomTat
            FROM Viec WHERE ThuTu <= 4 ORDER BY ThuTu, BaiId DESC;
            """;
        return Doc(sql, nguoiId, boMonId, "GiaoVien");
    }

    public DataTable LichSu(int nguoiId, int? boMonId, string vaiTro, int? baiId = null, int? deThiId = null,
        int? gioiHan = null)
    {
        const string sql = """
            SELECT TOP (@GioiHan) h.HistoryLogId, h.LoaiDoiTuong, h.DoiTuongId, h.HanhDong, h.LuotGui,
                   h.GhiChu, h.ThoiDiem, actor.TenDangNhap AS NguoiThucHien,
                   COALESCE(d.TenDe, LEFT(b.NoiDung, 60), t.TenDangNhap, bp.TenBoMon, bm.TenBoMon) AS TenDoiTuong
            FROM dbo.HistoryLog AS h
            JOIN dbo.TaiKhoan AS actor ON actor.TaiKhoanId = h.NguoiThucHienId
            LEFT JOIN dbo.BaiTrongThuVien AS b ON h.LoaiDoiTuong = N'BaiThuVien' AND b.BaiId = h.DoiTuongId
            LEFT JOIN dbo.MonHoc AS mb ON mb.MonHocId = b.MonHocId
            LEFT JOIN dbo.DeThi AS d ON h.LoaiDoiTuong = N'DeThi' AND d.DeThiId = h.DoiTuongId
            LEFT JOIN dbo.TaiKhoan AS t ON h.LoaiDoiTuong = N'TaiKhoan' AND t.TaiKhoanId = h.DoiTuongId
            LEFT JOIN dbo.BoMon AS bm ON h.LoaiDoiTuong IN (N'BoMon', N'Nganh') AND bm.BoMonId = h.DoiTuongId
            LEFT JOIN dbo.BoMonPhuTrach AS bp ON h.LoaiDoiTuong = N'BoMonPhuTrach' AND bp.BoMonPhuTrachId = h.DoiTuongId
            WHERE (@BaiId IS NULL OR (h.LoaiDoiTuong = N'BaiThuVien' AND h.DoiTuongId = @BaiId))
              AND (@DeThiId IS NULL OR (h.LoaiDoiTuong = N'DeThi' AND h.DoiTuongId = @DeThiId))
              AND (
                (@VaiTro = N'GiaoVien' AND h.LoaiDoiTuong = N'BaiThuVien'
                    AND COALESCE(h.NguoiSoHuuId, b.NguoiTaoId) = @NguoiId
                    AND (@BoMonId IS NULL OR COALESCE(h.BoMonId, mb.BoMonId) = @BoMonId)
                    AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiId
                      AND p.MonHocId=mb.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1))
                OR (@VaiTro = N'TruongBoMon' AND h.LoaiDoiTuong = N'BaiThuVien'
                    AND (@BoMonId IS NULL OR COALESCE(h.BoMonId, mb.BoMonId) = @BoMonId)
                    AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiId
                      AND p.MonHocId=mb.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1))
                OR (@VaiTro = N'KhaoThi' AND h.LoaiDoiTuong = N'DeThi'
                    AND COALESCE(h.NguoiSoHuuId, d.NguoiTaoId) = @NguoiId)
                OR (@VaiTro = N'QuanTriVien' AND h.LoaiDoiTuong IN (N'TaiKhoan', N'BoMon', N'Nganh', N'BoMonPhuTrach'))
              )
            ORDER BY h.HistoryLogId DESC;
            """;
        return Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@BaiId", baiId), SoNguyen("@DeThiId", deThiId),
            SoNguyen("@GioiHan", gioiHan ?? int.MaxValue));
    }

    public DataTable BaoCaoBai(int nguoiId, int? boMonId, string vaiTro, int? monHocId, DateTime? tuNgay, DateTime? denNgay)
    {
        var sql = """
            SELECT m.MaMon, m.TenMon, COUNT(*) AS TongBai,
                   SUM(CASE WHEN b.TrangThai = N'Nhap' THEN 1 ELSE 0 END) AS Nhap,
                   SUM(CASE WHEN b.TrangThai = N'ChoDuyet' THEN 1 ELSE 0 END) AS ChoDuyet,
                   SUM(CASE WHEN b.TrangThai = N'YeuCauSua' THEN 1 ELSE 0 END) AS YeuCauSua,
                   SUM(CASE WHEN b.TrangThai = N'SanSang' THEN 1 ELSE 0 END) AS SanSang,
                   SUM(CASE WHEN b.TrangThai = N'NgungSuDung' THEN 1 ELSE 0 END) AS NgungSuDung,
                   SUM(CASE WHEN b.MucDo = 1 THEN 1 ELSE 0 END) AS Muc1,
                   SUM(CASE WHEN b.MucDo = 2 THEN 1 ELSE 0 END) AS Muc2,
                   SUM(CASE WHEN b.MucDo = 3 THEN 1 ELSE 0 END) AS Muc3
            FROM dbo.BaiTrongThuVien AS b JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE (@VaiTro = N'QuanTriVien' OR
            """ + PhamViBai + """
            )
              AND (@MonHocId IS NULL OR b.MonHocId = @MonHocId)
              AND (@TuNgay IS NULL OR b.NgayTao >= @TuNgay)
              AND (@DenNgay IS NULL OR b.NgayTao < @DenNgay)
            GROUP BY m.MonHocId, m.MaMon, m.TenMon ORDER BY m.MaMon;
            """;
        return Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@MonHocId", monHocId),
            Ngay("@TuNgay", tuNgay), Ngay("@DenNgay", denNgay));
    }

    public DataTable BaoCaoDongGop(int nguoiId, int? boMonId, string vaiTro, int? monHocId, DateTime? tuNgay, DateTime? denNgay)
    {
        var sql = """
            SELECT t.TenDangNhap, COUNT(*) AS TongBai,
                   SUM(CASE WHEN b.TrangThai = N'SanSang' THEN 1 ELSE 0 END) AS SanSang,
                   SUM(CASE WHEN b.TrangThai = N'ChoDuyet' THEN 1 ELSE 0 END) AS ChoDuyet,
                   SUM(CASE WHEN b.TrangThai = N'YeuCauSua' THEN 1 ELSE 0 END) AS YeuCauSua
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS t ON t.TaiKhoanId = b.NguoiTaoId
            WHERE (@VaiTro = N'QuanTriVien' OR
            """ + PhamViBai + """
            )
              AND (@MonHocId IS NULL OR b.MonHocId = @MonHocId)
              AND (@TuNgay IS NULL OR b.NgayTao >= @TuNgay)
              AND (@DenNgay IS NULL OR b.NgayTao < @DenNgay)
            GROUP BY t.TaiKhoanId, t.TenDangNhap ORDER BY TongBai DESC, t.TenDangNhap;
            """;
        return Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@MonHocId", monHocId),
            Ngay("@TuNgay", tuNgay), Ngay("@DenNgay", denNgay));
    }

    public DataTable BaoCaoDe(int nguoiId, int? boMonId, string vaiTro, int? monHocId, DateTime? tuNgay, DateTime? denNgay)
    {
        const string sql = """
            SELECT m.MaMon, m.TenMon, COUNT(*) AS TongDe,
                   SUM(CASE WHEN d.TrangThai = N'Nhap' THEN 1 ELSE 0 END) AS Nhap,
                   SUM(CASE WHEN d.TrangThai = N'SanSangIn' THEN 1 ELSE 0 END) AS SanSangIn,
                   SUM(CASE WHEN d.TrangThai NOT IN (N'Nhap', N'SanSangIn') THEN 1 ELSE 0 END) AS Khac,
                   SUM(CONVERT(bigint, d.SoBai)) AS TongSoBai
            FROM dbo.DeThi AS d JOIN dbo.MonHoc AS m ON m.MonHocId = d.MonHocId
            WHERE (@VaiTro = N'QuanTriVien' OR (@VaiTro = N'KhaoThi' AND d.NguoiTaoId = @NguoiId))
              AND (@MonHocId IS NULL OR d.MonHocId = @MonHocId)
              AND (@TuNgay IS NULL OR d.NgayTao >= @TuNgay)
              AND (@DenNgay IS NULL OR d.NgayTao < @DenNgay)
            GROUP BY m.MonHocId, m.MaMon, m.TenMon ORDER BY m.MaMon;
            """;
        return Doc(sql, nguoiId, boMonId, vaiTro, SoNguyen("@MonHocId", monHocId),
            Ngay("@TuNgay", tuNgay), Ngay("@DenNgay", denNgay));
    }

    private DataTable Doc(string sql, int nguoiId, int? boMonId, string vaiTro, params SqlParameter[] thamSo)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@NguoiId", SqlDbType.Int).Value = nguoiId;
        command.Parameters.Add(SoNguyen("@BoMonId", boMonId));
        command.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 20).Value = vaiTro;
        command.Parameters.AddRange(thamSo);
        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);
        return bang;
    }
    private static string MauTim(string tu)
        => "%" + tu.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
    private static SqlParameter SoNguyen(string ten, int? giaTri)
        => new(ten, SqlDbType.Int) { Value = (object?)giaTri ?? DBNull.Value };
    private static SqlParameter VanBan(string ten, int doDai, string giaTri)
        => new(ten, SqlDbType.NVarChar, doDai) { Value = giaTri };
    private static SqlParameter Ngay(string ten, DateTime? giaTri)
        => new(ten, SqlDbType.DateTime2) { Value = (object?)giaTri ?? DBNull.Value };
}
