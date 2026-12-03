using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public sealed class BoMonPhuTrachRepository(string connectionString)
{
    public DataTable LayDanhSach(int? nganhId = null, string? tuKhoa = null)
    {
        const string sql = """
            SELECT p.BoMonPhuTrachId, p.NganhId, n.TenBoMon AS TenNganh, p.TenBoMon
            FROM dbo.BoMonPhuTrach AS p
            JOIN dbo.BoMon AS n ON n.BoMonId = p.NganhId
            WHERE (@NganhId IS NULL OR p.NganhId = @NganhId)
              AND (@TuKhoa = N'' OR p.TenBoMon LIKE @Mau OR n.TenBoMon LIKE @Mau)
            ORDER BY n.TenBoMon, p.TenBoMon;
            """;
        var tu = tuKhoa?.Trim() ?? "";
        var mau = "%" + tu.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return Doc(sql, SoNguyen("@NganhId", nganhId), Chuoi("@TuKhoa", 100, tu), Chuoi("@Mau", 210, mau));
    }

    public DataRow? TimTheoId(int id)
    {
        const string sql = """
            SELECT p.BoMonPhuTrachId, p.NganhId, n.TenBoMon AS TenNganh, p.TenBoMon
            FROM dbo.BoMonPhuTrach AS p JOIN dbo.BoMon AS n ON n.BoMonId = p.NganhId
            WHERE p.BoMonPhuTrachId = @Id;
            """;
        var table = Doc(sql, SoNguyen("@Id", id));
        return table.Rows.Count == 1 ? table.Rows[0] : null;
    }

    public string? Luu(int? id, int nganhId, string ten, int actorId)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId=@ActorId AND VaiTro=N'QuanTriVien' AND BiKhoa=0)
            BEGIN SELECT N'Tài khoản thực hiện không còn quyền quản trị.'; RETURN; END;
            IF NOT EXISTS (SELECT 1 FROM dbo.BoMon WHERE BoMonId=@NganhId)
            BEGIN SELECT N'Ngành đã chọn không còn tồn tại.'; RETURN; END;
            DECLARE @NganhCu int, @TenCu nvarchar(100);
            IF @Id IS NOT NULL
            BEGIN
                SELECT @NganhCu=NganhId, @TenCu=TenBoMon FROM dbo.BoMonPhuTrach WITH (UPDLOCK,HOLDLOCK) WHERE BoMonPhuTrachId=@Id;
                IF @TenCu IS NULL BEGIN SELECT N'Bộ môn phụ trách không còn tồn tại.'; RETURN; END;
                IF @NganhCu<>@NganhId AND EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE BoMonPhuTrachId=@Id)
                BEGIN SELECT N'Không thể chuyển ngành khi bộ môn đang được gắn với tài khoản.'; RETURN; END;
            END;
            IF EXISTS (SELECT 1 FROM dbo.BoMonPhuTrach WITH (UPDLOCK,HOLDLOCK)
                       WHERE NganhId=@NganhId AND TenBoMon=@Ten AND (@Id IS NULL OR BoMonPhuTrachId<>@Id))
            BEGIN SELECT N'Tên bộ môn phụ trách đã tồn tại trong ngành này.'; RETURN; END;
            IF @Id IS NULL
            BEGIN
                INSERT dbo.BoMonPhuTrach(NganhId,TenBoMon) VALUES(@NganhId,@Ten);
                SET @Id=CONVERT(int,SCOPE_IDENTITY());
            END
            ELSE UPDATE dbo.BoMonPhuTrach SET NganhId=@NganhId, TenBoMon=@Ten WHERE BoMonPhuTrachId=@Id;
            INSERT dbo.HistoryLog(LoaiDoiTuong,DoiTuongId,HanhDong,NguoiThucHienId,GhiChu)
            VALUES(N'BoMonPhuTrach',@Id,CASE WHEN @TenCu IS NULL THEN N'ThemBoMonPhuTrach' ELSE N'SuaBoMonPhuTrach' END,@ActorId,CONCAT(N'Ngành ',@NganhId,N' / ',@Ten));
            SELECT CAST(NULL AS nvarchar(500));
            """;
        return ThucHien(sql, SoNguyen("@Id", id), SoNguyen("@NganhId", nganhId), Chuoi("@Ten", 100, ten), SoNguyen("@ActorId", actorId));
    }

    public string? Xoa(int id, int actorId)
    {
        const string sql = """
            SET NOCOUNT ON; SET XACT_ABORT ON;
            IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId=@ActorId AND VaiTro=N'QuanTriVien' AND BiKhoa=0)
            BEGIN SELECT N'Tài khoản thực hiện không còn quyền quản trị.'; RETURN; END;
            DECLARE @Ten nvarchar(100), @NganhId int;
            SELECT @Ten=TenBoMon,@NganhId=NganhId FROM dbo.BoMonPhuTrach WITH (UPDLOCK,HOLDLOCK) WHERE BoMonPhuTrachId=@Id;
            IF @Ten IS NULL BEGIN SELECT N'Bộ môn phụ trách không còn tồn tại.'; RETURN; END;
            IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE BoMonPhuTrachId=@Id)
            BEGIN SELECT N'Bộ môn phụ trách đang được gán cho tài khoản.'; RETURN; END;
            DELETE dbo.BoMonPhuTrach WHERE BoMonPhuTrachId=@Id;
            INSERT dbo.HistoryLog(LoaiDoiTuong,DoiTuongId,HanhDong,NguoiThucHienId,GhiChu)
            VALUES(N'BoMonPhuTrach',@Id,N'XoaBoMonPhuTrach',@ActorId,CONCAT(N'Ngành ',@NganhId,N' / ',@Ten));
            SELECT CAST(NULL AS nvarchar(500));
            """;
        return ThucHien(sql, SoNguyen("@Id", id), SoNguyen("@ActorId", actorId));
    }

    private DataTable Doc(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable(); adapter.Fill(table); return table;
    }

    private string? ThucHien(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(connectionString); connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction); command.Parameters.AddRange(parameters);
        try
        {
            var result = command.ExecuteScalar();
            if (result is null or DBNull) { transaction.Commit(); return null; }
            transaction.Rollback(); return result as string ?? "SQL Server chưa trả về kết quả.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { transaction.Rollback(); return "Tên bộ môn phụ trách đã tồn tại trong ngành này."; }
        catch (SqlException ex) when (ex.Number == 547) { transaction.Rollback(); return "Dữ liệu đang được tham chiếu; không thể xóa hoặc chuyển bộ môn phụ trách."; }
    }

    private static SqlParameter SoNguyen(string name, int? value) => new(name, SqlDbType.Int) { Value = (object?)value ?? DBNull.Value };
    private static SqlParameter Chuoi(string name, int size, string? value) => new(name, SqlDbType.NVarChar, size) { Value = (object?)value ?? DBNull.Value };
}
