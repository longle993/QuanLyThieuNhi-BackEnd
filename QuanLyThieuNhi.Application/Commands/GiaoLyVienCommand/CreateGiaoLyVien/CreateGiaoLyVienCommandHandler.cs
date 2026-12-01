using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AddGiaoLyVien
{
    public sealed class CreateGiaoLyVienCommandHandler (IGiaoLyVienService service, IUnitOfWork unitOfWork) : IRequestHandler<CreateGiaoLyVienCommand, Guid>
    {
        
        public async Task<Guid> Handle(CreateGiaoLyVienCommand request, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var giaoLyVien = new GiaoLyVien
            {
                TenThanh = request.TenThanh,
                HoTenDem = request.HoTenDem,
                Ten = request.Ten,
                NgaySinh = request.NgaySinh,
                GioiTinh = request.GioiTinh,
                CreatedAt = now,
                UpdatedAt = now
            };

            await unitOfWork.SaveSerializableAsync(async ct =>
            {
                if (await service.AnyAsync(x => x.TenThanh == request.TenThanh
                    && x.HoTenDem == request.HoTenDem && x.Ten == request.Ten, ct))
                {
                    throw new AlreadyExistsException($"Giáo lý viên {request.TenThanh} {request.HoTenDem} {request.Ten} đã tồn tại.");
                }

                service.Add(giaoLyVien);
            }, cancellationToken);
            return giaoLyVien.Id;
        }
    }
}
