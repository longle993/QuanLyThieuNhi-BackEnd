using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;

namespace QuanLyThieuNhi.Application.Queries.ThieuNhi;

public sealed record ListAttendanceStudents(Guid ActorId, Guid YearId, Guid ClassId, DateOnly? OnDate) : IRequest<IReadOnlyList<OpsCatalogPerson>>;

internal sealed class ListAttendanceStudentsHandler(IAttendanceCatalogReader reader)
    : IRequestHandler<ListAttendanceStudents, IReadOnlyList<OpsCatalogPerson>>
{
    public Task<IReadOnlyList<OpsCatalogPerson>> Handle(ListAttendanceStudents request, CancellationToken ct) =>
        reader.StudentsAsync(request.ActorId, request.YearId, request.ClassId, request.OnDate, ct);
}
