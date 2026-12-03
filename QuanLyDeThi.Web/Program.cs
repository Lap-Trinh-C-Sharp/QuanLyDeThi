using Microsoft.AspNetCore.Authentication.Cookies;
using QuanLyDeThi.BLL;
using System.Threading.RateLimiting;
using QuanLyDeThi.DAL;
using QuanLyDeThi.Web.Security;
using QuanLyDeThi.Web.Services;
using QuanLyDeThi.Web.Controllers;

namespace QuanLyDeThi.Web;

public class Program
{
    public static void Main(string[] args)
    {
        var khoiPhucQuanTri = args is ["--khoi-phuc-quan-tri"];
        var builder = WebApplication.CreateBuilder(khoiPhucQuanTri ? [] : args);
        builder.Services.AddControllersWithViews();
        var connectionString = builder.Configuration.GetConnectionString("QuanLyDeThi")
            ?? throw new InvalidOperationException("Thiếu chuỗi kết nối QuanLyDeThi.");

        builder.Services.AddScoped<MonHocRepository>(_ => new(connectionString));
        builder.Services.AddScoped<MonHocService>();
        builder.Services.AddScoped<PhanCongMonHocRepository>(_ => new(connectionString));
        builder.Services.AddScoped<PhanCongMonHocService>();
        builder.Services.AddScoped<TaiKhoanRepository>(_ => new(connectionString));
        builder.Services.AddScoped<TaiKhoanService>();
        builder.Services.AddScoped<BaiThuVienRepository>(_ => new(connectionString));
        builder.Services.AddScoped<BaiThuVienService>();
        builder.Services.AddScoped<DeThiRepository>(_ => new(connectionString));
        builder.Services.AddScoped<DeThiService>();
        builder.Services.AddScoped<ChuongRepository>(_ => new(connectionString));
        builder.Services.AddScoped<ChuongService>();
        builder.Services.AddScoped<QuanTriTaiKhoanRepository>(_ => new(connectionString));
        builder.Services.AddScoped<QuanTriTaiKhoanService>();
        builder.Services.AddScoped<BoMonRepository>(_ => new(connectionString));
        builder.Services.AddScoped<BoMonService>();
        builder.Services.AddScoped<TheoDoiRepository>(_ => new(connectionString));
        builder.Services.AddScoped<TheoDoiService>();
        builder.Services.AddScoped<TaiKhoanCookieEvents>();
        builder.Services.AddSingleton<GuiMatKhauTam>();
        builder.Services.AddHostedService(services => services.GetRequiredService<GuiMatKhauTam>());
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(TaiKhoanController.GioiHanGui, context => GioiHanTheoIp(context, 5));
            options.AddPolicy(TaiKhoanController.GioiHanDatLai, context => GioiHanTheoIp(context, 12));
        });
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/TaiKhoan/DangNhap";
                options.AccessDeniedPath = "/TaiKhoan/TuChoiTruyCap";
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.EventsType = typeof(TaiKhoanCookieEvents);
            })
            .AddCookie(TaiKhoanController.PhienDatMatKhau, options =>
            {
                options.Cookie.Name = ".QuanLyDeThi.DatMatKhau";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.SlidingExpiration = false;
            });
        builder.Services.AddAuthorization();

        var app = builder.Build();
        using (var scope = app.Services.CreateScope())
            scope.ServiceProvider.GetRequiredService<QuanTriTaiKhoanRepository>().KiemTraCauTruc();

        if (khoiPhucQuanTri)
        {
            using var scope = app.Services.CreateScope();
            Environment.ExitCode = KhoiPhucQuanTriGoc.Chay(scope.ServiceProvider.GetRequiredService<QuanTriTaiKhoanService>());
            return;
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            app.UseHsts();
        }
        app.UseHttpsRedirection();
        app.UseRouting();
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapStaticAssets();
        app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

        if (app.Environment.IsDevelopment())
        {
            var boMonId = app.Configuration.GetValue<int>("TaiKhoanMau:BoMonId");
            using var scope = app.Services.CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<TaiKhoanService>();
            var taiKhoanMau = new (string Ten, string VaiTro, int? BoMonId)[]
            {
                ("giaovien", "GiaoVien", boMonId),
                ("khaothi", "KhaoThi", null),
                ("truongbomon", "TruongBoMon", boMonId)
            };
            foreach (var (ten, vaiTro, phamVi) in taiKhoanMau)
            {
                var matKhau = app.Configuration[$"TaiKhoanMau:{ten}"];
                if ((phamVi is null or > 0) && matKhau is { Length: >= 12 })
                    service.TaoTaiKhoanMau(ten, matKhau, vaiTro, phamVi);
            }
        }
        app.Run();
    }

    private static RateLimitPartition<string> GioiHanTheoIp(HttpContext context, int soLuot)
        => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = soLuot, Window = TimeSpan.FromMinutes(1) });
}
