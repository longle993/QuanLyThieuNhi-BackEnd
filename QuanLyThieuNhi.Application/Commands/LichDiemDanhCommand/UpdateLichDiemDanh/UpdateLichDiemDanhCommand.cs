using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.LichDiemDanhCommand;

public sealed record UpdateLichDiemDanhCommand(Guid Id, DateOnly Ngay, TimeOnly GioTu, TimeOnly GioDen,
    bool IsGiaoLyVien, bool IsThieuNhi) : IRequest;

public sealed class UpdateLichDiemDanhCommandValidator : AbstractValidator<UpdateLichDiemDanhCommand>
{
    public UpdateLichDiemDanhCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.GioDen).GreaterThan(x => x.GioTu);
        RuleFor(x => x).Must(x => x.IsGiaoLyVien || x.IsThieuNhi).WithMessage("Phải chọn ít nhất một đối tượng.");
    }
}

internal sealed partial class LichDiemDanhCommandHandler : IRequestHandler<UpdateLichDiemDanhCommand>
{
    public Task Handle(UpdateLichDiemDanhCommand request, CancellationToken ct) =>
        unitOfWork.SaveSerializableAsync(async token =>
        {
            var item = await FindAsync(request.Id, token);
            await EnsureNoOverlapAsync([request.Ngay], request.GioTu, request.GioDen, request.Id, token);
            item.Update(request.Ngay, request.GioTu, request.GioDen, request.IsGiaoLyVien, request.IsThieuNhi, DateTime.UtcNow);
        }, ct);

    private async Task<LichDiemDanh> FindAsync(Guid id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct) ?? throw new NotFoundException("Lịch điểm danh", id);
}
