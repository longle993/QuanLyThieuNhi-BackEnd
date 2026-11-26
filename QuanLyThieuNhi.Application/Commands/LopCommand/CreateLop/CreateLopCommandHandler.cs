using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop
{
    public record CreateLopCommand(PhanNganh PhanNganh, string TenLop) : IRequest<Guid>;
    public class CreateLopCommandHandler(ILopService service, IUnitOfWork unitOfWork) : IRequestHandler<CreateLopCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLopCommand request, CancellationToken cancellationToken)
        {
            var isDuplicate = await service.AnyAsync(x => x.TenLop == request.TenLop && x.PhanNganh == request.PhanNganh, cancellationToken);
            if (isDuplicate)
            {
                throw new AlreadyExistsException($"Lớp '{request.TenLop}' đã tồn tại trong phân ngành này.");
            }
            
            var now = DateTime.UtcNow;
            var lop = new Lop()
            {
                TenLop = request.TenLop,
                PhanNganh = request.PhanNganh,
                CreatedAt = now,
                UpdatedAt = now
            };
            service.Add(lop);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return lop.Id;

        }
    }
}
