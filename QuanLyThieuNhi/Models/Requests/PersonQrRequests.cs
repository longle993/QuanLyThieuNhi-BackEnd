using MediatR;
using QuanLyThieuNhi.Application.Commands.QrCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Qr;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestIssuePersonQrCode(QrPersonKind Kind, Guid PersonId) : IApiRequest
{
    public IRequest ToRequest() => new IssuePersonQrCodeCommand(Kind, PersonId);
}

public sealed record RequestRotatePersonQrCode(QrPersonKind Kind, Guid PersonId) : IApiRequest
{
    public IRequest ToRequest() => new RotatePersonQrCodeCommand(Kind, PersonId);
}

public sealed record RequestGetPersonQrCode(QrPersonKind Kind, Guid PersonId) : IApiRequest<string>
{
    public IRequest<string> ToRequest() => new GetPersonQrCodeQuery(Kind, PersonId);
}

public sealed record RequestResolvePersonQr(string Code, Guid? NamHocId) : IApiRequest<QrOwner>
{
    public IRequest<QrOwner> ToRequest() => new ResolvePersonQrQuery(Code, NamHocId);
}
