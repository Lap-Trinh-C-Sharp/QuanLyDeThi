using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public sealed record BaiThuVienInput(
    int MucDo,
    string? NoiDung,
    string? DapAn,
    string? HuongDanCham,
    PhuongAnTracNghiem? PhuongAn);

public class BaiThuVienRepository(string connectionString)
{
    public bool LuuNhieuBai(int nguoiTaoId, int? boMonId, int monHocId, int chuongId,
        string loaiBai, IReadOnlyList<BaiThuVienInput> danhSach, bool guiDuyet)
    {
        if (danhSach is null || danhSach.Count == 0)
            return false;

        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @DaLuu TABLE (BaiId int NOT NULL, LuotGui int NOT NULL);

            INSERT INTO dbo.BaiTrongThuVien
                (MonHocId, ChuongId, NguoiTaoId, MucDo, NoiDung, DapAn, HuongDanCham,
                 TrangThai, LuotGui, LoaiBai, PhuongAnA, PhuongAnB, PhuongAnC, PhuongAnD)
            OUTPUT inserted.BaiId, inserted.LuotGui INTO @DaLuu (BaiId, LuotGui)
            SELECT m.MonHocId, c.ChuongId, @NguoiTaoId, @MucDo, @NoiDung, @DapAn, @HuongDanCham,
                   CASE WHEN @GuiDuyet = 1 THEN N'ChoDuyet' ELSE N'Nhap' END,
                   CONVERT(int, @GuiDuyet), @LoaiBai, @PhuongAnA, @PhuongAnB, @PhuongAnC, @PhuongAnD
            FROM dbo.MonHoc AS m
            JOIN dbo.Chuong AS c ON c.MonHocId = m.MonHocId AND c.ChuongId = @ChuongId
            WHERE m.MonHocId = @MonHocId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND EXISTS (
                  SELECT 1
                  FROM dbo.PhanCongMonHoc AS p
                  JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = p.NguoiDungId
                  WHERE p.NguoiDungId = @NguoiTaoId
                    AND p.MonHocId = m.MonHocId
                    AND p.VaiTroMonHoc = N'GiaoVien'
                    AND tk.VaiTro = N'GiaoVien'
                    AND p.DangHoatDong = 1
                    AND tk.BiKhoa = 0
              );

            INSERT INTO dbo.HistoryLog
                (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, LuotGui, BoMonId, NguoiSoHuuId)
            SELECT N'BaiThuVien', daLuu.BaiId,
                   CASE WHEN @GuiDuyet = 1 THEN N'GuiDuyetBai' ELSE N'ThemBai' END,
                   @NguoiTaoId, daLuu.LuotGui, m.BoMonId, @NguoiTaoId
            FROM @DaLuu AS daLuu
            JOIN dbo.BaiTrongThuVien AS b ON b.BaiId = daLuu.BaiId
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId;

            SELECT COUNT(*) FROM @DaLuu;
            """;

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            foreach (var bai in danhSach)
            {
                using var command = new SqlCommand(sql, connection, transaction);
                command.Parameters.Add(SoNguyen("@NguoiTaoId", nguoiTaoId));
                command.Parameters.Add(SoNguyen("@BoMonId", boMonId));
                command.Parameters.Add(SoNguyen("@MonHocId", monHocId));
                command.Parameters.Add(SoNguyen("@ChuongId", chuongId));
                command.Parameters.Add(new SqlParameter("@MucDo", SqlDbType.TinyInt) { Value = bai.MucDo });
                command.Parameters.Add("@GuiDuyet", SqlDbType.Bit).Value = guiDuyet;
                command.Parameters.Add(VanBan("@NoiDung", -1, bai.NoiDung));
                command.Parameters.Add(VanBan("@DapAn", -1, bai.DapAn));
                command.Parameters.Add(VanBan("@HuongDanCham", -1, bai.HuongDanCham));
                command.Parameters.Add(VanBan("@LoaiBai", 12, loaiBai));
                command.Parameters.Add(VanBan("@PhuongAnA", -1, bai.PhuongAn?.A));
                command.Parameters.Add(VanBan("@PhuongAnB", -1, bai.PhuongAn?.B));
                command.Parameters.Add(VanBan("@PhuongAnC", -1, bai.PhuongAn?.C));
                command.Parameters.Add(VanBan("@PhuongAnD", -1, bai.PhuongAn?.D));

                if (command.ExecuteScalar() is not int soDong || soDong != 1)
                {
                    transaction.Rollback();
                    return false;
                }
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            if (transaction.Connection is not null)
                transaction.Rollback();
            throw;
        }
    }
    public DataTable LayChuong(int monHocId, int? boMonId, int nguoiId, string vaiTroMonHoc)
    {
        const string sql = """
            SELECT c.ChuongId, c.SoChuong, c.TenChuong
            FROM dbo.Chuong AS c
            JOIN dbo.MonHoc AS m ON m.MonHocId = c.MonHocId
            WHERE c.MonHocId = @MonHocId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND (@VaiTroMonHoc IN (N'KhaoThi', N'QuanTriVien') OR (
                  @VaiTroMonHoc IN (N'GiaoVien', N'TruongBoMon') AND EXISTS (
                  SELECT 1
                  FROM dbo.PhanCongMonHoc AS p
                  JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = p.NguoiDungId
                  WHERE p.NguoiDungId = @NguoiId AND p.MonHocId = m.MonHocId
                    AND p.VaiTroMonHoc = @VaiTroMonHoc AND p.DangHoatDong = 1
                    AND tk.VaiTro = @VaiTroMonHoc AND tk.BiKhoa = 0)))
            ORDER BY c.SoChuong;
            """;

        return Doc(sql, SoNguyen("@MonHocId", monHocId), SoNguyen("@BoMonId", boMonId),
            SoNguyen("@NguoiId", nguoiId), VanBan("@VaiTroMonHoc", 20, vaiTroMonHoc));
    }

    public DataTable LayChuong(int monHocId, int boMonId)
    {
        const string sql = """
            SELECT c.ChuongId, c.SoChuong, c.TenChuong
            FROM dbo.Chuong AS c
            JOIN dbo.MonHoc AS m ON m.MonHocId = c.MonHocId
            WHERE c.MonHocId = @MonHocId AND m.BoMonId = @BoMonId
            ORDER BY c.SoChuong;
            """;

        return Doc(sql, SoNguyen("@MonHocId", monHocId), SoNguyen("@BoMonId", boMonId));
    }
    public DataTable LayDanhSach(int nguoiTaoId, int? boMonId, string? loaiBai = null)
    {
        const string sql = """
            SELECT b.BaiId, b.MonHocId, m.MaMon, m.TenMon, b.MucDo, b.TrangThai,
                   b.ChuongId, c.SoChuong, c.TenChuong,
                   b.LyDoYeuCauSua, LEFT(b.NoiDung, 120) AS TomTat,
                   CAST(CASE WHEN b.TrangThai = N'Nhap' AND b.LuotGui = 0
                       AND NOT EXISTS (SELECT 1 FROM dbo.ChiTietDeThi AS ct WHERE ct.BaiId = b.BaiId)
                       THEN 1 ELSE 0 END AS bit) AS CoTheXoa,
                   dn.DeNghiId, dn.ChapThuan, dn.LyDoXuLy
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            OUTER APPLY (
                SELECT TOP (1) d.DeNghiId, d.ChapThuan, d.LyDoXuLy
                FROM dbo.DeNghiNgungSuDungBai AS d
                WHERE d.BaiId = b.BaiId
                ORDER BY d.DeNghiId DESC
            ) AS dn
            WHERE b.NguoiTaoId = @NguoiTaoId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1)
              AND (@LoaiBai IS NULL OR b.LoaiBai = @LoaiBai)
            ORDER BY b.BaiId DESC;
            """;

        return Doc(sql, SoNguyen("@NguoiTaoId", nguoiTaoId), SoNguyen("@BoMonId", boMonId),
            VanBan("@LoaiBai", 12, loaiBai));
    }

    public DataRow? TimBaiDeSua(int baiId, int nguoiTaoId, int? boMonId)
    {
        const string sql = """
            SELECT b.MonHocId, b.ChuongId, b.MucDo, b.NoiDung, b.DapAn, b.HuongDanCham,
                   b.LyDoYeuCauSua, b.LoaiBai, b.PhuongAnA, b.PhuongAnB, b.PhuongAnC, b.PhuongAnD
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId
              AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId) AND b.TrangThai IN (N'Nhap', N'YeuCauSua')
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1);
            """;

        var bang = Doc(sql, SoNguyen("@BaiId", baiId),
            SoNguyen("@NguoiTaoId", nguoiTaoId), SoNguyen("@BoMonId", boMonId));

        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public bool LuuBai(int? baiId, int nguoiTaoId, int? boMonId, int monHocId,
        int chuongId, byte mucDo, string? noiDung, string? dapAn, string? huongDanCham, bool guiDuyet,
        string loaiBai = HinhThucBai.TuLuan, PhuongAnTracNghiem? phuongAn = null)
    {
        const string dau = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @DaLuu TABLE (BaiId int NOT NULL, LuotGui int NOT NULL);
            """;

        const string them = """
            INSERT INTO dbo.BaiTrongThuVien
                (MonHocId, ChuongId, NguoiTaoId, MucDo, NoiDung, DapAn, HuongDanCham, TrangThai, LuotGui,
                 LoaiBai, PhuongAnA, PhuongAnB, PhuongAnC, PhuongAnD)
            OUTPUT inserted.BaiId, inserted.LuotGui INTO @DaLuu (BaiId, LuotGui)
            SELECT m.MonHocId, c.ChuongId, @NguoiTaoId, @MucDo, @NoiDung, @DapAn, @HuongDanCham,
                   CASE WHEN @GuiDuyet = 1 THEN N'ChoDuyet' ELSE N'Nhap' END,
                   CONVERT(int, @GuiDuyet), @LoaiBai, @PhuongAnA, @PhuongAnB, @PhuongAnC, @PhuongAnD
            FROM dbo.MonHoc AS m
            JOIN dbo.Chuong AS c ON c.MonHocId = m.MonHocId AND c.ChuongId = @ChuongId
            WHERE m.MonHocId = @MonHocId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1);
            """;

        const string sua = """
            UPDATE b
            SET MonHocId = @MonHocId, ChuongId = @ChuongId, MucDo = @MucDo, NoiDung = @NoiDung,
                DapAn = @DapAn, HuongDanCham = @HuongDanCham,
                PhuongAnA = @PhuongAnA, PhuongAnB = @PhuongAnB, PhuongAnC = @PhuongAnC, PhuongAnD = @PhuongAnD,
                TrangThai = CASE WHEN @GuiDuyet = 1 THEN N'ChoDuyet' ELSE b.TrangThai END,
                LuotGui = b.LuotGui + CONVERT(int, @GuiDuyet),
                NguoiDuyetId = NULL, NgayDuyet = NULL,
                LyDoYeuCauSua = CASE WHEN @GuiDuyet = 1 THEN NULL ELSE b.LyDoYeuCauSua END
            OUTPUT inserted.BaiId, inserted.LuotGui INTO @DaLuu (BaiId, LuotGui)
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS monCu ON monCu.MonHocId = b.MonHocId
            JOIN dbo.MonHoc AS monMoi ON monMoi.MonHocId = @MonHocId
            JOIN dbo.Chuong AS c ON c.MonHocId = monMoi.MonHocId AND c.ChuongId = @ChuongId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId
              AND b.TrangThai IN (N'Nhap', N'YeuCauSua') AND b.LoaiBai = @LoaiBai
              AND (@BoMonId IS NULL OR (monCu.BoMonId = @BoMonId AND monMoi.BoMonId = @BoMonId))
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=monCu.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1)
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=monMoi.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1);
            """;

        const string cuoi = """
            INSERT INTO dbo.HistoryLog
                (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, LuotGui, BoMonId, NguoiSoHuuId)
            SELECT N'BaiThuVien', BaiId,
                   CASE WHEN @GuiDuyet = 1 THEN N'GuiDuyetBai'
                        WHEN @LaSua = 1 THEN N'SuaBai' ELSE N'ThemBai' END,
                   @NguoiTaoId, LuotGui, @BoMonId, @NguoiTaoId
            FROM @DaLuu;
            SELECT COUNT(*) FROM @DaLuu;
            """;

        var sql = string.Join("\n", dau, baiId.HasValue ? sua : them, cuoi);
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);

        if (baiId is int id)
            command.Parameters.Add(SoNguyen("@BaiId", id));

        command.Parameters.Add(SoNguyen("@NguoiTaoId", nguoiTaoId));
        command.Parameters.Add(SoNguyen("@BoMonId", boMonId));
        command.Parameters.Add(SoNguyen("@MonHocId", monHocId));
        command.Parameters.Add(SoNguyen("@ChuongId", chuongId));
        command.Parameters.Add("@MucDo", SqlDbType.TinyInt).Value = mucDo;
        command.Parameters.Add("@GuiDuyet", SqlDbType.Bit).Value = guiDuyet;
        command.Parameters.Add("@LaSua", SqlDbType.Bit).Value = baiId.HasValue;
        command.Parameters.Add(VanBan("@NoiDung", -1, noiDung));
        command.Parameters.Add(VanBan("@DapAn", -1, dapAn));
        command.Parameters.Add(VanBan("@HuongDanCham", -1, huongDanCham));
        command.Parameters.Add(VanBan("@LoaiBai", 12, loaiBai));
        command.Parameters.Add(VanBan("@PhuongAnA", -1, phuongAn?.A));
        command.Parameters.Add(VanBan("@PhuongAnB", -1, phuongAn?.B));
        command.Parameters.Add(VanBan("@PhuongAnC", -1, phuongAn?.C));
        command.Parameters.Add(VanBan("@PhuongAnD", -1, phuongAn?.D));

        return HoanTatLuu(command, transaction);
    }

    public DataTable LayChoDuyet(int? boMonId, int nguoiDuyetId, int? gioiHan = null)
    {
        const string sql = """
            SELECT TOP (@GioiHan) b.BaiId, m.MaMon, m.TenMon, b.MucDo, b.LuotGui, b.LoaiBai,
                   b.ChuongId, c.SoChuong, c.TenChuong,
                   tk.TenDangNhap, LEFT(b.NoiDung, 120) AS TomTat, COUNT_BIG(*) OVER () AS TongChoDuyet
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = b.NguoiTaoId
            WHERE (@BoMonId IS NULL OR m.BoMonId = @BoMonId) AND b.TrangThai = N'ChoDuyet'
              AND b.NguoiTaoId <> @NguoiDuyetId
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiDuyetId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1)
            ORDER BY b.BaiId ASC;
            """;

        return Doc(sql, SoNguyen("@BoMonId", boMonId), SoNguyen("@NguoiDuyetId", nguoiDuyetId),
            SoNguyen("@GioiHan", gioiHan ?? int.MaxValue));
    }

    public DataRow? TimBaiChoDuyet(int baiId, int? boMonId, int nguoiDuyetId)
    {
        const string sql = """
            SELECT b.BaiId, b.MucDo, b.NoiDung, b.DapAn, b.HuongDanCham, b.LuotGui,
                   b.LoaiBai, b.PhuongAnA, b.PhuongAnB, b.PhuongAnC, b.PhuongAnD,
                   b.ChuongId, c.SoChuong, c.TenChuong,
                   m.MaMon, m.TenMon, tk.TenDangNhap
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = b.NguoiTaoId
            WHERE b.BaiId = @BaiId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND b.TrangThai = N'ChoDuyet' AND b.NguoiTaoId <> @NguoiDuyetId
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiDuyetId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1);
            """;

        var bang = Doc(sql, SoNguyen("@BaiId", baiId),
            SoNguyen("@BoMonId", boMonId), SoNguyen("@NguoiDuyetId", nguoiDuyetId));

        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public bool XuLyDuyet(int baiId, int luotGui, int? boMonId, int nguoiDuyetId,
        bool chapNhan, string? lyDo)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @DaXuLy TABLE (BaiId int NOT NULL, LuotGui int NOT NULL, NguoiTaoId int NOT NULL);

            UPDATE b
            SET TrangThai = CASE WHEN @ChapNhan = 1 THEN N'SanSang' ELSE N'YeuCauSua' END,
                NguoiDuyetId = CASE WHEN @ChapNhan = 1 THEN @NguoiDuyetId ELSE NULL END,
                NgayDuyet = CASE WHEN @ChapNhan = 1 THEN SYSUTCDATETIME() ELSE NULL END,
                LyDoYeuCauSua = CASE WHEN @ChapNhan = 1 THEN NULL ELSE @LyDo END
            OUTPUT inserted.BaiId, inserted.LuotGui, inserted.NguoiTaoId INTO @DaXuLy (BaiId, LuotGui, NguoiTaoId)
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.LuotGui = @LuotGui AND b.TrangThai = N'ChoDuyet'
              AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId) AND b.NguoiTaoId <> @NguoiDuyetId
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiDuyetId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1)
              AND (@ChapNhan = 0 OR (
                  c.ChuongId IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(b.NoiDung)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(b.DapAn)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(b.HuongDanCham)), N'') IS NOT NULL
              ));

            INSERT INTO dbo.HistoryLog
                (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, LuotGui, GhiChu, BoMonId, NguoiSoHuuId)
            SELECT N'BaiThuVien', BaiId,
                   CASE WHEN @ChapNhan = 1 THEN N'DuyetBai' ELSE N'TraBai' END,
                   @NguoiDuyetId, LuotGui, @LyDo, @BoMonId, NguoiTaoId
            FROM @DaXuLy;

            SELECT COUNT(*) FROM @DaXuLy;
            """;

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(SoNguyen("@BaiId", baiId));
        command.Parameters.Add(SoNguyen("@LuotGui", luotGui));
        command.Parameters.Add(SoNguyen("@BoMonId", boMonId));
        command.Parameters.Add(SoNguyen("@NguoiDuyetId", nguoiDuyetId));
        command.Parameters.Add("@ChapNhan", SqlDbType.Bit).Value = chapNhan;
        command.Parameters.Add(VanBan("@LyDo", 500, lyDo));

        return HoanTatLuu(command, transaction);
    }

    private static SqlParameter SoNguyen(string ten, int? giaTri)
        => new(ten, SqlDbType.Int) { Value = (object?)giaTri ?? DBNull.Value };

    public string? Xoa(int baiId, int nguoiTaoId, int? boMonId)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @MaMon nvarchar(20), @TrangThai nvarchar(20), @LuotGui int;
            SELECT @MaMon = m.MaMon, @TrangThai = b.TrangThai, @LuotGui = b.LuotGui
            FROM dbo.BaiTrongThuVien AS b WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1);
            IF @MaMon IS NULL
            BEGIN
                SELECT N'Bài không còn trong thư viện của bạn.';
                RETURN;
            END;
            IF @TrangThai IS NULL OR @TrangThai <> N'Nhap' OR @LuotGui IS NULL OR @LuotGui <> 0
            BEGIN
                SELECT N'Chỉ được xóa bài nháp chưa từng gửi duyệt.';
                RETURN;
            END;
            IF EXISTS (SELECT 1 FROM dbo.ChiTietDeThi WITH (UPDLOCK, HOLDLOCK) WHERE BaiId = @BaiId)
            BEGIN
                SELECT N'Bài đã được sử dụng trong đề thi nên chưa thể xóa.';
                RETURN;
            END;
            DELETE FROM dbo.BaiTrongThuVien WHERE BaiId = @BaiId;
            INSERT INTO dbo.HistoryLog
                (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, LuotGui, GhiChu, BoMonId, NguoiSoHuuId)
            VALUES (N'BaiThuVien', @BaiId, N'XoaBai', @NguoiTaoId, @LuotGui,
                    CONCAT(N'Môn ', @MaMon), @BoMonId, @NguoiTaoId);
            SELECT CAST(NULL AS nvarchar(500));
            """;
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(SoNguyen("@BaiId", baiId));
        command.Parameters.Add(SoNguyen("@NguoiTaoId", nguoiTaoId));
        command.Parameters.Add(SoNguyen("@BoMonId", boMonId));
        try
        {
            var ketQua = command.ExecuteScalar();
            if (ketQua is DBNull) { transaction.Commit(); return null; }
            transaction.Rollback();
            return ketQua as string ?? "SQL Server chưa trả về kết quả xóa.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Bài đang có dữ liệu tham chiếu nên chưa thể xóa.";
        }
    }

    public DataRow? TimBaiDeNghiNgungSuDung(int baiId, int nguoiTaoId, int? boMonId)
    {
        const string sql = """
            SELECT b.BaiId, b.LoaiBai, m.MaMon, m.TenMon, LEFT(b.NoiDung, 240) AS TomTat
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1)
              AND b.TrangThai = N'SanSang'
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.DeNghiNgungSuDungBai AS d
                  WHERE d.BaiId = b.BaiId AND d.ChapThuan IS NULL
              );
            """;

        var bang = Doc(sql, SoNguyen("@BaiId", baiId), SoNguyen("@NguoiTaoId", nguoiTaoId),
            SoNguyen("@BoMonId", boMonId));
        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public bool GuiDeNghiNgungSuDung(int baiId, int nguoiTaoId, int? boMonId, string lyDo)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            DECLARE @LuotGui int;
            SELECT @LuotGui = b.LuotGui
            FROM dbo.BaiTrongThuVien AS b WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiTaoId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'GiaoVien' AND p.DangHoatDong=1)
              AND b.TrangThai = N'SanSang';

            IF @LuotGui IS NULL OR EXISTS (
                SELECT 1 FROM dbo.DeNghiNgungSuDungBai
                WHERE BaiId = @BaiId AND ChapThuan IS NULL
            )
            BEGIN
                SELECT 0;
                RETURN;
            END;

            INSERT INTO dbo.DeNghiNgungSuDungBai (BaiId, NguoiDeNghiId, LyDo)
            VALUES (@BaiId, @NguoiTaoId, @LyDo);

            INSERT INTO dbo.HistoryLog
                (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, LuotGui, GhiChu, BoMonId, NguoiSoHuuId)
            VALUES (N'BaiThuVien', @BaiId, N'DeNghiNgungSuDung', @NguoiTaoId, @LuotGui, @LyDo, @BoMonId, @NguoiTaoId);

            SELECT 1;
            """;

        return LuuDeNghiNgungSuDung(sql, SoNguyen("@BaiId", baiId), SoNguyen("@NguoiTaoId", nguoiTaoId),
            SoNguyen("@BoMonId", boMonId), VanBan("@LyDo", 500, lyDo));
    }

    public DataTable LayDeNghiNgungSuDung(int? boMonId, int nguoiDuyetId)
    {
        const string sql = """
            SELECT d.DeNghiId, b.BaiId, m.MaMon, m.TenMon, c.SoChuong, c.TenChuong,
                   COALESCE(NULLIF(t.HoTen, N''), t.TenDangNhap) AS NguoiDeNghi,
                   d.LyDo, d.NgayGui, LEFT(b.NoiDung, 240) AS TomTat
            FROM dbo.DeNghiNgungSuDungBai AS d
            JOIN dbo.BaiTrongThuVien AS b ON b.BaiId = d.BaiId AND b.NguoiTaoId = d.NguoiDeNghiId
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS t ON t.TaiKhoanId = d.NguoiDeNghiId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            WHERE d.ChapThuan IS NULL AND b.TrangThai = N'SanSang'
              AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId) AND d.NguoiDeNghiId <> @NguoiDuyetId
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiDuyetId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1)
            ORDER BY d.NgayGui, d.DeNghiId;
            """;

        return Doc(sql, SoNguyen("@BoMonId", boMonId), SoNguyen("@NguoiDuyetId", nguoiDuyetId));
    }

    public bool XuLyDeNghiNgungSuDung(int deNghiId, int? boMonId, int nguoiDuyetId, bool chapThuan, string? lyDo)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            DECLARE @BaiId int = (
                SELECT BaiId FROM dbo.DeNghiNgungSuDungBai WHERE DeNghiId = @DeNghiId AND ChapThuan IS NULL
            );
            DECLARE @NguoiTaoId int, @LuotGui int;
            SELECT @NguoiTaoId = b.NguoiTaoId, @LuotGui = b.LuotGui
            FROM dbo.BaiTrongThuVien AS b WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.TrangThai = N'SanSang'
              AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId) AND b.NguoiTaoId <> @NguoiDuyetId
              AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc p WHERE p.NguoiDungId=@NguoiDuyetId
                  AND p.MonHocId=m.MonHocId AND p.VaiTroMonHoc=N'TruongBoMon' AND p.DangHoatDong=1);

            IF @NguoiTaoId IS NULL
            BEGIN
                SELECT 0;
                RETURN;
            END;

            UPDATE dbo.DeNghiNgungSuDungBai
            SET ChapThuan = @ChapThuan, NguoiXuLyId = @NguoiDuyetId, NgayXuLy = SYSUTCDATETIME(), LyDoXuLy = @LyDo
            WHERE DeNghiId = @DeNghiId AND BaiId = @BaiId AND NguoiDeNghiId = @NguoiTaoId AND ChapThuan IS NULL;

            IF @@ROWCOUNT <> 1
            BEGIN
                SELECT 0;
                RETURN;
            END;

            IF @ChapThuan = 1
                UPDATE dbo.BaiTrongThuVien SET TrangThai = N'NgungSuDung' WHERE BaiId = @BaiId;

            INSERT INTO dbo.HistoryLog
                (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, LuotGui, GhiChu, BoMonId, NguoiSoHuuId)
            VALUES (N'BaiThuVien', @BaiId,
                    CASE WHEN @ChapThuan = 1 THEN N'NgungSuDungBai' ELSE N'TuChoiNgungSuDungBai' END,
                    @NguoiDuyetId, @LuotGui, @LyDo, @BoMonId, @NguoiTaoId);

            SELECT 1;
            """;

        return LuuDeNghiNgungSuDung(sql, SoNguyen("@DeNghiId", deNghiId), SoNguyen("@BoMonId", boMonId),
            SoNguyen("@NguoiDuyetId", nguoiDuyetId), new SqlParameter("@ChapThuan", SqlDbType.Bit) { Value = chapThuan },
            VanBan("@LyDo", 500, lyDo));
    }

    private bool LuuDeNghiNgungSuDung(string sql, params SqlParameter[] thamSo)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(thamSo);
        return HoanTatLuu(command, transaction);
    }

    private static SqlParameter VanBan(string ten, int kichThuoc, string? giaTri)
        => new(ten, SqlDbType.NVarChar, kichThuoc) { Value = (object?)giaTri ?? DBNull.Value };

    private DataTable Doc(string sql, params SqlParameter[] thamSo)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(thamSo);
        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);
        return bang;
    }

    private static bool HoanTatLuu(SqlCommand command, SqlTransaction transaction)
    {
        if (command.ExecuteScalar() is int soDong && soDong == 1)
        {
            transaction.Commit();
            return true;
        }

        transaction.Rollback();
        return false;
    }
}
