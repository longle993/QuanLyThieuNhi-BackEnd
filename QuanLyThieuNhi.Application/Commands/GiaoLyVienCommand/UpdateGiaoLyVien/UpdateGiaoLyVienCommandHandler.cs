using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.UpdateGiaoLyVien
{
    public record UpdateGiaoLyVienCommand(Guid Id, string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh, Gender GioiTinh) : IRequest;
    internal class UpdateGiaoLyVienCommandHandler(IGiaoLyVienService service, IUnitOfWork unitOfWork) : IRequestHandler<UpdateGiaoLyVienCommand>
    {
        public async Task Handle(UpdateGiaoLyVienCommand request, CancellationToken cancellationToken)
        {
            var giaoLyVien = await service.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException(nameof(GiaoLyVien), request.Id);

            giaoLyVien.TenThanh = request.TenThanh;
            giaoLyVien.HoTenDem = request.HoTenDem;
            giaoLyVien.Ten = request.Ten;
            giaoLyVien.GioiTinh = request.GioiTinh;
            giaoLyVien.NgaySinh = request.NgaySinh;
            giaoLyVien.UpdatedAt = DateTime.UtcNow;

            await unitOfWork.SaveChangesAsync(cancellationToken);

        }
    }
}
