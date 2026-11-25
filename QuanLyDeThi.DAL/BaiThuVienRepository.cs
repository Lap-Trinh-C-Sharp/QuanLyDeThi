using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class BaiThuVienRepository(string connectionString)
{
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

    public DataTable LayDanhSach(int nguoiTaoId, int boMonId)
    {
        const string sql = """
            SELECT b.BaiId, m.MaMon, m.TenMon, b.MucDo, b.TrangThai,
                   b.ChuongId, c.SoChuong, c.TenChuong,
                   b.LyDoYeuCauSua, LEFT(b.NoiDung, 120) AS TomTat
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            WHERE b.NguoiTaoId = @NguoiTaoId AND m.BoMonId = @BoMonId
            ORDER BY b.BaiId DESC;
            """;

        return Doc(sql, SoNguyen("@NguoiTaoId", nguoiTaoId), SoNguyen("@BoMonId", boMonId));
    }

    public DataRow? TimBaiDeSua(int baiId, int nguoiTaoId, int boMonId)
    {
        const string sql = """
            SELECT b.MonHocId, b.ChuongId, b.MucDo, b.NoiDung, b.DapAn, b.HuongDanCham,
                   b.LyDoYeuCauSua
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId
              AND m.BoMonId = @BoMonId AND b.TrangThai IN (N'Nhap', N'YeuCauSua');
            """;

        var bang = Doc(sql, SoNguyen("@BaiId", baiId),
            SoNguyen("@NguoiTaoId", nguoiTaoId), SoNguyen("@BoMonId", boMonId));

        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public bool LuuBai(int? baiId, int nguoiTaoId, int boMonId, int monHocId,
        int chuongId, byte mucDo, string? noiDung, string? dapAn, string? huongDanCham, bool guiDuyet)
    {
        const string dau = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @DaLuu TABLE (BaiId int NOT NULL, LuotGui int NOT NULL);
            """;

        const string them = """
            INSERT INTO dbo.BaiTrongThuVien
                (MonHocId, ChuongId, NguoiTaoId, MucDo, NoiDung, DapAn, HuongDanCham, TrangThai, LuotGui)
            OUTPUT inserted.BaiId, inserted.LuotGui INTO @DaLuu (BaiId, LuotGui)
            SELECT m.MonHocId, c.ChuongId, @NguoiTaoId, @MucDo, @NoiDung, @DapAn, @HuongDanCham,
                   CASE WHEN @GuiDuyet = 1 THEN N'ChoDuyet' ELSE N'Nhap' END,
                   CONVERT(int, @GuiDuyet)
            FROM dbo.MonHoc AS m
            JOIN dbo.Chuong AS c ON c.MonHocId = m.MonHocId AND c.ChuongId = @ChuongId
            WHERE m.MonHocId = @MonHocId AND m.BoMonId = @BoMonId;
            """;

        const string sua = """
            UPDATE b
            SET MonHocId = @MonHocId, ChuongId = @ChuongId, MucDo = @MucDo, NoiDung = @NoiDung,
                DapAn = @DapAn, HuongDanCham = @HuongDanCham,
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
              AND b.TrangThai IN (N'Nhap', N'YeuCauSua')
              AND monCu.BoMonId = @BoMonId AND monMoi.BoMonId = @BoMonId;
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

        return HoanTatLuu(command, transaction);
    }

    public DataTable LayChoDuyet(int boMonId, int nguoiDuyetId, int? gioiHan = null)
    {
        const string sql = """
            SELECT TOP (@GioiHan) b.BaiId, m.MaMon, m.TenMon, b.MucDo, b.LuotGui,
                   b.ChuongId, c.SoChuong, c.TenChuong,
                   tk.TenDangNhap, LEFT(b.NoiDung, 120) AS TomTat, COUNT_BIG(*) OVER () AS TongChoDuyet
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = b.NguoiTaoId
            WHERE m.BoMonId = @BoMonId AND b.TrangThai = N'ChoDuyet'
              AND b.NguoiTaoId <> @NguoiDuyetId
            ORDER BY b.BaiId DESC;
            """;

        return Doc(sql, SoNguyen("@BoMonId", boMonId), SoNguyen("@NguoiDuyetId", nguoiDuyetId),
            SoNguyen("@GioiHan", gioiHan ?? int.MaxValue));
    }

    public DataRow? TimBaiChoDuyet(int baiId, int boMonId, int nguoiDuyetId)
    {
        const string sql = """
            SELECT b.BaiId, b.MucDo, b.NoiDung, b.DapAn, b.HuongDanCham, b.LuotGui,
                   b.ChuongId, c.SoChuong, c.TenChuong,
                   m.MaMon, m.TenMon, tk.TenDangNhap
            FROM dbo.BaiTrongThuVien AS b
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            LEFT JOIN dbo.Chuong AS c ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = b.NguoiTaoId
            WHERE b.BaiId = @BaiId AND m.BoMonId = @BoMonId
              AND b.TrangThai = N'ChoDuyet' AND b.NguoiTaoId <> @NguoiDuyetId;
            """;

        var bang = Doc(sql, SoNguyen("@BaiId", baiId),
            SoNguyen("@BoMonId", boMonId), SoNguyen("@NguoiDuyetId", nguoiDuyetId));

        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public bool XuLyDuyet(int baiId, int luotGui, int boMonId, int nguoiDuyetId,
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
              AND m.BoMonId = @BoMonId AND b.NguoiTaoId <> @NguoiDuyetId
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

    private static SqlParameter SoNguyen(string ten, int giaTri)
        => new(ten, SqlDbType.Int) { Value = giaTri };

    public string? Xoa(int baiId, int nguoiTaoId, int boMonId)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @MaMon nvarchar(20), @LuotGui int;
            SELECT @MaMon = m.MaMon, @LuotGui = b.LuotGui
            FROM dbo.BaiTrongThuVien AS b WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.MonHoc AS m ON m.MonHocId = b.MonHocId
            WHERE b.BaiId = @BaiId AND b.NguoiTaoId = @NguoiTaoId AND m.BoMonId = @BoMonId;
            IF @MaMon IS NULL
            BEGIN
                SELECT N'Bài không còn trong thư viện của bạn.';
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
