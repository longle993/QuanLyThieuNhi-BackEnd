using QuanLyThieuNhi.Application.Queries.Android;

namespace QuanLyThieuNhi.Application.Common.Catalog;

public sealed record OpsCatalogClass(Guid Id, Guid YearId, string Name);
public sealed record OpsCatalogPerson(Guid Id, string FullName, string SaintName);

public interface IAttendanceCatalogReader
{
    Task<IReadOnlyList<AndroidYear>> YearsAsync(Guid actorId, CancellationToken ct);
    Task<IReadOnlyList<OpsCatalogClass>> ClassesAsync(Guid actorId, Guid? yearId, CancellationToken ct);
    Task<IReadOnlyList<OpsCatalogPerson>> StudentsAsync(Guid actorId, Guid yearId, Guid classId, DateOnly? onDate, CancellationToken ct);
    Task<IReadOnlyList<OpsCatalogPerson>> CatechistsAsync(Guid actorId, Guid yearId, Guid classId, DateOnly? onDate, CancellationToken ct);
}
