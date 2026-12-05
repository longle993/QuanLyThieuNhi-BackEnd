using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Models.Dtos
{
    public record AccountDto(
        Guid Id,
        string? UserName,
        string? Email,
        string? PhoneNumber,
        Guid? GiaoLyVienId
    );
}
