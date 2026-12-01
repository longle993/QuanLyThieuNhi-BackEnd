using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.DeleteGiaoLyVien;

public sealed record DeleteGiaoLyVienCommand(Guid Id) : IRequest;

public sealed class DeleteGiaoLyVienCommandValidator : AbstractValidator<DeleteGiaoLyVienCommand>
{
    public DeleteGiaoLyVienCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class DeleteGiaoLyVienCommandHandler(IGiaoLyVienService service, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteGiaoLyVienCommand>
{
    public async Task Handle(DeleteGiaoLyVienCommand request, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(GiaoLyVien), request.Id);
        if (await service.HasLinkedAccountAsync(request.Id, ct))
        {
            throw new ResourceConflictException("Giáo lý viên đã gắn với tài khoản.");
        }

        service.Remove(entity);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
