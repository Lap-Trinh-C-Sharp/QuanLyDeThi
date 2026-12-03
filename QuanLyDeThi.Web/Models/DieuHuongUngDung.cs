using System;
using System.Collections.Generic;

namespace QuanLyDeThi.Web.Models;

public record MucDieuHuong(string Ten, string MoTa, string Controller, string Action, string Nut, string BieuTuong, string Mau);

public static class DieuHuongUngDung
{
    public static List<MucDieuHuong> LayChucNang(string? vaiTro)
    {
        var ds = new List<MucDieuHuong>();
        switch (vaiTro)
        {
            case "GiaoVien":
                ds.Add(new("Thư viện bài", "Soạn bài theo môn, chương và mức độ rồi gửi duyệt.", "BaiThuVien", "Index", "Bài của tôi", "book", "green"));
                ds.Add(new("Tra cứu bài", "Tìm nhanh bài, xem phản hồi và tiếp tục công việc của bạn.", "TraCuu", "Bai", "Tra cứu bài", "search", "blue"));
                break;
            case "TruongBoMon":
                ds.Add(new("Môn được giao", "Xem danh sách môn được quản trị viên phân công.", "MonHoc", "Index", "Môn học", "book", "green"));
                ds.Add(new("Phân công giáo viên", "Giao hoặc thu hồi quyền giáo viên theo môn bạn phụ trách.", "PhanCongMonHoc", "Index", "Phân công môn", "users", "blue"));
                ds.Add(new("Quản lý chương", "Thiết lập các chương theo đề cương môn học.", "Chuong", "Index", "Quản lý chương", "layers", "blue"));
                ds.Add(new("Duyệt bài thư viện", "Kiểm tra nội dung, chương và mức độ của bài được gửi duyệt.", "DuyetBai", "Index", "Bài chờ duyệt", "check", "amber"));
                ds.Add(new("Tra cứu thư viện", "Tìm bài và xem phản hồi trong phạm vi bộ môn.", "TraCuu", "Bai", "Tra cứu bài", "search", "purple"));
                break;
            case "KhaoThi":
                ds.Add(new("Tạo đề ngẫu nhiên", "Chọn số bài từng chương và mức độ từ thư viện đã duyệt.", "DeThi", "Index", "Tạo đề", "shuffle", "green"));
                ds.Add(new("Đề của tôi", "Phân bổ điểm, chốt đề và mở bản in đề hoặc đáp án.", "DeThi", "DanhSach", "Mở danh sách", "file", "blue"));
                ds.Add(new("Tra cứu đề", "Tìm đề của bạn theo môn, trạng thái và ngày tạo.", "TraCuu", "De", "Tra cứu đề", "search", "purple"));
                break;
            case "QuanTriVien":
                ds.Add(new("Quản lý tài khoản", "Tạo tài khoản, gán vai trò, bộ môn và quản lý trạng thái.", "QuanTriTaiKhoan", "Index", "Tài khoản", "users", "green"));
                ds.Add(new("Quản lý bộ môn", "Cập nhật danh sách bộ môn và kiểm tra dữ liệu tham chiếu.", "BoMon", "Index", "Bộ môn", "building", "blue"));
                ds.Add(new("Quản lý môn học", "Tạo và cập nhật danh mục môn học.", "MonHoc", "Index", "Môn học", "book", "purple"));
                ds.Add(new("Phân công trưởng bộ môn", "Chỉ định trưởng bộ môn cho từng môn học.", "PhanCongMonHoc", "Index", "Phân công môn", "users", "amber"));
                ds.Add(new("Quản lý chương", "Quản lý chương kiến thức của các môn trong hệ thống.", "Chuong", "Index", "Quản lý chương", "layers", "purple"));
                break;
        }
        if (ds.Count > 0)
        {
            ds.Add(new("Lịch sử xử lý", "Theo dõi các thao tác và phản hồi trong phạm vi của bạn.", "LichSu", "Index", "Xem lịch sử", "history", "amber"));
            ds.Add(new("Báo cáo thống kê", "Xem số lượng bài, đề và trạng thái theo môn và ngày tạo.", "BaoCao", "Index", "Xem báo cáo", "chart", "purple"));
        }
        return ds;
    }

    public static bool DangChon(MucDieuHuong muc, string controller, string action)
    {
        if (!string.Equals(muc.Controller, controller, StringComparison.OrdinalIgnoreCase)) return false;
        if (controller.Equals("TraCuu", StringComparison.OrdinalIgnoreCase))
            return action.StartsWith(muc.Action, StringComparison.OrdinalIgnoreCase);
        if (controller.Equals("DeThi", StringComparison.OrdinalIgnoreCase))
            return muc.Action == "Index" ? action.Equals("Index", StringComparison.OrdinalIgnoreCase)
                : !action.Equals("Index", StringComparison.OrdinalIgnoreCase);
        return true;
    }
}
