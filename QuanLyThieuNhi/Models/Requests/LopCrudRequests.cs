using QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Commands.LopCommand;
using QuanLyThieuNhi.Application.Commands.LopCommand.UpdateLop;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Lop;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class RequestGetLopList : IApiRequest<IReadOnlyList<LopDto>>
{
    [FromQuery(Name = "namHocId")]
    public Guid? NamHocId { get; init; }

    public IRequest<IReadOnlyList<LopDto>> ToRequest() => new GetLopListQuery(NamHocId);
}

public record RequestCreateLopDto(string TenLop, PhanNganh PhanNganh, Guid NamHocId) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateLopCommand(PhanNganh, TenLop, NamHocId);
}

public sealed record UpdateLopBody(string TenLop, PhanNganh PhanNganh, Guid? NamHocId);

public sealed class UpdateLopRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required UpdateLopBody Body { get; init; }

    public IRequest ToRequest() => new UpdateLopCommand(Id, Body.PhanNganh, Body.TenLop, Body.NamHocId);
}

public sealed class RequestDeleteLop : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() => new DeleteLopCatalogCommand([Id], MissingAsNotFound: true);
}

public sealed class RequestGetLopById : IApiRequest<LopDto?>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<LopDto?> ToRequest() =>
        new GetLopByIdQuery(Id);
}

public sealed class PreviewLopDeleteRequest : CatalogDeleteRequest, IRawApiRequest<CatalogDeletePreview>
{
    public IRequest<CatalogDeletePreview> ToRequest() => new PreviewLopDeleteCommand(Body.Ids);
}

public sealed class DeleteLopBulkRequest : CatalogDeleteRequest, IApiRequest
{
    public IRequest ToRequest() => new DeleteLopCatalogCommand(Body.Ids);
}

public sealed class ListAttendanceClassesRequest : IActorApiRequest<IReadOnlyList<OpsCatalogClass>>
{
    [FromQuery(Name = "yearId")]
    public Guid? YearId { get; init; }

    public IRequest<IReadOnlyList<OpsCatalogClass>> ToRequest(Guid actorId) => new ListAttendanceClasses(actorId, YearId);
}
