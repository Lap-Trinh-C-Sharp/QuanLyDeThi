using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class MonHocRepository(string connectionString)
{
    public DataTable LayDanhSach(string? tuKhoa = null, int? boMonId = null)
    {
        const string sql = """
            SELECT m.MonHocId, m.MaMon, m.TenMon, m.SoTinChi, m.BoMonId, b.TenBoMon
            FROM dbo.MonHoc AS m
            INNER JOIN dbo.BoMon AS b ON b.BoMonId = m.BoMonId
            WHERE (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND (
                  @TuKhoa = N''
                  OR CHARINDEX(@TuKhoa, m.MaMon) > 0
                  OR CHARINDEX(@TuKhoa, m.TenMon) > 0
              )
            ORDER BY m.MaMon
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);

        command.Parameters.Add("@TuKhoa", SqlDbType.NVarChar, 4000).Value =
            tuKhoa ?? "";
        command.Parameters.Add("@BoMonId", SqlDbType.Int).Value =
            (object?)boMonId ?? DBNull.Value;

        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);
        return bang;
    }

    public DataTable LayBoMon()
    {
        const string sql = """
            SELECT BoMonId, TenBoMon
            FROM dbo.BoMon
            ORDER BY TenBoMon
            """;

        using var connection = new SqlConnection(connectionString);
        using var adapter = new SqlDataAdapter(sql, connection);

        var bang = new DataTable();
        adapter.Fill(bang);
        return bang;
    }

    public DataRow? TimTheoId(int id, int boMonId)
    {
        const string sql = """
            SELECT MaMon, TenMon, SoTinChi, BoMonId
            FROM dbo.MonHoc
            WHERE MonHocId = @Id AND BoMonId = @BoMonId
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@BoMonId", SqlDbType.Int).Value = boMonId;

        using var adapter = new SqlDataAdapter(command);

        var bang = new DataTable();
        adapter.Fill(bang);
        return bang.Rows.Count == 0 ? null : bang.Rows[0];
    }

    public string? Them(string maMon, string tenMon, int soTinChi, int boMonId)
        => Luu(null, maMon, tenMon, soTinChi, boMonId);

    public string? Sua(int id, string maMon, string tenMon, int soTinChi, int boMonId)
        => Luu(id, maMon, tenMon, soTinChi, boMonId);

    private string? Luu(int? id, string maMon, string tenMon, int soTinChi, int boMonId)
    {
        const string sqlThem = """
            INSERT INTO dbo.MonHoc (MaMon, TenMon, SoTinChi, BoMonId)
            VALUES (@MaMon, @TenMon, @SoTinChi, @BoMonId);
            SELECT @@ROWCOUNT;
            """;

        const string sqlSua = """
            UPDATE dbo.MonHoc
            SET MaMon = @MaMon,
                TenMon = @TenMon,
                SoTinChi = @SoTinChi
            WHERE MonHocId = @Id AND BoMonId = @BoMonId;
            SELECT @@ROWCOUNT;
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(id.HasValue ? sqlSua : sqlThem, connection);

        command.Parameters.Add("@MaMon", SqlDbType.NVarChar, 20).Value = maMon;
        command.Parameters.Add("@TenMon", SqlDbType.NVarChar, 150).Value = tenMon;
        command.Parameters.Add("@SoTinChi", SqlDbType.Int).Value = soTinChi;
        command.Parameters.Add("@BoMonId", SqlDbType.Int).Value = boMonId;

        if (id.HasValue)
            command.Parameters.Add("@Id", SqlDbType.Int).Value = id.Value;

        connection.Open();

        try
        {
            return command.ExecuteScalar() is int soDong && soDong == 1
                ? null
                : "Không lưu được môn học. Hãy kiểm tra lại danh sách.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return "Mã môn đã tồn tại.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Bộ môn không hợp lệ. Hãy chọn lại.";
        }
    }

    public string? Xoa(int id, int boMonId)
    {
        const string sql = """
            DELETE FROM dbo.MonHoc
            WHERE MonHocId = @Id AND BoMonId = @BoMonId;
            SELECT @@ROWCOUNT;
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        command.Parameters.Add("@BoMonId", SqlDbType.Int).Value = boMonId;

        connection.Open();

        try
        {
            return command.ExecuteScalar() is int soDong && soDong == 1
                ? null
                : "Không tìm thấy môn học để xóa.";
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return "Môn học đang được sử dụng nên không thể xóa.";
        }
    }
}
