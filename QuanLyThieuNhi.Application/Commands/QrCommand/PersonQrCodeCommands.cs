using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.QrCommand;

public sealed record IssuePersonQrCodeCommand(QrPersonKind Kind, Guid PersonId) : IRequest;
public sealed record RotatePersonQrCodeCommand(QrPersonKind Kind, Guid PersonId) : IRequest;

public sealed class IssuePersonQrCodeCommandValidator : AbstractValidator<IssuePersonQrCodeCommand>
{
    public IssuePersonQrCodeCommandValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.PersonId).NotEmpty();
    }
}

public sealed class RotatePersonQrCodeCommandValidator : AbstractValidator<RotatePersonQrCodeCommand>
{
    public RotatePersonQrCodeCommandValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.PersonId).NotEmpty();
    }
}

internal sealed class PersonQrCodeCommandHandler(IPersonQrCodeService service, IUnitOfWork unitOfWork)
    : IRequestHandler<IssuePersonQrCodeCommand>, IRequestHandler<RotatePersonQrCodeCommand>
{
    public Task Handle(IssuePersonQrCodeCommand request, CancellationToken cancellationToken) =>
        unitOfWork.SaveSerializableAsync(async ct =>
        {
            if (await service.GetAsync(request.Kind, request.PersonId, ct) is not null)
            {
                return;
            }
            if (!await service.PersonExistsAsync(request.Kind, request.PersonId, ct))
            {
                throw new NotFoundException(request.Kind.ToString(), request.PersonId);
            }

            var now = DateTime.UtcNow;
            service.Add(new PersonQrCode
            {
                GiaoLyVienId = request.Kind == QrPersonKind.GiaoLyVien ? request.PersonId : null,
                ThieuNhiId = request.Kind == QrPersonKind.ThieuNhi ? request.PersonId : null,
                Code = GenerateCode(),
                CreatedAt = now,
                UpdatedAt = now
            });
        }, cancellationToken);

    public async Task Handle(RotatePersonQrCodeCommand request, CancellationToken ct)
    {
        var qrCode = await service.GetAsync(request.Kind, request.PersonId, ct)
            ?? throw new NotFoundException("Chưa cấp mã QR.");

        string replacement;
        do
        {
            replacement = GenerateCode();
        }
        while (replacement == qrCode.Code);

        qrCode.Code = replacement;
        qrCode.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(ct);
    }

    private static string GenerateCode() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(PersonQrCode.CodeLength / 2));
}
