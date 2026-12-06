using Microsoft.AspNetCore.Mvc;
using MediatR;
using QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GhiDanh;
using QuanLyThieuNhi.Application.Queries.ThieuNhi;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class RequestGetThieuNhiList : IApiRequest<IReadOnlyList<ThieuNhiDto>>
{
    [FromQuery(Name = "yearId")]
    public Guid? YearId { get; init; }

    [FromQuery(Name = "classId")]
    public Guid? ClassId { get; init; }

    public IRequest<IReadOnlyList<GhiDanhDto>> ToEnrollmentsRequest() => new GetGhiDanhListQuery(YearId, ClassId);

    public IRequest<IReadOnlyList<ThieuNhiDto>> ToRequest() => new GetThieuNhiListQuery();
}

public sealed class RequestGetThieuNhiById : IApiRequest<ThieuNhiDto>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<ThieuNhiDto> ToRequest() => new GetThieuNhiByIdQuery(Id);
}

public sealed record ThieuNhiBody(
    string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh, Gender GioiTinh,
    Guid LopId, string? SoDienThoaiPhuHuynh);

public sealed class RequestCreateThieuNhi : IApiRequest<Guid>
{
    [FromBody]
    public required ThieuNhiBody Body { get; init; }

    public IRequest<Guid> ToRequest() => new CreateThieuNhiCommand(
        Body.TenThanh, Body.HoTenDem, Body.Ten, Body.NgaySinh, Body.GioiTinh,
        Body.LopId, Body.SoDienThoaiPhuHuynh ?? string.Empty);
}

public sealed class UpdateThieuNhiRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required ThieuNhiBody Body { get; init; }

    public IRequest ToRequest() => new UpdateThieuNhiCommand(
        Id, Body.TenThanh, Body.HoTenDem, Body.Ten, Body.NgaySinh, Body.GioiTinh,
        Body.LopId, Body.SoDienThoaiPhuHuynh ?? string.Empty);
}

public sealed class RequestDeleteThieuNhi : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() => new DeleteThieuNhiCatalogCommand([Id]);
}

public sealed class PreviewThieuNhiDeleteRequest : CatalogDeleteRequest, IRawApiRequest<CatalogDeletePreview>
{
    public IRequest<CatalogDeletePreview> ToRequest() => new PreviewThieuNhiDeleteCommand(Body.Ids);
}

public sealed class DeleteThieuNhiBulkRequest : CatalogDeleteRequest, IApiRequest
{
    public IRequest ToRequest() => new DeleteThieuNhiCatalogCommand(Body.Ids);
}

public sealed class ListAttendanceStudentsRequest : AttendanceClassCatalogRequest, IActorApiRequest<IReadOnlyList<OpsCatalogPerson>>
{
    public IRequest<IReadOnlyList<OpsCatalogPerson>> ToRequest(Guid actorId) =>
        new ListAttendanceStudents(actorId, YearId, ClassId, OnDate);
}
