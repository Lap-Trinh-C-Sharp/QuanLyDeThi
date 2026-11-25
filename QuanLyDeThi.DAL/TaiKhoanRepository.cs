using System.Data;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class TaiKhoanRepository(string connectionString)
{
    public DataRow? TimTheoTen(string tenDangNhap)
    {
        const string sql = """
            SELECT TaiKhoanId, TenDangNhap, MatKhauHash, VaiTro, BoMonId, BiKhoa, CanDatMatKhau, MatKhauTamDen, ThuHoiPhienLuc
            FROM dbo.TaiKhoan
            WHERE TenDangNhap = @TenDangNhap;
            """;

        return DocMotDong(sql, new SqlParameter("@TenDangNhap", SqlDbType.NVarChar, 50) { Value = tenDangNhap });
    }

    public DataRow? TimTheoEmail(string email)
    {
        const string sql = """
            SELECT TOP (2) TaiKhoanId, TenDangNhap, MatKhauHash, VaiTro, BoMonId, BiKhoa,
                CanDatMatKhau, MatKhauTamDen, ThuHoiPhienLuc
            FROM dbo.TaiKhoan
            WHERE Email COLLATE Latin1_General_100_CI_AS = @Email;
            """;

        return DocMotDong(sql, new SqlParameter("@Email", SqlDbType.NVarChar, 254) { Value = email });
    }

    public DataRow? CapMatKhauTam(string ten, string hash, bool guiLai)
    {
        const string sql = """
            SET NOCOUNT ON;
            DECLARE @LucGui datetime2(7) = SYSUTCDATETIME();
            DECLARE @DaCap TABLE (TaiKhoanId int, TenDangNhap nvarchar(50), Email nvarchar(254), MatKhauTamDen datetime2(7));
            UPDATE dbo.TaiKhoan
            SET MatKhauHash = @Hash, LanGuiMatKhauTam = @LucGui,
                MatKhauTamDen = DATEADD(minute, 15, @LucGui)
            OUTPUT inserted.TaiKhoanId, inserted.TenDangNhap, inserted.Email, inserted.MatKhauTamDen INTO @DaCap
            WHERE TenDangNhap = @Ten AND CanDatMatKhau = 1 AND BiKhoa = 0
              AND VaiTro IN (N'GiaoVien', N'TruongBoMon', N'KhaoThi')
              AND NULLIF(LTRIM(RTRIM(Email)), N'') IS NOT NULL
              AND (@GuiLai = 1 OR MatKhauTamDen IS NULL OR MatKhauTamDen <= @LucGui)
              AND (LanGuiMatKhauTam IS NULL OR LanGuiMatKhauTam <= DATEADD(minute, -2, @LucGui));
            SELECT TaiKhoanId, TenDangNhap, Email, MatKhauTamDen FROM @DaCap;
            """;
        return DocMotDong(sql, TenTaiKhoan(ten), Hash(hash),
            new SqlParameter("@GuiLai", SqlDbType.Bit) { Value = guiLai });
    }

    public void HuyMatKhauTam(int id, DateTime hetHan)
    {
        const string sql = """
            UPDATE dbo.TaiKhoan SET MatKhauTamDen = NULL
            WHERE TaiKhoanId = @Id AND CanDatMatKhau = 1 AND MatKhauTamDen = @HetHan;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(new[] { MaTaiKhoan(id), PhienTam(hetHan) });
        connection.Open();
        command.ExecuteNonQuery();
    }

    public DataRow? TimMatKhauTam(int id, DateTime hetHan)
    {
        const string sql = """
            SELECT TenDangNhap, MatKhauHash FROM dbo.TaiKhoan
            WHERE TaiKhoanId = @Id AND CanDatMatKhau = 1 AND BiKhoa = 0
              AND MatKhauTamDen = @HetHan AND MatKhauTamDen > SYSUTCDATETIME();
            """;
        return DocMotDong(sql, MaTaiKhoan(id), PhienTam(hetHan));
    }

    public bool DatMatKhauLanDau(int id, DateTime hetHan, string hash)
    {
        const string sql = """
            UPDATE dbo.TaiKhoan
            SET MatKhauHash = @Hash, CanDatMatKhau = 0, MatKhauTamDen = NULL,
                LanGuiMatKhauTam = NULL, ThuHoiPhienLuc = SYSUTCDATETIME()
            WHERE TaiKhoanId = @Id AND CanDatMatKhau = 1 AND BiKhoa = 0
              AND MatKhauTamDen = @HetHan AND MatKhauTamDen > SYSUTCDATETIME();
            SELECT @@ROWCOUNT;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(new[] { MaTaiKhoan(id), PhienTam(hetHan), Hash(hash) });
        connection.Open();
        return command.ExecuteScalar() is 1;
    }

    public DataRow? CapMaDatLai(string ten, byte[] hash)
    {
        const string sql = """
            SET NOCOUNT ON;
            DECLARE @LucGui datetime2(7) = SYSUTCDATETIME();
            DECLARE @DaCap TABLE (TaiKhoanId int, TenDangNhap nvarchar(50), Email nvarchar(254), MaDatLaiDen datetime2(7));
            UPDATE dbo.TaiKhoan
            SET MaDatLaiHash = @MaDatLaiHash, LanGuiDatLai = @LucGui, MaDatLaiDen = DATEADD(minute, 15, @LucGui)
            OUTPUT inserted.TaiKhoanId, inserted.TenDangNhap, inserted.Email, inserted.MaDatLaiDen INTO @DaCap
            WHERE TenDangNhap = @Ten AND CanDatMatKhau = 0 AND BiKhoa = 0
              AND VaiTro IN (N'GiaoVien', N'TruongBoMon', N'KhaoThi')
              AND NULLIF(LTRIM(RTRIM(Email)), N'') IS NOT NULL
              AND (LanGuiDatLai IS NULL OR LanGuiDatLai <= DATEADD(minute, -2, @LucGui));
            SELECT TaiKhoanId, TenDangNhap, Email, MaDatLaiDen FROM @DaCap;
            """;
        return DocMotDong(sql, TenTaiKhoan(ten), MaDatLaiHash(hash));
    }

    public void HuyMaDatLai(int id, byte[] hash)
    {
        const string sql = """
            UPDATE dbo.TaiKhoan SET MaDatLaiHash = NULL, MaDatLaiDen = NULL
            WHERE TaiKhoanId = @Id AND MaDatLaiHash = @MaDatLaiHash;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(new[] { MaTaiKhoan(id), MaDatLaiHash(hash) });
        connection.Open();
        command.ExecuteNonQuery();
    }

    public bool CoMaDatLai(string ten, byte[] hash)
    {
        const string sql = """
            SELECT TaiKhoanId FROM dbo.TaiKhoan
            WHERE TenDangNhap = @Ten AND CanDatMatKhau = 0 AND BiKhoa = 0
              AND VaiTro IN (N'GiaoVien', N'TruongBoMon', N'KhaoThi')
              AND MaDatLaiHash = @MaDatLaiHash AND MaDatLaiDen > SYSUTCDATETIME();
            """;
        return DocMotDong(sql, TenTaiKhoan(ten), MaDatLaiHash(hash)) is not null;
    }

    public bool DatLaiMatKhau(string ten, byte[] maHash, string matKhauHash)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @DaDat TABLE (TaiKhoanId int);
            UPDATE dbo.TaiKhoan
            SET MatKhauHash = @Hash, MaDatLaiHash = NULL, MaDatLaiDen = NULL,
                ThuHoiPhienLuc = SYSUTCDATETIME()
            OUTPUT inserted.TaiKhoanId INTO @DaDat
            WHERE TenDangNhap = @Ten AND CanDatMatKhau = 0 AND BiKhoa = 0
              AND VaiTro IN (N'GiaoVien', N'TruongBoMon', N'KhaoThi')
              AND MaDatLaiHash = @MaDatLaiHash AND MaDatLaiDen > SYSUTCDATETIME();
            INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, GhiChu)
            SELECT N'TaiKhoan', TaiKhoanId, N'SuaTaiKhoan', TaiKhoanId, N'Đặt lại mật khẩu qua email.'
            FROM @DaDat;
            SELECT COUNT(*) FROM @DaDat;
            """;
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddRange(new[] { TenTaiKhoan(ten), MaDatLaiHash(maHash), Hash(matKhauHash) });
        var daDat = command.ExecuteScalar() is 1;
        transaction.Commit();
        return daDat;
    }

    private DataRow? DocMotDong(string sql, params SqlParameter[] thamSo)
    {
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(thamSo);
        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);

        return bang.Rows.Count == 1 ? bang.Rows[0] : null;
    }

    private static SqlParameter MaTaiKhoan(int id) => new("@Id", SqlDbType.Int) { Value = id };
    private static SqlParameter PhienTam(DateTime hetHan) => new("@HetHan", SqlDbType.DateTime2) { Scale = 7, Value = hetHan };
    private static SqlParameter Hash(string hash) => new("@Hash", SqlDbType.NVarChar, 256) { Value = hash };
    private static SqlParameter TenTaiKhoan(string ten) => new("@Ten", SqlDbType.NVarChar, 50) { Value = ten };
    private static SqlParameter MaDatLaiHash(byte[] hash) => new("@MaDatLaiHash", SqlDbType.Binary, 32) { Value = hash };

    public void ThemNeuChuaCo(
        string tenDangNhap, string matKhauHash, string vaiTro, int? boMonId)
    {
        const string sql = """
            INSERT INTO dbo.TaiKhoan (TenDangNhap, MatKhauHash, VaiTro, BoMonId)
            SELECT @TenDangNhap, @MatKhauHash, @VaiTro, @BoMonId
            WHERE NOT EXISTS (
                SELECT 1
                FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK)
                WHERE TenDangNhap = @TenDangNhap
            );
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);

        command.Parameters.Add("@TenDangNhap", SqlDbType.NVarChar, 50).Value =
            tenDangNhap;
        command.Parameters.Add("@MatKhauHash", SqlDbType.NVarChar, 256).Value =
            matKhauHash;
        command.Parameters.Add("@VaiTro", SqlDbType.NVarChar, 20).Value = vaiTro;
        command.Parameters.Add("@BoMonId", SqlDbType.Int).Value = (object?)boMonId ?? DBNull.Value;

        connection.Open();
        command.ExecuteNonQuery();
    }
}
