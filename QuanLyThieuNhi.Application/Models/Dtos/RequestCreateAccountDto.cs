using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Models.Dtos
{
    public record RequestCreateAccountDto(
        string UserName,
        string Password,
        string ConfirmPassword,
        string? Email,
        string? PhoneNumber
    );
}
