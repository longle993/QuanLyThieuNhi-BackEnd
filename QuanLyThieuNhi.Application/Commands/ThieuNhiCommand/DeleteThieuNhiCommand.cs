using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;

public sealed record DeleteThieuNhiCommand(Guid Id) : IRequest;

public sealed class DeleteThieuNhiCommandValidator : AbstractValidator<DeleteThieuNhiCommand>
{
    public DeleteThieuNhiCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class DeleteThieuNhiCommandHandler(
    IThieuNhiService service, IGhiDanhService ghiDanhService, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteThieuNhiCommand>
{
    public async Task Handle(DeleteThieuNhiCommand request, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(ThieuNhi), request.Id);
        if (await ghiDanhService.HasChildAsync(request.Id, ct))
        {
            throw new ResourceConflictException("Thiếu nhi vẫn còn bản ghi ghi danh.");
        }

        service.Remove(entity);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
