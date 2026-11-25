using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class BoMonRepository(string connectionString)
{
    public DataTable LayDanhSach(string? tuKhoa = null)
    {
        const string sql = """
            SELECT BoMonId, TenBoMon FROM dbo.BoMon
            WHERE @Tu = N'' OR TenBoMon LIKE @Mau ORDER BY TenBoMon;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        var tu = tuKhoa?.Trim() ?? "";
        command.Parameters.Add("@Tu", SqlDbType.NVarChar, 100).Value = tu;
        command.Parameters.Add("@Mau", SqlDbType.NVarChar, 410).Value =
            "%" + tu.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);
        return bang;
    }

    public DataRow? TimTheoId(int id)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand("SELECT BoMonId, TenBoMon FROM dbo.BoMon WHERE BoMonId = @Id;", connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);
        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public string? Luu(int? id, string ten, int nguoiThucHienId)
        => ThucHien(id, ten, nguoiThucHienId, false);
    public string? Xoa(int id, int nguoiThucHienId)
        => ThucHien(id, "", nguoiThucHienId, true);

    private string? ThucHien(int? id, string ten, int nguoiThucHienId, bool xoa)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            IF NOT EXISTS (
                SELECT 1 FROM dbo.TaiKhoan
                WHERE TaiKhoanId = @NguoiThucHienId AND VaiTro = N'QuanTriVien' AND BiKhoa = 0
            )
            BEGIN
                SELECT N'Tài khoản thực hiện không còn quyền quản trị.';
                RETURN;
            END;
            DECLARE @TenCu nvarchar(100);
            IF @Id IS NOT NULL
            BEGIN
                SELECT @TenCu = TenBoMon FROM dbo.BoMon WITH (UPDLOCK, HOLDLOCK) WHERE BoMonId = @Id;
                IF @TenCu IS NULL
                BEGIN
                    SELECT N'Bộ môn không còn tồn tại.';
                    RETURN;
                END;
            END;
            IF @Xoa = 1
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE BoMonId = @Id)
                   OR EXISTS (SELECT 1 FROM dbo.MonHoc WHERE BoMonId = @Id)
                BEGIN
                    SELECT N'Bộ môn đang có tài khoản hoặc môn học tham chiếu.';
                    RETURN;
                END;
                DELETE FROM dbo.BoMon WHERE BoMonId = @Id;
            END
            ELSE
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.BoMon WITH (UPDLOCK, HOLDLOCK)
                           WHERE TenBoMon = @Ten AND (@Id IS NULL OR BoMonId <> @Id))
                BEGIN
                    SELECT N'Tên bộ môn đã tồn tại.';
                    RETURN;
                END;
                IF @Id IS NULL
                BEGIN
                    INSERT INTO dbo.BoMon (TenBoMon) VALUES (@Ten);
                    SET @Id = CONVERT(int, SCOPE_IDENTITY());
                END
                ELSE
                    UPDATE dbo.BoMon SET TenBoMon = @Ten WHERE BoMonId = @Id;
            END;
            INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, GhiChu)
            VALUES (N'BoMon', @Id,
                    CASE WHEN @Xoa = 1 THEN N'XoaBoMon' WHEN @TenCu IS NULL THEN N'ThemBoMon' ELSE N'SuaBoMon' END,
                    @NguoiThucHienId, CASE WHEN @Xoa = 1 THEN @TenCu ELSE @Ten END);
            SELECT CAST(NULL AS nvarchar(500));
            """;
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
        command.Parameters.Add("@Ten", SqlDbType.NVarChar, 100).Value = ten;
        command.Parameters.Add("@NguoiThucHienId", SqlDbType.Int).Value = nguoiThucHienId;
        command.Parameters.Add("@Xoa", SqlDbType.Bit).Value = xoa;
        try
        {
            var ketQua = command.ExecuteScalar();
            if (ketQua is DBNull) { transaction.Commit(); return null; }
            transaction.Rollback();
            return ketQua as string ?? "SQL Server chưa trả về kết quả.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Bộ môn đang có dữ liệu tham chiếu.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return "Tên bộ môn đã tồn tại.";
        }
    }
}
