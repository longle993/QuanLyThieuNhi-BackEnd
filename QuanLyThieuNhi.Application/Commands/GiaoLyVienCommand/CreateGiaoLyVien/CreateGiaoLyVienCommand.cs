using MediatR;
using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AddGiaoLyVien
{
    public record CreateGiaoLyVienCommand(
        string TenThanh,
        string HoTenDem,
        string Ten,
        DateOnly NgaySinh,
        Gender GioiTinh
    ) : IRequest<Guid>;
}
