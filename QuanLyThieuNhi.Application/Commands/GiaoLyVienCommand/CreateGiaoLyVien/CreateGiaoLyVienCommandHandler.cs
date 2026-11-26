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
            var isDuplicate = await service.AnyAsync(x => x.TenThanh == request.TenThanh && x.HoTenDem == request.HoTenDem && x.Ten == request.Ten, cancellationToken);
            if (isDuplicate)
            {
                throw new AlreadyExistsException($"Giáo lý viên {request.TenThanh} {request.HoTenDem} {request.Ten} đã tồn tại.");
            }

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

            service.Add(giaoLyVien);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return giaoLyVien.Id;
        }
    }
}
