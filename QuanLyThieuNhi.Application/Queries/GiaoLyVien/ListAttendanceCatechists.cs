using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;

namespace QuanLyThieuNhi.Application.Queries.GiaoLyVien;

public sealed record ListAttendanceCatechists(Guid ActorId, Guid YearId, Guid ClassId, DateOnly? OnDate) : IRequest<IReadOnlyList<OpsCatalogPerson>>;

internal sealed class ListAttendanceCatechistsHandler(IAttendanceCatalogReader reader)
    : IRequestHandler<ListAttendanceCatechists, IReadOnlyList<OpsCatalogPerson>>
{
    public Task<IReadOnlyList<OpsCatalogPerson>> Handle(ListAttendanceCatechists request, CancellationToken ct) =>
        reader.CatechistsAsync(request.ActorId, request.YearId, request.ClassId, request.OnDate, ct);
}
