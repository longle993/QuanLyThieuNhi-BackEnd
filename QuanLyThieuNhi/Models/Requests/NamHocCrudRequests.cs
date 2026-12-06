using Microsoft.AspNetCore.Mvc;
using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Commands.NamHocCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Application.Queries.NamHoc;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestGetNamHocList : IApiRequest<IReadOnlyList<NamHocDto>>
{
    public IRequest<IReadOnlyList<NamHocDto>> ToRequest() => new GetNamHocListQuery();
}

public sealed class RequestGetNamHocById : IApiRequest<NamHocDto>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<NamHocDto> ToRequest() => new GetNamHocByIdQuery(Id);
}

public sealed record RequestCreateNamHoc(string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateNamHocCommand(TenNamHoc, TuNgay, DenNgay);
}

public sealed record UpdateNamHocBody(string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay);

public sealed class UpdateNamHocRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required UpdateNamHocBody Body { get; init; }

    public IRequest ToRequest() => new UpdateNamHocCommand(Id, Body.TenNamHoc, Body.TuNgay, Body.DenNgay);
}

public sealed class RequestDeleteNamHoc : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() => new DeleteNamHocCatalogCommand([Id], MissingAsNotFound: true);
}

public sealed class PreviewNamHocDeleteRequest : CatalogDeleteRequest, IRawApiRequest<CatalogDeletePreview>
{
    public IRequest<CatalogDeletePreview> ToRequest() => new PreviewNamHocDeleteCommand(Body.Ids);
}

public sealed class DeleteNamHocBulkRequest : CatalogDeleteRequest, IApiRequest
{
    public IRequest ToRequest() => new DeleteNamHocCatalogCommand(Body.Ids);
}

public sealed class ListAttendanceYearsRequest : IActorApiRequest<IReadOnlyList<AndroidYear>>
{
    public IRequest<IReadOnlyList<AndroidYear>> ToRequest(Guid actorId) => new ListAttendanceYears(actorId);
}
