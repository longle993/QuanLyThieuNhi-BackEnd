using Microsoft.AspNetCore.Mvc;
using MediatR;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GhiDanh;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class RequestGetGhiDanhList : IApiRequest<IReadOnlyList<GhiDanhDto>>
{
    [FromQuery(Name = "namHocId")]
    public Guid? NamHocId { get; init; }

    [FromQuery(Name = "lopId")]
    public Guid? LopId { get; init; }

    [FromQuery(Name = "thieuNhiId")]
    public Guid? ThieuNhiId { get; init; }

    public IRequest<IReadOnlyList<GhiDanhDto>> ToRequest() => new GetGhiDanhListQuery(NamHocId, LopId, ThieuNhiId);
}

public sealed class RequestGetGhiDanhById : IApiRequest<GhiDanhDto>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<GhiDanhDto> ToRequest() => new GetGhiDanhByIdQuery(Id);
}

public sealed record RequestCreateGhiDanh(Guid ThieuNhiId, Guid LopId, Guid NamHocId) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateGhiDanhCommand(ThieuNhiId, LopId, NamHocId);
}

public sealed record UpdateGhiDanhBody(Guid LopId);

public sealed class UpdateGhiDanhRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required UpdateGhiDanhBody Body { get; init; }

    public IRequest ToRequest() => new UpdateGhiDanhCommand(Id, Body.LopId);
}

public sealed class RequestDeleteGhiDanh : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() => new DeleteGhiDanhCommand(Id);
}
