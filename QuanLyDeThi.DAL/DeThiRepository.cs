using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace QuanLyDeThi.DAL;

public class DeThiRepository(string connectionString)
{
    public DataTable LayMaTran(int monHocId)
    {
        const string sql = """
            SELECT c.ChuongId, c.SoChuong, c.TenChuong,
                   SUM(CASE WHEN b.LoaiBai = N'TuLuan' AND b.MucDo = 1 THEN 1 ELSE 0 END) AS CoTuLuanMuc1,
                   SUM(CASE WHEN b.LoaiBai = N'TuLuan' AND b.MucDo = 2 THEN 1 ELSE 0 END) AS CoTuLuanMuc2,
                   SUM(CASE WHEN b.LoaiBai = N'TuLuan' AND b.MucDo = 3 THEN 1 ELSE 0 END) AS CoTuLuanMuc3,
                   SUM(CASE WHEN b.LoaiBai = N'TracNghiem' AND b.MucDo = 1 THEN 1 ELSE 0 END) AS CoTracNghiemMuc1,
                   SUM(CASE WHEN b.LoaiBai = N'TracNghiem' AND b.MucDo = 2 THEN 1 ELSE 0 END) AS CoTracNghiemMuc2,
                   SUM(CASE WHEN b.LoaiBai = N'TracNghiem' AND b.MucDo = 3 THEN 1 ELSE 0 END) AS CoTracNghiemMuc3
            FROM dbo.Chuong AS c
            LEFT JOIN dbo.BaiTrongThuVien AS b
                ON b.ChuongId = c.ChuongId AND b.MonHocId = c.MonHocId
               AND b.TrangThai = N'SanSang' AND b.LoaiBai IN (N'TuLuan', N'TracNghiem')
               AND b.NguoiDuyetId IS NOT NULL AND b.NgayDuyet IS NOT NULL
               AND NULLIF(LTRIM(RTRIM(b.NoiDung)), N'') IS NOT NULL
               AND NULLIF(LTRIM(RTRIM(b.DapAn)), N'') IS NOT NULL
               AND NULLIF(LTRIM(RTRIM(b.HuongDanCham)), N'') IS NOT NULL
               AND (b.LoaiBai = N'TuLuan' OR (
                    b.DapAn IN (N'A', N'B', N'C', N'D')
                    AND NULLIF(LTRIM(RTRIM(b.PhuongAnA)), N'') IS NOT NULL
                    AND NULLIF(LTRIM(RTRIM(b.PhuongAnB)), N'') IS NOT NULL
                    AND NULLIF(LTRIM(RTRIM(b.PhuongAnC)), N'') IS NOT NULL
                    AND NULLIF(LTRIM(RTRIM(b.PhuongAnD)), N'') IS NOT NULL))
            WHERE c.MonHocId = @MonHocId
            GROUP BY c.ChuongId, c.SoChuong, c.TenChuong
            ORDER BY c.SoChuong, c.ChuongId;
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@MonHocId", SqlDbType.Int).Value = monHocId;
        return Doc(command);
    }

    public (int? DeThiId, string? Loi) TaoNgauNhien(
        int monHocId, int nguoiTaoId, string tenDe, string namHoc,
        byte hocKy, int thoiGianLamBai, decimal thangDiem,
        IReadOnlyList<(int ChuongId, string LoaiBai, int MucDo, int ViTri, decimal Diem)> maTran,
        string loaiDe = HinhThucBai.TuLuan)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            DECLARE @CauHinh TABLE (
                ChuongId int NOT NULL, LoaiBai nvarchar(12) NOT NULL, MucDo int NOT NULL,
                ViTri int NOT NULL, Diem decimal(5,2) NOT NULL,
                PRIMARY KEY (ChuongId, LoaiBai, MucDo, ViTri)
            );
            INSERT INTO @CauHinh (ChuongId, LoaiBai, MucDo, ViTri, Diem)
            SELECT n.value('@ChuongId', 'int'), n.value('@LoaiBai', 'nvarchar(12)'), n.value('@MucDo', 'int'),
                   n.value('@ViTri', 'int'), n.value('@Diem', 'decimal(5,2)')
            FROM @MaTran.nodes('/MaTran/Bai') AS xml(n);

            IF NOT EXISTS (SELECT 1 FROM @CauHinh)
               OR EXISTS (SELECT 1 FROM @CauHinh WHERE ChuongId <= 0 OR LoaiBai NOT IN (N'TuLuan', N'TracNghiem')
                          OR MucDo NOT BETWEEN 1 AND 3 OR ViTri <= 0 OR Diem <= 0)
               OR (@LoaiDe = N'TuLuan' AND EXISTS (SELECT 1 FROM @CauHinh WHERE LoaiBai <> N'TuLuan'))
               OR (@LoaiDe = N'TracNghiem' AND EXISTS (SELECT 1 FROM @CauHinh WHERE LoaiBai <> N'TracNghiem'))
               OR @LoaiDe NOT IN (N'TuLuan', N'TracNghiem', N'HonHop')
               OR (@LoaiDe = N'HonHop' AND (
                   NOT EXISTS (SELECT 1 FROM @CauHinh WHERE LoaiBai = N'TuLuan')
                   OR NOT EXISTS (SELECT 1 FROM @CauHinh WHERE LoaiBai = N'TracNghiem')))
               OR EXISTS (
                   SELECT 1 FROM @CauHinh AS h
                   LEFT JOIN dbo.Chuong AS c WITH (HOLDLOCK) ON c.ChuongId = h.ChuongId AND c.MonHocId = @MonHocId
                   WHERE c.ChuongId IS NULL
               )
            BEGIN
                SELECT CAST(NULL AS int), N'Cấu hình chương và mức độ không hợp lệ. Hãy chọn lại môn học.';
                RETURN;
            END;

            IF COALESCE((SELECT SUM(CONVERT(decimal(38,2), Diem)) FROM @CauHinh), 0) <> @ThangDiem
            BEGIN
                SELECT CAST(NULL AS int), N'Tổng điểm phân bổ cho các bài phải bằng thang điểm của đề.';
                RETURN;
            END;

            DECLARE @DaChon TABLE (
                BaiId int PRIMARY KEY, LoaiBai nvarchar(12) NOT NULL, ChuongId int NOT NULL, SoChuong int NOT NULL,
                TenChuong nvarchar(150) NOT NULL, MucDo tinyint NOT NULL, ViTri bigint NOT NULL, Diem decimal(5,2) NOT NULL,
                NoiDung nvarchar(max) NOT NULL, DapAn nvarchar(max) NOT NULL,
                HuongDanCham nvarchar(max) NOT NULL, PhuongAnA nvarchar(max) NULL,
                PhuongAnB nvarchar(max) NULL, PhuongAnC nvarchar(max) NULL, PhuongAnD nvarchar(max) NULL
            );

            WITH XepBai AS (
                SELECT b.BaiId, b.LoaiBai, c.ChuongId, c.SoChuong, c.TenChuong, b.MucDo,
                       b.NoiDung, b.DapAn, b.HuongDanCham, b.PhuongAnA, b.PhuongAnB, b.PhuongAnC, b.PhuongAnD,
                       ROW_NUMBER() OVER (PARTITION BY c.ChuongId, b.LoaiBai, b.MucDo ORDER BY NEWID()) AS ViTri
                FROM dbo.BaiTrongThuVien AS b WITH (HOLDLOCK)
                JOIN dbo.Chuong AS c WITH (HOLDLOCK) ON c.ChuongId = b.ChuongId AND c.MonHocId = b.MonHocId
                WHERE b.MonHocId = @MonHocId AND b.TrangThai = N'SanSang' AND b.LoaiBai IN (N'TuLuan', N'TracNghiem')
                  AND EXISTS (SELECT 1 FROM @CauHinh AS h WHERE h.ChuongId = b.ChuongId
                              AND h.LoaiBai = b.LoaiBai AND h.MucDo = b.MucDo)
                  AND b.NguoiDuyetId IS NOT NULL AND b.NgayDuyet IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(b.NoiDung)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(b.DapAn)), N'') IS NOT NULL
                  AND NULLIF(LTRIM(RTRIM(b.HuongDanCham)), N'') IS NOT NULL
                  AND (b.LoaiBai = N'TuLuan' OR (
                       b.DapAn IN (N'A', N'B', N'C', N'D')
                       AND NULLIF(LTRIM(RTRIM(b.PhuongAnA)), N'') IS NOT NULL
                       AND NULLIF(LTRIM(RTRIM(b.PhuongAnB)), N'') IS NOT NULL
                       AND NULLIF(LTRIM(RTRIM(b.PhuongAnC)), N'') IS NOT NULL
                       AND NULLIF(LTRIM(RTRIM(b.PhuongAnD)), N'') IS NOT NULL))
            )
            INSERT INTO @DaChon (BaiId, LoaiBai, ChuongId, SoChuong, TenChuong, MucDo, ViTri, Diem, NoiDung, DapAn, HuongDanCham,
                                PhuongAnA, PhuongAnB, PhuongAnC, PhuongAnD)
            SELECT x.BaiId, x.LoaiBai, x.ChuongId, x.SoChuong, x.TenChuong, x.MucDo, x.ViTri, h.Diem,
                   x.NoiDung, x.DapAn, x.HuongDanCham, x.PhuongAnA, x.PhuongAnB, x.PhuongAnC, x.PhuongAnD
            FROM XepBai AS x
            JOIN @CauHinh AS h ON h.ChuongId = x.ChuongId AND h.LoaiBai = x.LoaiBai
                              AND h.MucDo = x.MucDo AND h.ViTri = x.ViTri;

            DECLARE @Loi nvarchar(500);
            SELECT TOP (1) @Loi = CONCAT(
                N'Chương ', c.SoChuong, N' – ', c.TenChuong,
                N', ', CASE WHEN h.LoaiBai = N'TracNghiem' THEN N'trắc nghiệm' ELSE N'tự luận' END,
                N', mức ', h.MucDo, N': cần ', COUNT(h.ViTri),
                CASE WHEN h.LoaiBai = N'TracNghiem' THEN N' câu' ELSE N' bài' END,
                N' nhưng hiện có ', COUNT(b.BaiId),
                CASE WHEN h.LoaiBai = N'TracNghiem' THEN N' câu' ELSE N' bài' END, N' đã duyệt.')
            FROM @CauHinh AS h
            JOIN dbo.Chuong AS c ON c.ChuongId = h.ChuongId
            GROUP BY h.ChuongId, c.SoChuong, c.TenChuong, h.LoaiBai, h.MucDo
            HAVING COUNT(h.ViTri) > (
                SELECT COUNT(*) FROM @DaChon AS b
                WHERE b.ChuongId = h.ChuongId AND b.LoaiBai = h.LoaiBai AND b.MucDo = h.MucDo)
            ORDER BY c.SoChuong, h.ChuongId, h.MucDo;

            IF @Loi IS NOT NULL
            BEGIN
                SELECT CAST(NULL AS int), @Loi;
                RETURN;
            END;

            DECLARE @SoBai int = (SELECT COUNT(*) FROM @DaChon);
            IF @SoBai = 0 OR @SoBai <> (SELECT COUNT(*) FROM @CauHinh)
            BEGIN
                SELECT CAST(NULL AS int), N'Thư viện hoặc danh mục chương đã thay đổi. Hãy kiểm tra cấu hình và tạo lại.';
                RETURN;
            END;

            INSERT INTO dbo.DeThi
                (MonHocId, NguoiTaoId, TenDe, NamHoc, HocKy, ThoiGianLamBai,
                 ThangDiem, TrangThai, NguonDaDuyet, SoBai, LoaiDe)
            VALUES (@MonHocId, @NguoiTaoId, @TenDe, @NamHoc, @HocKy,
                    @ThoiGianLamBai, @ThangDiem, N'Nhap', 1, @SoBai, @LoaiDe);
            DECLARE @DeThiId int = CONVERT(int, SCOPE_IDENTITY());

            INSERT INTO dbo.ChiTietDeThi
                (DeThiId, ThuTu, BaiId, MucDo, ChuongId, TenChuongBanSao,
                 NoiDungBanSao, DapAnBanSao, HuongDanChamBanSao,
                 PhuongAnABanSao, PhuongAnBBanSao, PhuongAnCBanSao, PhuongAnDBanSao, Diem)
            SELECT @DeThiId, CONVERT(int, ROW_NUMBER() OVER (
                       ORDER BY CASE WHEN LoaiBai = N'TracNghiem' THEN 1 ELSE 2 END, SoChuong, ChuongId, MucDo, ViTri)),
                   BaiId, MucDo, ChuongId, TenChuong, NoiDung, DapAn, HuongDanCham, PhuongAnA, PhuongAnB, PhuongAnC, PhuongAnD, Diem
            FROM @DaChon;

            INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId, GhiChu)
            VALUES (N'DeThi', @DeThiId, N'TaoDeTheoChuong', @NguoiTaoId, CONCAT(N'Số bài: ', @SoBai));

            SELECT @DeThiId, CAST(NULL AS nvarchar(500));
            """;

        var xml = new XElement("MaTran", maTran.Select(n =>
            new XElement("Bai", new XAttribute("ChuongId", n.ChuongId), new XAttribute("LoaiBai", n.LoaiBai),
                new XAttribute("MucDo", n.MucDo), new XAttribute("ViTri", n.ViTri),
                new XAttribute("Diem", n.Diem.ToString(CultureInfo.InvariantCulture)))));
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@MonHocId", SqlDbType.Int).Value = monHocId;
        command.Parameters.Add("@NguoiTaoId", SqlDbType.Int).Value = nguoiTaoId;
        command.Parameters.Add("@TenDe", SqlDbType.NVarChar, 200).Value = tenDe;
        command.Parameters.Add("@NamHoc", SqlDbType.NVarChar, 20).Value = namHoc;
        command.Parameters.Add("@HocKy", SqlDbType.TinyInt).Value = hocKy;
        command.Parameters.Add("@ThoiGianLamBai", SqlDbType.Int).Value = thoiGianLamBai;
        command.Parameters.Add("@MaTran", SqlDbType.Xml).Value = xml.ToString();
        command.Parameters.Add("@LoaiDe", SqlDbType.NVarChar, 12).Value = loaiDe;
        ThemDiem(command, "@ThangDiem", thangDiem);

        (int? DeThiId, string? Loi) ketQua;
        using (var reader = command.ExecuteReader())
        {
            if (!reader.Read())
                throw new InvalidOperationException("SQL Server không trả về kết quả tạo đề.");
            ketQua = (reader.IsDBNull(0) ? null : reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetString(1));
        }
        if (ketQua.DeThiId.HasValue)
            transaction.Commit();
        else
            transaction.Rollback();
        return ketQua;
    }

