using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;

namespace QuanLyThieuNhi.Application.Queries.Lop;

public sealed record ListAttendanceClasses(Guid ActorId, Guid? YearId) : IRequest<IReadOnlyList<OpsCatalogClass>>;

internal sealed class ListAttendanceClassesHandler(IAttendanceCatalogReader reader)
    : IRequestHandler<ListAttendanceClasses, IReadOnlyList<OpsCatalogClass>>
{
    public Task<IReadOnlyList<OpsCatalogClass>> Handle(ListAttendanceClasses request, CancellationToken ct) =>
        reader.ClassesAsync(request.ActorId, request.YearId, ct);
}
