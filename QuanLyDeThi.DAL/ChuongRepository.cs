using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class ChuongRepository(string connectionString)
{
    public DataTable LayDanhSach(int? monHocId, int? boMonId)
    {
        const string sql = """
            SELECT c.ChuongId, c.MonHocId, c.SoChuong, c.TenChuong, m.MaMon, m.TenMon
            FROM dbo.Chuong AS c
            JOIN dbo.MonHoc AS m ON m.MonHocId = c.MonHocId
            WHERE (@MonHocId IS NULL OR c.MonHocId = @MonHocId)
              AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
            ORDER BY m.MaMon, c.SoChuong;
            """;

        return Doc(sql, SoNguyen("@MonHocId", monHocId), SoNguyen("@BoMonId", boMonId));
    }

    public DataRow? TimTheoId(int chuongId, int? boMonId)
    {
        const string sql = """
            SELECT c.ChuongId, c.MonHocId, c.SoChuong, c.TenChuong
            FROM dbo.Chuong AS c
            JOIN dbo.MonHoc AS m ON m.MonHocId = c.MonHocId
            WHERE c.ChuongId = @ChuongId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId);
            """;

        var bang = Doc(sql, SoNguyen("@ChuongId", chuongId), SoNguyen("@BoMonId", boMonId));
        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public string? Luu(int? chuongId, int? boMonId, int monHocId, int soChuong, string tenChuong)
    {
        const string dau = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            IF NOT EXISTS (
                SELECT 1 FROM dbo.MonHoc
                WHERE MonHocId = @MonHocId AND (@BoMonId IS NULL OR BoMonId = @BoMonId)
            )
            BEGIN
                SELECT N'Môn học không còn khả dụng trong phạm vi quản lý của bạn.';
                RETURN;
            END;
            """;

        const string them = """
            INSERT INTO dbo.Chuong (MonHocId, SoChuong, TenChuong)
            VALUES (@MonHocId, @SoChuong, @TenChuong);
            SELECT CAST(NULL AS nvarchar(250));
            """;

        const string sua = """
            DECLARE @MonCu int;
            SELECT @MonCu = c.MonHocId
            FROM dbo.Chuong AS c WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.MonHoc AS m ON m.MonHocId = c.MonHocId
            WHERE c.ChuongId = @ChuongId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId);

            IF @MonCu IS NULL
            BEGIN
                SELECT N'Chương không còn khả dụng trong phạm vi quản lý của bạn.';
                RETURN;
            END;

            IF @MonCu <> @MonHocId AND (
                EXISTS (SELECT 1 FROM dbo.BaiTrongThuVien WHERE ChuongId = @ChuongId)
                OR EXISTS (SELECT 1 FROM dbo.ChiTietDeThi WHERE ChuongId = @ChuongId)
            )
            BEGIN
                SELECT N'Chương đã có bài hoặc được dùng trong đề. Hãy giữ môn học hiện tại.';
                RETURN;
            END;

            UPDATE dbo.Chuong
            SET MonHocId = @MonHocId, SoChuong = @SoChuong, TenChuong = @TenChuong
            WHERE ChuongId = @ChuongId;
            SELECT CAST(NULL AS nvarchar(250));
            """;

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(dau + (chuongId.HasValue ? sua : them), connection, transaction);
        command.Parameters.Add(SoNguyen("@BoMonId", boMonId));
        command.Parameters.Add(SoNguyen("@MonHocId", monHocId));
        command.Parameters.Add(SoNguyen("@SoChuong", soChuong));
        command.Parameters.Add("@TenChuong", SqlDbType.NVarChar, 150).Value = tenChuong;
        if (chuongId is int id)
            command.Parameters.Add(SoNguyen("@ChuongId", id));

        try
        {
            return HoanTat(command, transaction);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return "Môn học này đã có số chương đó. Hãy chọn số chương khác.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Dữ liệu tham chiếu đã thay đổi. Hãy mở lại chương và kiểm tra môn học.";
        }
    }

    public string? Xoa(int chuongId, int? boMonId)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            DECLARE @ChuongTonTai int;
            SELECT @ChuongTonTai = c.ChuongId
            FROM dbo.Chuong AS c WITH (UPDLOCK, HOLDLOCK)
            JOIN dbo.MonHoc AS m ON m.MonHocId = c.MonHocId
            WHERE c.ChuongId = @ChuongId AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId);

            IF @ChuongTonTai IS NULL
            BEGIN
                SELECT N'Chương không còn khả dụng trong phạm vi quản lý của bạn.';
                RETURN;
            END;

            IF EXISTS (SELECT 1 FROM dbo.BaiTrongThuVien WITH (UPDLOCK, HOLDLOCK) WHERE ChuongId = @ChuongId)
                OR EXISTS (SELECT 1 FROM dbo.ChiTietDeThi WITH (UPDLOCK, HOLDLOCK) WHERE ChuongId = @ChuongId)
            BEGIN
                SELECT N'Chương đang có bài trong thư viện hoặc được dùng trong đề thi nên chưa thể xóa.';
                RETURN;
            END;

            DELETE FROM dbo.Chuong WHERE ChuongId = @ChuongId;
            SELECT CAST(NULL AS nvarchar(250));
            """;

        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add(SoNguyen("@ChuongId", chuongId));
        command.Parameters.Add(SoNguyen("@BoMonId", boMonId));

        try
        {
            return HoanTat(command, transaction);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Chương đang có dữ liệu tham chiếu nên chưa thể xóa.";
        }
    }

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

    private static SqlParameter SoNguyen(string ten, int? giaTri)
        => new(ten, SqlDbType.Int) { Value = (object?)giaTri ?? DBNull.Value };

    private static string? HoanTat(SqlCommand command, SqlTransaction transaction)
    {
        var ketQua = command.ExecuteScalar();
        if (ketQua is DBNull)
        {
            transaction.Commit();
            return null;
        }

        transaction.Rollback();
        return ketQua as string ?? "SQL Server chưa trả về kết quả lưu chương.";
    }
}
