using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using FluentValidation;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop
{
    public record CreateLopCommand(PhanNganh PhanNganh, string TenLop, Guid NamHocId) : IRequest<Guid>;
    public sealed class CreateLopCommandValidator : AbstractValidator<CreateLopCommand>
    {
        public CreateLopCommandValidator()
        {
            RuleFor(x => x.TenLop).NotEmpty().MaximumLength(50);
            RuleFor(x => x.PhanNganh).IsInEnum();
            RuleFor(x => x.NamHocId).NotEmpty();
        }
    }

    public class CreateLopCommandHandler(ILopService service, INamHocService namHocService, IUnitOfWork unitOfWork)
        : IRequestHandler<CreateLopCommand, Guid>
    {
        public async Task<Guid> Handle(CreateLopCommand request, CancellationToken cancellationToken)
        {
            if (!await namHocService.ExistsAsync(request.NamHocId, cancellationToken))
            {
                throw new NotFoundException(nameof(NamHoc), request.NamHocId);
            }

            if (await service.AnyAsync(x => x.NamHocId == request.NamHocId && x.TenLop == request.TenLop
                && x.PhanNganh == request.PhanNganh, cancellationToken))
            {
                throw new AlreadyExistsException($"Lớp '{request.TenLop}' đã tồn tại trong phân ngành và năm học này.");
            }

            var now = DateTime.UtcNow;
            var lop = new Lop()
            {
                TenLop = request.TenLop,
                PhanNganh = request.PhanNganh,
                NamHocId = request.NamHocId,
                CreatedAt = now,
                UpdatedAt = now
            };
            service.Add(lop);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return lop.Id;

        }
    }
}
