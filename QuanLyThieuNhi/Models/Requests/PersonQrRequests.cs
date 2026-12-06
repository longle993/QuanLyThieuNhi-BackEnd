using Microsoft.AspNetCore.Mvc;
using MediatR;
using QuanLyThieuNhi.Application.Commands.QrCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Qr;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class PersonQrRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<string> ToReadRequest(QrPersonKind kind) => new GetPersonQrCodeQuery(kind, Id);

    public IRequest ToIssueRequest(QrPersonKind kind) => new IssuePersonQrCodeCommand(kind, Id);

    public IRequest ToRotateRequest(QrPersonKind kind) => new RotatePersonQrCodeCommand(kind, Id);
}

public sealed class RosterPersonRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromRoute(Name = "personType")]
    public required string PersonType { get; init; }

    [FromRoute(Name = "personId")]
    public Guid PersonId { get; init; }

    public IRequest<string> ToReadCardRequest(QrPersonKind kind) => new GetPersonQrCodeQuery(kind, PersonId);

    public IRequest ToIssueCardRequest(QrPersonKind kind) => new IssuePersonQrCodeCommand(kind, PersonId);
}

public sealed record RequestResolvePersonQr(string Code, Guid? NamHocId) : IRawApiRequest<QrOwner>
{
    public IRequest<QrOwner> ToRequest() => new ResolvePersonQrQuery(Code, NamHocId);

    public IRequest<QrScanDto> ToDetailsRequest(QrOwner owner) => new GetQrScanDetailsQuery(owner, NamHocId);
}
