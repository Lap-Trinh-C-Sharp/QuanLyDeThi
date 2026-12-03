using System.Data;
using QuanLyDeThi.DAL;

namespace QuanLyDeThi.BLL;

public sealed class PhanCongMonHocService(PhanCongMonHocRepository repository)
{
    public DataTable LayMonDuocGiao(int nguoiDungId, string vaiTro)
        => repository.LayMonDuocGiao(nguoiDungId, vaiTro);

    public bool CoQuyen(int nguoiDungId, string vaiTro, int monHocId)
        => nguoiDungId > 0 && monHocId > 0 && repository.CoQuyen(nguoiDungId, vaiTro, monHocId);

    public bool CoQuyenBai(int nguoiDungId, string vaiTro, int baiId)
        => nguoiDungId > 0 && baiId > 0 && repository.CoQuyenBai(nguoiDungId, vaiTro, baiId);

    public DataTable LayTaiKhoanDuocPhanCong(int? boMonId, string vaiTro)
        => repository.LayTaiKhoanDuocPhanCong(boMonId, vaiTro);

    public DataTable LayMonHocDePhanCong(int? boMonId, int? truongBoMonId)
        => repository.LayMonHocDePhanCong(boMonId, truongBoMonId);

    public DataTable LayPhanCong(int actorId, string actorRole, int? boMonId)
        => repository.LayPhanCong(actorId, actorRole, boMonId);

    public string? CapNhat(int actorId, string actorRole, int targetId, int monHocId, bool dangHoatDong)
    {
        if (actorId <= 0 || targetId <= 0 || monHocId <= 0)
            return "Hãy chọn tài khoản và môn học hợp lệ.";
        if (actorRole is not ("QuanTriVien" or "TruongBoMon"))
            return "Vai trò hiện tại không được phép phân công.";
        return repository.CapNhat(actorId, actorRole, targetId, monHocId, dangHoatDong);
    }
}
