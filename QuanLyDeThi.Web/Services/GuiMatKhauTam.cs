using System.Net;
using System.Net.Mail;
using System.Text;
using System.Threading.Channels;
using QuanLyDeThi.BLL;

namespace QuanLyDeThi.Web.Services;

public enum KetQuaGuiThuKichHoat
{
    DaGui,
    ChuaCauHinh,
    ChuaCapDuoc,
    LoiGui
}

public sealed class GuiMatKhauTam(
    IConfiguration configuration, IWebHostEnvironment environment, IServiceScopeFactory scopeFactory,
    ILogger<GuiMatKhauTam> logger) : BackgroundService
{
    private readonly Channel<string> yeuCauDatLai = Channel.CreateBounded<string>(
        new BoundedChannelOptions(64) { SingleReader = true });
    private readonly IConfigurationSection cauHinh = configuration.GetSection("ThuDienTu");

    private bool DungThuThu => environment.IsDevelopment() && cauHinh["CheDo"] == "ThuThu";
    public bool DaCauHinh => DungThuThu || (
        cauHinh["CheDo"] == "Smtp" && !string.IsNullOrWhiteSpace(cauHinh["MayChu"])
        && int.TryParse(cauHinh["Cong"], out var cong) && cong is > 0 and <= 65535
        && MailAddress.TryCreate(cauHinh["DiaChiGui"], out _)
        && !string.IsNullOrWhiteSpace(cauHinh["TaiKhoan"])
        && !string.IsNullOrWhiteSpace(cauHinh["MatKhau"]));

    public bool NhanYeuCauDatLai(string ten) => yeuCauDatLai.Writer.TryWrite(ten);

    public async Task<KetQuaGuiThuKichHoat> GuiKichHoat(string ten, bool guiLai = false)
    {
        if (!DaCauHinh) return KetQuaGuiThuKichHoat.ChuaCauHinh;
        try
        {
            return await GuiThu(ten, datLai: false, guiLai, CancellationToken.None)
                ? KetQuaGuiThuKichHoat.DaGui : KetQuaGuiThuKichHoat.ChuaCapDuoc;
        }
        catch (Exception ex)
        {
            GhiLoiGuiThu(ex);
            return KetQuaGuiThuKichHoat.LoiGui;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var ten in yeuCauDatLai.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                if (DaCauHinh) await GuiThu(ten, datLai: true, guiLai: false, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                GhiLoiGuiThu(ex);
            }
        }
    }

    private void GhiLoiGuiThu(Exception ex)
        => logger.LogWarning("Không gửi được thư tài khoản. Kiểm tra cấu hình gửi thư và SQL Server. Loại lỗi: {LoaiLoi}.",
            ex.GetType().Name);

    private async Task<bool> GuiThu(string ten, bool datLai, bool guiLai, CancellationToken stoppingToken)
    {
        using var scope = scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TaiKhoanService>();
        var thu = datLai ? service.CapMaDatLai(ten) : service.CapMatKhauTam(ten, guiLai);
        if (thu is null) return false;

        try
        {
            if (!MailAddress.TryCreate(thu.Email, out var nguoiNhan) || nguoiNhan.Address != thu.Email)
                throw new FormatException("Email tài khoản không hợp lệ.");

            using var client = TaoMayGui();
            using var message = new MailMessage(
                new MailAddress(DungThuThu ? "no-reply@quanlydethi.test" : cauHinh["DiaChiGui"]!), nguoiNhan)
            {
                Subject = datLai ? "Mã đặt lại mật khẩu Quản lý đề thi" : "Mật khẩu tạm thời cho hệ thống Quản lý đề thi",
                SubjectEncoding = Encoding.UTF8,
                BodyEncoding = Encoding.UTF8,
                Body = $"Tên đăng nhập: {thu.TenDangNhap}\n"
                    + (datLai
                        ? $"Mã đặt lại mật khẩu: {thu.Ma}\n\nMã dùng một lần trong 15 phút. "
                            + "Mở mục Quên mật khẩu trên trang đăng nhập và chọn Tôi đã có mã.\n"
                        : $"Mật khẩu tạm thời: {thu.Ma}\n\nMật khẩu tạm có hiệu lực trong 15 phút. "
                            + "Dùng mật khẩu tạm trên trang đăng nhập để đặt mật khẩu của bạn.\n")
                    + "Nếu bạn không yêu cầu, bạn có thể bỏ qua email này."
            };
            using var gioiHan = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            gioiHan.CancelAfter(TimeSpan.FromSeconds(20));
            await client.SendMailAsync(message, gioiHan.Token);
            return true;
        }
        catch
        {
            if (datLai) service.HuyMaDatLai(thu);
            else service.HuyMatKhauTam(thu);
            throw;
        }
    }

    private SmtpClient TaoMayGui()
    {
        if (DungThuThu)
        {
            var thuMuc = Path.Combine(environment.ContentRootPath, "App_Data", "ThuThu");
            Directory.CreateDirectory(thuMuc);
            return new SmtpClient
            {
                DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory,
                PickupDirectoryLocation = thuMuc
            };
        }

        return new SmtpClient(cauHinh["MayChu"], int.Parse(cauHinh["Cong"]!))
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(cauHinh["TaiKhoan"], cauHinh["MatKhau"])
        };
    }
}
