using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Extensions;

public static class PhanNganhExtensions
{
    public static string ToDisplayName(this PhanNganh phanNganh)
    {
        return phanNganh switch
        {
            PhanNganh.ChienCon => "Chiên Con",
            PhanNganh.AuNhi => "Ấu Nhi",
            PhanNganh.ThieuNhi => "Thiếu Nhi",
            PhanNganh.NghiaSi => "Nghĩa Sĩ",
            PhanNganh.HiepSi => "Hiệp Sĩ",
            _ => "Không xác định"
        };
    }
}
