using System.Text;
using QuanLyDeThi.BLL;

namespace QuanLyDeThi.Web.Security;

internal static class KhoiPhucQuanTriGoc
{
    public static int Chay(QuanTriTaiKhoanService service)
    {
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("Hãy chạy lệnh khôi phục trong terminal tương tác.");
            return 1;
        }

        Console.Write("Tên đăng nhập của quản trị viên gốc: ");
        var ten = Console.ReadLine() ?? "";
        var matKhau = DocMatKhau("Mật khẩu mới (ít nhất 12 ký tự): ");
        var xacNhan = DocMatKhau("Nhập lại mật khẩu mới: ");
        if (matKhau != xacNhan)
        {
            Console.Error.WriteLine("Hai mật khẩu không khớp.");
            return 1;
        }

        var loi = service.KhoiPhucQuanTriGoc(ten, matKhau);
        if (loi is not null)
        {
            Console.Error.WriteLine(loi);
            return 1;
        }

        Console.WriteLine("Đã đổi mật khẩu quản trị gốc và thu hồi các phiên đăng nhập cũ.");
        return 0;
    }

    private static string DocMatKhau(string loiNhac)
    {
        Console.Write(loiNhac);
        var matKhau = new StringBuilder();
        while (true)
        {
            var phim = Console.ReadKey(intercept: true);
            if (phim.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return matKhau.ToString();
            }
            if (phim.Key == ConsoleKey.Backspace && matKhau.Length > 0)
                matKhau.Length--;
            else if (!char.IsControl(phim.KeyChar))
                matKhau.Append(phim.KeyChar);
        }
    }
}
