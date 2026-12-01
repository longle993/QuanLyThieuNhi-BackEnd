using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Exceptions;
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
        public Task Handle(UpdateGiaoLyVienCommand request, CancellationToken cancellationToken) =>
            unitOfWork.SaveSerializableAsync(async ct =>
            {
                var giaoLyVien = await service.GetByIdAsync(request.Id, ct)
                    ?? throw new NotFoundException(nameof(GiaoLyVien), request.Id);

                if ((giaoLyVien.TenThanh != request.TenThanh || giaoLyVien.HoTenDem != request.HoTenDem || giaoLyVien.Ten != request.Ten)
                    && await service.AnyAsync(x => x.Id != request.Id && x.TenThanh == request.TenThanh
                        && x.HoTenDem == request.HoTenDem && x.Ten == request.Ten, ct))
                {
                    throw new AlreadyExistsException($"Giáo lý viên {request.TenThanh} {request.HoTenDem} {request.Ten} đã tồn tại.");
                }

                giaoLyVien.TenThanh = request.TenThanh;
                giaoLyVien.HoTenDem = request.HoTenDem;
                giaoLyVien.Ten = request.Ten;
                giaoLyVien.GioiTinh = request.GioiTinh;
                giaoLyVien.NgaySinh = request.NgaySinh;
                giaoLyVien.UpdatedAt = DateTime.UtcNow;
            }, cancellationToken);
    }
}
