using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Models.Dtos
{
    public record RequestUpdateGiaoLyVienDto(
        string TenThanh,
        string HoTenDem,
        string Ten,
        DateOnly NgaySinh,
        Gender GioiTinh
    );
}
