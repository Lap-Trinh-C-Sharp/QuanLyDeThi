using System.Data;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class MonHocRepository(string connectionString)
{
    public DataTable LayDanhSach(string? tuKhoa = null, int? boMonId = null)
    {
        const string sql = """
            SELECT m.MonHocId, m.MaMon, m.TenMon, m.SoTinChi, m.BoMonId,
                   COALESCE(nganh.TenNganh, b.TenBoMon) AS TenBoMon
            FROM dbo.MonHoc AS m
            LEFT JOIN dbo.BoMon AS b ON b.BoMonId = m.BoMonId
            OUTER APPLY (
                SELECT STRING_AGG(bm.TenBoMon, N', ') AS TenNganh
                FROM dbo.MonHocNganh AS mn
                JOIN dbo.BoMon AS bm ON bm.BoMonId = mn.NganhId
                WHERE mn.MonHocId = m.MonHocId
            ) AS nganh
            WHERE (@BoMonId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.MonHocNganh AS f
                    WHERE f.MonHocId = m.MonHocId AND f.NganhId = @BoMonId)
                  OR (NOT EXISTS (SELECT 1 FROM dbo.MonHocNganh AS f WHERE f.MonHocId = m.MonHocId)
                      AND m.BoMonId = @BoMonId))
              AND (@TuKhoa = N'' OR CHARINDEX(@TuKhoa, m.MaMon) > 0 OR CHARINDEX(@TuKhoa, m.TenMon) > 0)
            ORDER BY m.MaMon;
            """;
        return Doc(sql, VanBan("@TuKhoa", 4000, tuKhoa ?? ""), SoNguyen("@BoMonId", boMonId));
    }

    public DataTable LayBoMon()
    {
        const string sql = "SELECT BoMonId, TenBoMon FROM dbo.BoMon ORDER BY TenBoMon;";
        return Doc(sql);
    }

    public IReadOnlyList<int> LayNganhIds(int monHocId)
    {
        const string sql = "SELECT NganhId FROM dbo.MonHocNganh WHERE MonHocId=@Id ORDER BY NganhId;";
        return Doc(sql, SoNguyen("@Id", monHocId)).Rows.Cast<DataRow>()
            .Select(row => (int)row["NganhId"]).ToArray();
    }

    public DataRow? TimTheoId(int id, int? boMonId = null)
    {
        const string sql = """
            SELECT m.MaMon, m.TenMon, m.SoTinChi, m.BoMonId,
                   COALESCE(nganh.TenNganh, b.TenBoMon) AS TenBoMon
            FROM dbo.MonHoc AS m
            LEFT JOIN dbo.BoMon AS b ON b.BoMonId=m.BoMonId
            OUTER APPLY (
                SELECT STRING_AGG(bm.TenBoMon, N', ') AS TenNganh
                FROM dbo.MonHocNganh AS mn JOIN dbo.BoMon AS bm ON bm.BoMonId=mn.NganhId
                WHERE mn.MonHocId=m.MonHocId
            ) AS nganh
            WHERE m.MonHocId=@Id AND (@BoMonId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.MonHocNganh AS f
                    WHERE f.MonHocId = m.MonHocId AND f.NganhId = @BoMonId)
                  OR (NOT EXISTS (SELECT 1 FROM dbo.MonHocNganh AS f WHERE f.MonHocId = m.MonHocId)
                      AND m.BoMonId = @BoMonId));
            """;
        var table = Doc(sql, SoNguyen("@Id", id), SoNguyen("@BoMonId", boMonId));
        return table.Rows.Count == 1 ? table.Rows[0] : null;
    }

    public string? Them(string maMon, string tenMon, int soTinChi, IReadOnlyCollection<int> nganhIds)
        => Luu(null, maMon, tenMon, soTinChi, nganhIds);

    public string? Sua(int id, string maMon, string tenMon, int soTinChi, IReadOnlyCollection<int> nganhIds)
        => Luu(id, maMon, tenMon, soTinChi, nganhIds);

    private string? Luu(int? id, string maMon, string tenMon, int soTinChi,
        IReadOnlyCollection<int> nganhIds)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @Nganhs TABLE (NganhId int NOT NULL PRIMARY KEY);
            INSERT INTO @Nganhs (NganhId)
            SELECT x.n.value('.', 'int')
            FROM @NganhXml.nodes('/Nganhs/Nganh') AS x(n);

            IF NOT EXISTS (SELECT 1 FROM @Nganhs)
            BEGIN SELECT N'Hãy chọn ít nhất một ngành áp dụng môn học này.'; RETURN; END;
            IF EXISTS (SELECT 1 FROM @Nganhs AS n WHERE NOT EXISTS
                       (SELECT 1 FROM dbo.BoMon AS b WHERE b.BoMonId=n.NganhId))
            BEGIN SELECT N'Có ngành không còn tồn tại. Hãy tải lại biểu mẫu.'; RETURN; END;
            IF NOT EXISTS (SELECT 1 FROM @Nganhs WHERE NganhId=@BoMonId)
            BEGIN SELECT N'Danh sách ngành không hợp lệ. Hãy chọn lại.'; RETURN; END;
            IF @Id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.MonHoc WHERE MonHocId=@Id)
            BEGIN SELECT N'Môn học không còn tồn tại.'; RETURN; END;

            IF @Id IS NULL
            BEGIN
                INSERT INTO dbo.MonHoc (MaMon, TenMon, SoTinChi, BoMonId)
                VALUES (@MaMon, @TenMon, @SoTinChi, @BoMonId);
                SET @Id=CONVERT(int, SCOPE_IDENTITY());
            END
            ELSE
                UPDATE dbo.MonHoc SET MaMon=@MaMon, TenMon=@TenMon, SoTinChi=@SoTinChi, BoMonId=@BoMonId
                WHERE MonHocId=@Id;

            DELETE FROM dbo.MonHocNganh WHERE MonHocId=@Id;
            INSERT INTO dbo.MonHocNganh (MonHocId, NganhId)
            SELECT @Id, NganhId FROM @Nganhs;
            SELECT CAST(NULL AS nvarchar(500));
            """;

        var xml = new XElement("Nganhs", nganhIds.Distinct().Select(value => new XElement("Nganh", value)));
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = (object?)id ?? DBNull.Value;
        command.Parameters.Add("@MaMon", SqlDbType.NVarChar, 20).Value = maMon;
        command.Parameters.Add("@TenMon", SqlDbType.NVarChar, 150).Value = tenMon;
        command.Parameters.Add("@SoTinChi", SqlDbType.Int).Value = soTinChi;
        command.Parameters.Add("@BoMonId", SqlDbType.Int).Value = nganhIds.First();
        command.Parameters.Add("@NganhXml", SqlDbType.Xml).Value = xml.ToString(SaveOptions.DisableFormatting);
        try
        {
            var result = command.ExecuteScalar();
            if (result is DBNull)
            {
                transaction.Commit();
                return null;
            }
            transaction.Rollback();
            return result as string ?? "Không lưu được môn học.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            transaction.Rollback();
            return "Mã môn đã tồn tại.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            transaction.Rollback();
            return "Ngành hoặc môn học đang được tham chiếu. Hãy tải lại danh sách.";
        }
    }

    public string? Xoa(int id)
    {
        const string sql = "DELETE FROM dbo.MonHoc WHERE MonHocId=@Id; SELECT @@ROWCOUNT;";
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        connection.Open();
        try
        {
            return command.ExecuteScalar() is int count && count == 1
                ? null : "Không tìm thấy môn học để xóa.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Môn học đang được sử dụng nên không thể xóa.";
        }
    }

    private DataTable Doc(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    private static SqlParameter SoNguyen(string name, int? value)
        => new(name, SqlDbType.Int) { Value = (object?)value ?? DBNull.Value };
    private static SqlParameter VanBan(string name, int size, string value)
        => new(name, SqlDbType.NVarChar, size) { Value = value };
}
