using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.LopCommand.DeleteLop;

public sealed record DeleteLopCommand(Guid Id) : IRequest;

public sealed class DeleteLopCommandValidator : AbstractValidator<DeleteLopCommand>
{
    public DeleteLopCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class DeleteLopCommandHandler(ILopService service, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteLopCommand>
{
    public async Task Handle(DeleteLopCommand request, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(Lop), request.Id);
        if (await service.HasGhiDanhAsync(request.Id, ct))
        {
            throw new ResourceConflictException("Lớp vẫn còn bản ghi ghi danh.");
        }

        service.Remove(entity);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
