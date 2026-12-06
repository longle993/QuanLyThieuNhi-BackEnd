using MediatR;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Queries.Android;

namespace QuanLyThieuNhi.Application.Queries.NamHoc;

public sealed record ListAttendanceYears(Guid ActorId) : IRequest<IReadOnlyList<AndroidYear>>;

internal sealed class ListAttendanceYearsHandler(IAttendanceCatalogReader reader)
    : IRequestHandler<ListAttendanceYears, IReadOnlyList<AndroidYear>>
{
    public Task<IReadOnlyList<AndroidYear>> Handle(ListAttendanceYears request, CancellationToken ct) =>
        reader.YearsAsync(request.ActorId, ct);
}
