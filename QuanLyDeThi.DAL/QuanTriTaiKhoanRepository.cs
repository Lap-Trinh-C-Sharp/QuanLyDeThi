using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class QuanTriTaiKhoanRepository(string connectionString)
{
    public void KiemTraCauTruc()
    {
        const string sql = """
            SELECT CASE WHEN COL_LENGTH(N'dbo.TaiKhoan', N'ThuHoiPhienLuc') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'HoTen') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'Email') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'CanDatMatKhau') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'MatKhauTamDen') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'LanGuiMatKhauTam') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'MaDatLaiHash') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'MaDatLaiDen') IS NOT NULL
                         AND COL_LENGTH(N'dbo.TaiKhoan', N'LanGuiDatLai') IS NOT NULL
                         AND COL_LENGTH(N'dbo.HistoryLog', N'BoMonId') IS NOT NULL
                         AND COL_LENGTH(N'dbo.HistoryLog', N'NguoiSoHuuId') IS NOT NULL
                         AND COLUMNPROPERTY(OBJECT_ID(N'dbo.TaiKhoan'), N'BoMonId', 'AllowsNull') = 1
                         AND EXISTS (SELECT 1 FROM sys.check_constraints
                                     WHERE object_id = OBJECT_ID(N'dbo.CK_TaiKhoan_PhamViVaiTro', N'C')
                                       AND is_disabled = 0 AND is_not_trusted = 0)
                         AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.TaiKhoan')
                                       AND name = N'UX_TaiKhoan_QuanTriGoc' AND is_unique = 1 AND is_disabled = 0)
                        THEN 1 ELSE 0 END;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        connection.Open();
        if (command.ExecuteScalar() is not int ketQua || ketQua != 1)
            throw new InvalidOperationException("Hãy cài bản Kích hoạt tài khoản qua email, chạy 04_QuenMatKhau.sql trên đúng database QuanLyDeThiMoi.");
    }

    public DataTable LayDanhSach(string? tuKhoa, string? vaiTro, int? boMonId, bool? biKhoa)
    {
        const string sql = """
            SELECT t.TaiKhoanId, t.TenDangNhap, t.HoTen, t.Email, t.VaiTro, t.BoMonId, b.TenBoMon,
                   t.BiKhoa, t.CanDatMatKhau
            FROM dbo.TaiKhoan AS t
            LEFT JOIN dbo.BoMon AS b ON b.BoMonId = t.BoMonId
            WHERE (@TuKhoa = N'' OR t.TenDangNhap LIKE @Mau)
              AND (@VaiTro = N'' OR t.VaiTro = @VaiTro)
              AND (@BoMonId IS NULL OR t.BoMonId = @BoMonId)
              AND (@BiKhoa IS NULL OR t.BiKhoa = @BiKhoa)
            ORDER BY t.TenDangNhap;
            """;
        var tu = tuKhoa?.Trim() ?? "";
        var mau = "%" + tu.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return Doc(sql, VanBan("@TuKhoa", 50, tu), VanBan("@Mau", 210, mau),
            VanBan("@VaiTro", 20, vaiTro ?? ""), SoNguyen("@BoMonId", boMonId),
            new SqlParameter("@BiKhoa", SqlDbType.Bit) { Value = (object?)biKhoa ?? DBNull.Value });
    }

    public DataRow? TimTheoId(int id)
    {
        const string sql = """
            SELECT TaiKhoanId, TenDangNhap, HoTen, Email, VaiTro, BoMonId, BiKhoa, ThuHoiPhienLuc, CanDatMatKhau
            FROM dbo.TaiKhoan WHERE TaiKhoanId = @Id;
            """;
        var bang = Doc(sql, SoNguyen("@Id", id));
        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    public string? Luu(int? id, string ten, string? hash, string vaiTro, int? boMonId,
        int nguoiThucHienId, string? hoTen, string? email)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            IF NOT EXISTS (
                SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                WHERE TaiKhoanId = @NguoiThucHienId AND VaiTro = N'QuanTriVien' AND BiKhoa = 0
            )
            BEGIN
                SELECT N'Tài khoản thực hiện không còn quyền quản trị.';
                RETURN;
            END;
            IF @VaiTro IS NULL OR @VaiTro NOT IN (N'GiaoVien', N'TruongBoMon', N'KhaoThi')
            BEGIN
                SELECT N'Không thể cấp vai trò Quản trị viên tại đây.';
                RETURN;
            END;
            IF (@VaiTro <> N'KhaoThi' AND @BoMonId IS NULL)
                OR (@BoMonId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.BoMon WHERE BoMonId = @BoMonId))
            BEGIN
                SELECT N'Ngành không còn tồn tại.';
                RETURN;
            END;

            IF @Email IS NOT NULL
                AND NOT EXISTS (
                    SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                    WHERE TaiKhoanId = @Id AND Email COLLATE Latin1_General_100_CI_AS = @Email
                )
                AND EXISTS (
                    SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                    WHERE (@Id IS NULL OR TaiKhoanId <> @Id)
                      AND (Email COLLATE Latin1_General_100_CI_AS = @Email
                           OR TenDangNhap = LOWER(@Email))
                )
            BEGIN
                SELECT N'Email này đã được dùng cho tài khoản khác.';
                RETURN;
            END;

            DECLARE @TenCu nvarchar(50), @VaiTroCu nvarchar(20), @BoMonCu int, @EmailCu nvarchar(254);
            IF @Id IS NOT NULL
            BEGIN
                SELECT @TenCu = TenDangNhap, @VaiTroCu = VaiTro, @BoMonCu = BoMonId, @EmailCu = Email
                FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE TaiKhoanId = @Id;
                IF @TenCu IS NULL
                BEGIN
                    SELECT N'Tài khoản không còn tồn tại.';
                    RETURN;
                END;
                IF @VaiTroCu = N'QuanTriVien'
                BEGIN
                    SELECT N'Tài khoản quản trị gốc được bảo vệ và không thể sửa tại đây.';
                    RETURN;
                END;
                IF @Email IS NULL AND EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TaiKhoanId = @Id AND CanDatMatKhau = 1)
                BEGIN
                    SELECT N'Tài khoản chờ kích hoạt cần có email.';
                    RETURN;
                END;
                DECLARE @DoiEmail bit = CASE WHEN ISNULL(@EmailCu, N'') COLLATE Latin1_General_100_BIN2
                                                <> ISNULL(@Email, N'') COLLATE Latin1_General_100_BIN2
                                            THEN 1 ELSE 0 END;
                UPDATE dbo.TaiKhoan
                SET VaiTro = @VaiTro, BoMonId = @BoMonId, HoTen = @HoTen, Email = @Email,
                    MatKhauTamDen = CASE WHEN CanDatMatKhau = 1 AND @DoiEmail = 1
                            THEN NULL ELSE MatKhauTamDen END,
                    LanGuiMatKhauTam = CASE WHEN CanDatMatKhau = 1 AND @DoiEmail = 1
                            THEN NULL ELSE LanGuiMatKhauTam END,
                    MaDatLaiHash = CASE WHEN @DoiEmail = 1 THEN NULL ELSE MaDatLaiHash END,
                    MaDatLaiDen = CASE WHEN @DoiEmail = 1 THEN NULL ELSE MaDatLaiDen END,
                    LanGuiDatLai = CASE WHEN @DoiEmail = 1 THEN NULL ELSE LanGuiDatLai END,
                    ThuHoiPhienLuc = CASE WHEN @VaiTroCu <> @VaiTro
                                              OR ISNULL(@BoMonCu, 0) <> ISNULL(@BoMonId, 0)
                                         THEN @LucCapNhat ELSE ThuHoiPhienLuc END
                WHERE TaiKhoanId = @Id;
                SET @Ten = @TenCu;
            END
            ELSE
            BEGIN
                IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE TenDangNhap = @Ten)
                BEGIN
                    SELECT N'Tên đăng nhập đã tồn tại.';
                    RETURN;
                END;
                IF EXISTS (
                    SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                    WHERE Email COLLATE Latin1_General_100_CI_AS = @Ten
                )
                BEGIN
                    SELECT N'Tên đăng nhập trùng với email của tài khoản khác.';
                    RETURN;
                END;
                INSERT INTO dbo.TaiKhoan (TenDangNhap, HoTen, Email, MatKhauHash, VaiTro, BoMonId, BiKhoa, CanDatMatKhau)
                VALUES (@Ten, @HoTen, @Email, @Hash, @VaiTro, @BoMonId, 0, 1);
                SET @Id = CONVERT(int, SCOPE_IDENTITY());
            END;
            INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, GhiChu)
            VALUES (N'TaiKhoan', @Id, CASE WHEN @TenCu IS NULL THEN N'ThemTaiKhoan' ELSE N'SuaTaiKhoan' END,
                    @NguoiThucHienId, CONCAT(@Ten, N' / ', @VaiTro, N' / ',
                        CASE WHEN @BoMonId IS NULL THEN N'Toàn hệ thống'
                             ELSE CONCAT(N'Ngành ', @BoMonId) END));
            SELECT CAST(NULL AS nvarchar(500));
            """;
        return ThucHien(sql, SoNguyen("@Id", id), VanBan("@Ten", 50, ten),
            VanBan("@Hash", 256, hash), VanBan("@VaiTro", 20, vaiTro),
            VanBan("@HoTen", 150, hoTen), VanBan("@Email", 254, email),
            SoNguyen("@BoMonId", boMonId),
            SoNguyen("@NguoiThucHienId", nguoiThucHienId),
            new SqlParameter("@LucCapNhat", SqlDbType.DateTime2) { Scale = 7, Value = DateTime.UtcNow });
    }

    public string? DatKhoa(int id, bool biKhoa, int nguoiThucHienId)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            IF NOT EXISTS (
                SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                WHERE TaiKhoanId = @NguoiThucHienId AND VaiTro = N'QuanTriVien' AND BiKhoa = 0
            )
            BEGIN
                SELECT N'Tài khoản thực hiện không còn quyền quản trị.';
                RETURN;
            END;
            DECLARE @VaiTro nvarchar(20), @Ten nvarchar(50), @KhoaCu bit;
            SELECT @VaiTro = VaiTro, @Ten = TenDangNhap, @KhoaCu = BiKhoa
            FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE TaiKhoanId = @Id;
            IF @Ten IS NULL
            BEGIN
                SELECT N'Tài khoản không còn tồn tại.';
                RETURN;
            END;
            IF @VaiTro = N'QuanTriVien'
            BEGIN
                SELECT N'Tài khoản quản trị gốc được bảo vệ và không thể khóa hoặc mở khóa tại đây.';
                RETURN;
            END;
            IF @KhoaCu <> @BiKhoa
            BEGIN
                UPDATE dbo.TaiKhoan SET BiKhoa = @BiKhoa, ThuHoiPhienLuc = @LucCapNhat,
                    MatKhauTamDen = CASE WHEN @BiKhoa = 1 THEN NULL ELSE MatKhauTamDen END,
                    MaDatLaiHash = CASE WHEN @BiKhoa = 1 THEN NULL ELSE MaDatLaiHash END,
                    MaDatLaiDen = CASE WHEN @BiKhoa = 1 THEN NULL ELSE MaDatLaiDen END
                WHERE TaiKhoanId = @Id;
                INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, GhiChu)
                VALUES (N'TaiKhoan', @Id, CASE WHEN @BiKhoa = 1 THEN N'KhoaTaiKhoan' ELSE N'MoKhoaTaiKhoan' END,
                        @NguoiThucHienId, @Ten);
            END;
            SELECT CAST(NULL AS nvarchar(500));
            """;
        return ThucHien(sql, SoNguyen("@Id", id),
            new SqlParameter("@BiKhoa", SqlDbType.Bit) { Value = biKhoa },
            SoNguyen("@NguoiThucHienId", nguoiThucHienId),
            new SqlParameter("@LucCapNhat", SqlDbType.DateTime2) { Scale = 7, Value = DateTime.UtcNow });
    }

    public string? KhoiPhucQuanTriGoc(string tenDangNhap, string hash)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @QuanTriId int;
            SELECT @QuanTriId = TaiKhoanId
            FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
            WHERE VaiTro = N'QuanTriVien' AND TenDangNhap = @Ten AND BiKhoa = 0;
            IF @QuanTriId IS NULL
            BEGIN
                SELECT N'Tên đăng nhập không khớp với tài khoản quản trị gốc.';
                RETURN;
            END;
            UPDATE dbo.TaiKhoan
            SET MatKhauHash = @Hash, ThuHoiPhienLuc = SYSUTCDATETIME()
            WHERE TaiKhoanId = @QuanTriId;
            INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, GhiChu)
            VALUES (N'TaiKhoan', @QuanTriId, N'SuaTaiKhoan', @QuanTriId,
                    N'Khôi phục mật khẩu quản trị gốc từ terminal trên máy chủ.');
            SELECT CAST(NULL AS nvarchar(500));
            """;
        return ThucHien(sql, VanBan("@Ten", 50, tenDangNhap), VanBan("@Hash", 256, hash));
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

    private string? ThucHien(string sql, params SqlParameter[] thamSo)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(thamSo);
        try
        {
            var ketQua = command.ExecuteScalar();
            if (ketQua is DBNull)
            {
                transaction.Commit();
                return null;
            }
            transaction.Rollback();
            return ketQua as string ?? "SQL Server chưa trả về kết quả.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 547)
        {
            return "Tên đăng nhập hoặc dữ liệu bộ môn đã thay đổi. Hãy kiểm tra lại.";
        }
    }

    private static SqlParameter SoNguyen(string ten, int? giaTri)
        => new(ten, SqlDbType.Int) { Value = (object?)giaTri ?? DBNull.Value };
    private static SqlParameter VanBan(string ten, int doDai, string? giaTri)
        => new(ten, SqlDbType.NVarChar, doDai) { Value = (object?)giaTri ?? DBNull.Value };
}
