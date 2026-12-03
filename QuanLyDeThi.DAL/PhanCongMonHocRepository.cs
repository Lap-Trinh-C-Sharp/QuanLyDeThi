using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public sealed class PhanCongMonHocRepository(string connectionString)
{
    public DataTable LayMonDuocGiao(int nguoiDungId, string vaiTroMonHoc)
    {
        const string sql = """
            SELECT m.MonHocId, m.MaMon, m.TenMon, m.BoMonId,
                   COALESCE(nganh.TenNganh, bm.TenBoMon) AS TenBoMon
            FROM dbo.PhanCongMonHoc AS p
            JOIN dbo.MonHoc AS m ON m.MonHocId = p.MonHocId
            LEFT JOIN dbo.BoMon AS bm ON bm.BoMonId = m.BoMonId
            OUTER APPLY (
                SELECT STRING_AGG(b.TenBoMon, N', ') AS TenNganh
                FROM dbo.MonHocNganh AS mn JOIN dbo.BoMon AS b ON b.BoMonId=mn.NganhId
                WHERE mn.MonHocId=m.MonHocId
            ) AS nganh
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = p.NguoiDungId
            WHERE p.NguoiDungId = @NguoiDungId AND p.VaiTroMonHoc = @VaiTroMonHoc
              AND p.DangHoatDong = 1 AND tk.BiKhoa = 0 AND tk.VaiTro = @VaiTroMonHoc
            ORDER BY m.MaMon;
            """;
        return Doc(sql, I("@NguoiDungId", nguoiDungId), S("@VaiTroMonHoc", 20, vaiTroMonHoc));
    }

    public bool CoQuyen(int nguoiDungId, string vaiTroMonHoc, int monHocId)
    {
        const string sql = """
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.PhanCongMonHoc AS p
                JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = p.NguoiDungId
                WHERE p.NguoiDungId = @NguoiDungId AND p.MonHocId = @MonHocId
                  AND p.VaiTroMonHoc = @VaiTroMonHoc AND p.DangHoatDong = 1
                  AND tk.BiKhoa = 0 AND tk.VaiTro = @VaiTroMonHoc
            ) THEN 1 ELSE 0 END;
            """;
        return Scalar(sql, I("@NguoiDungId", nguoiDungId), I("@MonHocId", monHocId),
            S("@VaiTroMonHoc", 20, vaiTroMonHoc)) == 1;
    }

    public bool CoQuyenBai(int nguoiDungId, string vaiTroMonHoc, int baiId)
    {
        const string sql = """
            SELECT CASE WHEN EXISTS (
                SELECT 1 FROM dbo.BaiTrongThuVien AS b
                JOIN dbo.PhanCongMonHoc AS p ON p.MonHocId = b.MonHocId
                JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = p.NguoiDungId
                WHERE b.BaiId = @BaiId AND p.NguoiDungId = @NguoiDungId
                  AND p.VaiTroMonHoc = @VaiTroMonHoc AND p.DangHoatDong = 1
                  AND tk.BiKhoa = 0 AND tk.VaiTro = @VaiTroMonHoc
            ) THEN 1 ELSE 0 END;
            """;
        return Scalar(sql, I("@BaiId", baiId), I("@NguoiDungId", nguoiDungId),
            S("@VaiTroMonHoc", 20, vaiTroMonHoc)) == 1;
    }

    public DataTable LayTaiKhoanDuocPhanCong(int? boMonId, string vaiTroTaiKhoan)
    {
        const string sql = """
            SELECT t.TaiKhoanId, t.TenDangNhap, t.HoTen
            FROM dbo.TaiKhoan AS t
            WHERE t.VaiTro = @VaiTro AND t.BiKhoa = 0
            ORDER BY COALESCE(NULLIF(t.HoTen, N''), t.TenDangNhap), t.TenDangNhap;
            """;
        return Doc(sql, I("@BoMonId", boMonId), S("@VaiTro", 20, vaiTroTaiKhoan));
    }

    public DataTable LayMonHocDePhanCong(int? boMonId, int? truongBoMonId)
    {
        const string sql = """
            SELECT m.MonHocId, m.MaMon, m.TenMon,
                   COALESCE(nganh.TenNganh, bm.TenBoMon) AS TenBoMon
            FROM dbo.MonHoc AS m LEFT JOIN dbo.BoMon AS bm ON bm.BoMonId = m.BoMonId
            OUTER APPLY (
                SELECT STRING_AGG(b.TenBoMon, N', ') AS TenNganh
                FROM dbo.MonHocNganh AS mn JOIN dbo.BoMon AS b ON b.BoMonId=mn.NganhId
                WHERE mn.MonHocId=m.MonHocId
            ) AS nganh
            WHERE (@BoMonId IS NULL OR m.BoMonId = @BoMonId)
              AND (@TruongBoMonId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.PhanCongMonHoc AS p
                    WHERE p.NguoiDungId = @TruongBoMonId AND p.MonHocId = m.MonHocId
                      AND p.VaiTroMonHoc = N'TruongBoMon' AND p.DangHoatDong = 1))
            ORDER BY bm.TenBoMon, m.MaMon;
            """;
        return Doc(sql, I("@BoMonId", boMonId), I("@TruongBoMonId", truongBoMonId));
    }

    public DataTable LayPhanCong(int nguoiThucHienId, string vaiTroNguoiThucHien, int? boMonId)
    {
        const string sql = """
            SELECT p.PhanCongId, p.NguoiDungId, p.MonHocId, p.VaiTroMonHoc,
                   p.DangHoatDong, m.MaMon, m.TenMon, COALESCE(nganh.TenNganh, bm.TenBoMon) AS TenBoMon,
                   tk.TenDangNhap, tk.HoTen,
                   nguoi.TenDangNhap AS NguoiPhanCong
            FROM dbo.PhanCongMonHoc AS p
            JOIN dbo.MonHoc AS m ON m.MonHocId = p.MonHocId
            LEFT JOIN dbo.BoMon AS bm ON bm.BoMonId = m.BoMonId
            OUTER APPLY (
                SELECT STRING_AGG(b.TenBoMon, N', ') AS TenNganh
                FROM dbo.MonHocNganh AS mn JOIN dbo.BoMon AS b ON b.BoMonId=mn.NganhId
                WHERE mn.MonHocId=m.MonHocId
            ) AS nganh
            JOIN dbo.TaiKhoan AS tk ON tk.TaiKhoanId = p.NguoiDungId
            JOIN dbo.TaiKhoan AS nguoi ON nguoi.TaiKhoanId = p.NguoiPhanCongId
            WHERE (@VaiTroThucHien = N'QuanTriVien' AND p.VaiTroMonHoc = N'TruongBoMon')
               OR (@VaiTroThucHien = N'TruongBoMon' AND p.VaiTroMonHoc = N'GiaoVien'
                   AND (@BoMonId IS NULL OR m.BoMonId = @BoMonId) AND EXISTS (
                       SELECT 1 FROM dbo.PhanCongMonHoc AS own
                       WHERE own.NguoiDungId = @NguoiThucHienId AND own.MonHocId = p.MonHocId
                         AND own.VaiTroMonHoc = N'TruongBoMon' AND own.DangHoatDong = 1))
            ORDER BY m.MaMon, p.VaiTroMonHoc, tk.TenDangNhap;
            """;
        return Doc(sql, I("@NguoiThucHienId", nguoiThucHienId),
            S("@VaiTroThucHien", 20, vaiTroNguoiThucHien), I("@BoMonId", boMonId));
    }

    public string? CapNhat(int actorId, string actorRole, int targetId, int monHocId, bool dangHoatDong)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @VaiTroDuocGiao nvarchar(20) =
                CASE WHEN @ActorRole = N'QuanTriVien' THEN N'TruongBoMon' ELSE N'GiaoVien' END;
            IF NOT EXISTS (SELECT 1 FROM dbo.MonHoc WHERE MonHocId=@MonHocId)
            BEGIN SELECT N'Môn học không còn tồn tại.'; RETURN; END;

            IF @ActorRole = N'QuanTriVien'
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId=@ActorId AND VaiTro=N'QuanTriVien' AND BiKhoa=0)
                   OR NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId=@TargetId AND VaiTro=N'TruongBoMon' AND BiKhoa=0)
                BEGIN SELECT N'Chỉ quản trị viên mới được giao tài khoản Trưởng bộ môn.'; RETURN; END;
            END
            ELSE IF @ActorRole = N'TruongBoMon'
            BEGIN
                IF NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId=@ActorId AND VaiTro=N'TruongBoMon' AND BiKhoa=0)
                   OR NOT EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc WHERE NguoiDungId=@ActorId AND MonHocId=@MonHocId AND VaiTroMonHoc=N'TruongBoMon' AND DangHoatDong=1)
                   OR NOT EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId=@TargetId AND VaiTro=N'GiaoVien' AND BiKhoa=0)
                BEGIN SELECT N'Bạn chỉ được phân công giáo viên vào môn mình phụ trách.'; RETURN; END;
            END
            ELSE BEGIN SELECT N'Vai trò không được phép phân công.'; RETURN; END;

            IF @DangHoatDong = 1
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc WHERE MonHocId=@MonHocId AND NguoiDungId=@TargetId AND VaiTroMonHoc=@VaiTroDuocGiao AND DangHoatDong=1)
                BEGIN SELECT N'Tài khoản đã được phân công vào môn này.'; RETURN; END;
                IF @VaiTroDuocGiao=N'TruongBoMon' AND EXISTS (SELECT 1 FROM dbo.PhanCongMonHoc WHERE MonHocId=@MonHocId AND VaiTroMonHoc=N'TruongBoMon' AND DangHoatDong=1)
                BEGIN SELECT N'Môn học đã có trưởng bộ môn phụ trách. Hãy thu hồi phân công cũ trước.'; RETURN; END;
                INSERT dbo.PhanCongMonHoc(NguoiDungId, MonHocId, VaiTroMonHoc, NguoiPhanCongId, DangHoatDong)
                VALUES(@TargetId,@MonHocId,@VaiTroDuocGiao,@ActorId,1);
            END
            ELSE
            BEGIN
                UPDATE dbo.PhanCongMonHoc
                   SET DangHoatDong=0, NguoiPhanCongId=@ActorId, NgayPhanCong=SYSUTCDATETIME()
                 WHERE NguoiDungId=@TargetId AND MonHocId=@MonHocId
                   AND VaiTroMonHoc=@VaiTroDuocGiao AND DangHoatDong=1;
                IF @@ROWCOUNT=0 BEGIN SELECT N'Không tìm thấy phân công đang hoạt động.'; RETURN; END;
            END;
            SELECT CAST(NULL AS nvarchar(250));
            """;
        try
        {
            var value = ExecuteScalar(sql, I("@ActorId", actorId), S("@ActorRole", 20, actorRole),
                I("@TargetId", targetId), I("@MonHocId", monHocId), B("@DangHoatDong", dangHoatDong));
            return value is DBNull ? null : value as string ?? "Không cập nhật được phân công.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return "Phân công bị trùng hoặc môn học đã có trưởng bộ môn khác.";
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

    private object? ExecuteScalar(string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        connection.Open();
        return command.ExecuteScalar();
    }

    private int Scalar(string sql, params SqlParameter[] parameters)
        => Convert.ToInt32(ExecuteScalar(sql, parameters));

    private static SqlParameter I(string name, int? value) => new(name, SqlDbType.Int) { Value = (object?)value ?? DBNull.Value };
    private static SqlParameter S(string name, int size, string value) => new(name, SqlDbType.NVarChar, size) { Value = value };
    private static SqlParameter B(string name, bool value) => new(name, SqlDbType.Bit) { Value = value };
}
