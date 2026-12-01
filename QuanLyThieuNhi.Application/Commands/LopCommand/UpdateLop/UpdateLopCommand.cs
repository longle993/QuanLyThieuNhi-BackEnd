using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.LopCommand.UpdateLop;

public sealed record UpdateLopCommand(Guid Id, PhanNganh PhanNganh, string TenLop, Guid? NamHocId = null) : IRequest;

public sealed class UpdateLopCommandValidator : AbstractValidator<UpdateLopCommand>
{
    public UpdateLopCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TenLop).NotEmpty().MaximumLength(50);
        RuleFor(x => x.PhanNganh).IsInEnum();
        RuleFor(x => x.NamHocId).NotEqual(Guid.Empty);
    }
}

internal sealed class UpdateLopCommandHandler(ILopService service, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateLopCommand>
{
    public async Task Handle(UpdateLopCommand request, CancellationToken ct)
    {
        var lop = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(Lop), request.Id);
        if (request.NamHocId is { } namHocId && namHocId != lop.NamHocId)
        {
            throw new ResourceConflictException("Năm học của lớp không thể thay đổi.");
        }

        if ((lop.TenLop != request.TenLop || lop.PhanNganh != request.PhanNganh)
            && await service.AnyAsync(x => x.NamHocId == lop.NamHocId && x.Id != request.Id
                && x.TenLop == request.TenLop && x.PhanNganh == request.PhanNganh, ct))
        {
            throw new AlreadyExistsException($"Lớp '{request.TenLop}' đã tồn tại trong phân ngành và năm học này.");
        }

        lop.TenLop = request.TenLop;
        lop.PhanNganh = request.PhanNganh;
        lop.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }
}
