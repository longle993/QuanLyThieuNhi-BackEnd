using FluentValidation;
using MediatR;

namespace QuanLyThieuNhi.Application.Commands.LichDiemDanhCommand;

public sealed record DeleteLichDiemDanhCommand(Guid Id) : IRequest;

public sealed class DeleteLichDiemDanhCommandValidator : AbstractValidator<DeleteLichDiemDanhCommand>
{
    public DeleteLichDiemDanhCommandValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed partial class LichDiemDanhCommandHandler : IRequestHandler<DeleteLichDiemDanhCommand>
{
    public async Task Handle(DeleteLichDiemDanhCommand request, CancellationToken ct)
    {
        service.Remove(await FindAsync(request.Id, ct));
        await unitOfWork.SaveChangesAsync(ct);
    }
}
