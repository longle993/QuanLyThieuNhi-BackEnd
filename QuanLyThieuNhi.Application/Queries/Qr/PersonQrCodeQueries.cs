using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.Qr;

public sealed record GetPersonQrCodeQuery(QrPersonKind Kind, Guid PersonId) : IRequest<string>;

public sealed record ResolvePersonQrQuery(string Code, Guid? NamHocId) : IRequest<QrOwner>;

public sealed class GetPersonQrCodeQueryValidator : AbstractValidator<GetPersonQrCodeQuery>
{
    public GetPersonQrCodeQueryValidator()
    {
        RuleFor(x => x.Kind).IsInEnum();
        RuleFor(x => x.PersonId).NotEmpty();
    }
}

public sealed class ResolvePersonQrQueryValidator : AbstractValidator<ResolvePersonQrQuery>
{
    public ResolvePersonQrQueryValidator()
    {
        RuleFor(x => x.Code).Cascade(CascadeMode.Stop).NotEmpty().Length(PersonQrCode.CodeLength)
            .Must(code => code.All(c => c is >= '0' and <= '9' or >= 'A' and <= 'F'))
            .WithMessage("Mã QR không hợp lệ.");
        RuleFor(x => x.NamHocId).NotEqual(Guid.Empty);
    }
}

internal sealed class PersonQrCodeQueryHandler(IPersonQrCodeService service)
    : IRequestHandler<GetPersonQrCodeQuery, string>, IRequestHandler<ResolvePersonQrQuery, QrOwner>
{
    public async Task<string> Handle(GetPersonQrCodeQuery request, CancellationToken ct) =>
        await service.GetCodeAsync(request.Kind, request.PersonId, ct)
            ?? throw new NotFoundException("Chưa cấp mã QR.");

    public async Task<QrOwner> Handle(ResolvePersonQrQuery request, CancellationToken ct) =>
        await service.FindOwnerAsync(request.Code, ct)
            ?? throw new NotFoundException("Không tìm thấy mã QR.");
}