    public DataTable LayBanXemTruoc(int deThiId, int nguoiTaoId)
    {
        const string sql = """
            SELECT d.DeThiId, d.TenDe, m.MaMon, m.TenMon, d.NamHoc, d.HocKy,
                   d.TrangThai, d.NguonDaDuyet, d.SoBai, d.ThoiGianLamBai, d.ThangDiem,
                   ct.ThuTu, ct.MucDo, ct.ChuongId, ct.TenChuongBanSao,
                   ct.NoiDungBanSao, ct.DapAnBanSao, ct.HuongDanChamBanSao, ct.Diem, d.LoaiDe,
                   CASE WHEN ct.PhuongAnABanSao IS NOT NULL THEN N'TracNghiem' ELSE N'TuLuan' END AS LoaiBai,
                   ct.PhuongAnABanSao AS PhuongAnA, ct.PhuongAnBBanSao AS PhuongAnB,
                   ct.PhuongAnCBanSao AS PhuongAnC, ct.PhuongAnDBanSao AS PhuongAnD
            FROM dbo.DeThi AS d
            JOIN dbo.MonHoc AS m ON m.MonHocId = d.MonHocId
            JOIN dbo.ChiTietDeThi AS ct ON ct.DeThiId = d.DeThiId
            WHERE d.DeThiId = @DeThiId AND d.NguoiTaoId = @NguoiTaoId
            ORDER BY ct.ThuTu;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@DeThiId", SqlDbType.Int).Value = deThiId;
        command.Parameters.Add("@NguoiTaoId", SqlDbType.Int).Value = nguoiTaoId;
        return Doc(command);
    }

    public string? LuuDiem(int deThiId, int nguoiTaoId,
        IReadOnlyList<(int ThuTu, decimal? Diem)> diem, bool chotDe)
    {
        const string sql = """
            SET NOCOUNT ON;
            SET XACT_ABORT ON;
            DECLARE @ThangDiem decimal(5,2), @SoBai int;
            SELECT @ThangDiem = ThangDiem, @SoBai = SoBai
            FROM dbo.DeThi WITH (UPDLOCK)
            WHERE DeThiId = @DeThiId AND NguoiTaoId = @NguoiTaoId
              AND TrangThai = N'Nhap' AND NguonDaDuyet = 1;
            IF @ThangDiem IS NULL
            BEGIN
                SELECT N'Chỉ đề nháp tạo từ thư viện đã duyệt mới có thể lưu điểm hoặc chốt.';
                RETURN;
            END;

            DECLARE @DiemBai TABLE (ThuTu int, Diem decimal(5,2));
            INSERT INTO @DiemBai (ThuTu, Diem)
            SELECT n.value('@ThuTu', 'int'),
                   CONVERT(decimal(5,2), NULLIF(n.value('@Diem', 'nvarchar(20)'), N''))
            FROM @DanhSachDiem.nodes('/Diem/Bai') AS xml(n);

            IF @SoBai <= 0
               OR (SELECT COUNT(*) FROM @DiemBai) <> @SoBai
               OR (SELECT COUNT(*) FROM dbo.ChiTietDeThi WHERE DeThiId = @DeThiId) <> @SoBai
               OR EXISTS (SELECT 1 FROM @DiemBai GROUP BY ThuTu HAVING COUNT(*) > 1)
               OR EXISTS (
                   SELECT 1 FROM @DiemBai AS b
                   LEFT JOIN dbo.ChiTietDeThi AS ct ON ct.DeThiId = @DeThiId AND ct.ThuTu = b.ThuTu
                   WHERE ct.ThuTu IS NULL OR b.Diem < 0
               )
            BEGIN
                SELECT N'Danh sách điểm không khớp các bài của đề. Hãy mở lại trang xem đề.';
                RETURN;
            END;

            DECLARE @TongDiem decimal(38,2) = (SELECT COALESCE(SUM(Diem), 0) FROM @DiemBai);
            IF @ChotDe = 1 AND (
                EXISTS (SELECT 1 FROM @DiemBai WHERE Diem IS NULL) OR @TongDiem <> @ThangDiem)
            BEGIN
                SELECT N'Để chốt đề, hãy nhập đủ điểm từng bài và bảo đảm tổng điểm bằng thang điểm.';
                RETURN;
            END;
            IF @TongDiem > @ThangDiem
            BEGIN
                SELECT N'Tổng điểm các bài vượt quá thang điểm của đề.';
                RETURN;
            END;

            UPDATE ct SET Diem = b.Diem
            FROM dbo.ChiTietDeThi AS ct
            JOIN @DiemBai AS b ON b.ThuTu = ct.ThuTu
            WHERE ct.DeThiId = @DeThiId;

            IF @ChotDe = 1
            BEGIN
                UPDATE dbo.DeThi SET TrangThai = N'SanSangIn' WHERE DeThiId = @DeThiId;
                INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId)
                VALUES (N'DeThi', @DeThiId, N'ChotDe', @NguoiTaoId);
            END;
            SELECT CAST(NULL AS nvarchar(500));
            """;

        var xml = new XElement("Diem", diem.Select(b =>
            new XElement("Bai", new XAttribute("ThuTu", b.ThuTu),
                new XAttribute("Diem", b.Diem?.ToString(CultureInfo.InvariantCulture) ?? ""))));
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@DeThiId", SqlDbType.Int).Value = deThiId;
        command.Parameters.Add("@NguoiTaoId", SqlDbType.Int).Value = nguoiTaoId;
        command.Parameters.Add("@ChotDe", SqlDbType.Bit).Value = chotDe;
        command.Parameters.Add("@DanhSachDiem", SqlDbType.Xml).Value = xml.ToString();
        var ketQua = command.ExecuteScalar();
        if (ketQua is DBNull)
        {
            transaction.Commit();
            return null;
        }
        transaction.Rollback();
        return ketQua as string ?? "SQL Server không trả về kết quả lưu điểm.";
    }

    public DataTable LayDanhSach(int nguoiTaoId)
    {
        const string sql = """
            SELECT d.DeThiId, d.TenDe, m.MaMon, m.TenMon, d.TrangThai, d.NguonDaDuyet, d.SoBai, d.LoaiDe
            FROM dbo.DeThi AS d
            JOIN dbo.MonHoc AS m ON m.MonHocId = d.MonHocId
            WHERE d.NguoiTaoId = @NguoiTaoId
            ORDER BY d.DeThiId DESC;
            """;
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@NguoiTaoId", SqlDbType.Int).Value = nguoiTaoId;
        return Doc(command);
    }

    public DataTable LayBanIn(int deThiId, int nguoiTaoId, bool laDapAn)
    {
        const string sql = """
            SELECT d.DeThiId, d.TenDe, m.MaMon, m.TenMon, d.NamHoc, d.HocKy,
                   d.SoBai, d.ThoiGianLamBai, d.ThangDiem, ct.ThuTu, ct.MucDo,
                   ct.TenChuongBanSao, ct.Diem, ct.NoiDungBanSao, d.LoaiDe,
                   COALESCE(nganh.TenNganh, bm.TenBoMon) AS TenBoMon,
                   CASE WHEN ct.PhuongAnABanSao IS NOT NULL THEN N'TracNghiem' ELSE N'TuLuan' END AS LoaiBai,
                   ct.PhuongAnABanSao AS PhuongAnA, ct.PhuongAnBBanSao AS PhuongAnB,
                   ct.PhuongAnCBanSao AS PhuongAnC, ct.PhuongAnDBanSao AS PhuongAnD,
                   CASE WHEN @LaDapAn = 1 THEN ct.DapAnBanSao END AS DapAnBanSao,
                   CASE WHEN @LaDapAn = 1 THEN ct.HuongDanChamBanSao END AS HuongDanChamBanSao
            FROM dbo.DeThi AS d
            JOIN dbo.MonHoc AS m ON m.MonHocId = d.MonHocId
            LEFT JOIN dbo.BoMon AS bm ON bm.BoMonId = m.BoMonId
            OUTER APPLY (
                SELECT STRING_AGG(b.TenBoMon, N', ') AS TenNganh
                FROM dbo.MonHocNganh AS mn
                JOIN dbo.BoMon AS b ON b.BoMonId = mn.NganhId
                WHERE mn.MonHocId = m.MonHocId
            ) AS nganh
            JOIN dbo.ChiTietDeThi AS ct ON ct.DeThiId = d.DeThiId
            WHERE d.DeThiId = @DeThiId AND d.NguoiTaoId = @NguoiTaoId
              AND d.TrangThai = N'SanSangIn' AND d.NguonDaDuyet = 1
            ORDER BY ct.ThuTu;
            """;
        const string ghiLichSu = """
            INSERT INTO dbo.HistoryLog (LoaiDoiTuong, DoiTuongId, HanhDong, NguoiThucHienId)
            VALUES (N'DeThi', @DeThiId, @HanhDong, @NguoiTaoId);
            """;
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@DeThiId", SqlDbType.Int).Value = deThiId;
        command.Parameters.Add("@NguoiTaoId", SqlDbType.Int).Value = nguoiTaoId;
        command.Parameters.Add("@LaDapAn", SqlDbType.Bit).Value = laDapAn;
        var bang = Doc(command);
        if (bang.Rows.Count == 0 || bang.Rows.Count != (int)bang.Rows[0]["SoBai"]
            || bang.Rows.Cast<DataRow>().Any(b => b["Diem"] is not decimal)
            || bang.Rows.Cast<DataRow>().Sum(b => (decimal)b["Diem"]) != (decimal)bang.Rows[0]["ThangDiem"])
        {
            transaction.Rollback();
            return bang.Clone();
        }
        using var log = new SqlCommand(ghiLichSu, connection, transaction);
        log.Parameters.Add("@DeThiId", SqlDbType.Int).Value = deThiId;
        log.Parameters.Add("@NguoiTaoId", SqlDbType.Int).Value = nguoiTaoId;
        log.Parameters.Add("@HanhDong", SqlDbType.NVarChar, 30).Value =
            laDapAn ? "MoBanInDapAn" : "MoBanInDe";
        log.ExecuteNonQuery();
        transaction.Commit();
        return bang;
    }

    private static DataTable Doc(SqlCommand command)
    {
        using var adapter = new SqlDataAdapter(command);
        var bang = new DataTable();
        adapter.Fill(bang);
        return bang;
    }

    private static void ThemDiem(SqlCommand command, string ten, decimal diem)
    {
        var thamSo = command.Parameters.Add(ten, SqlDbType.Decimal);
        thamSo.Precision = 5;
        thamSo.Scale = 2;
        thamSo.Value = diem;
    }
}

