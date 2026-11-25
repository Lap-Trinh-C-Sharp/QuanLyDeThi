using System.Data;

namespace QuanLyDeThi.Web.Models;

public class DuyetBaiModel(DataRow bai)
{
    public DataRow Bai { get; } = bai;
    public int LuotGui => (int)Bai["LuotGui"];
    public string? LyDo { get; set; }
}
