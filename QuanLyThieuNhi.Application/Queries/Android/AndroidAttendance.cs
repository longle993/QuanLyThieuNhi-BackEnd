using MediatR;

namespace QuanLyThieuNhi.Application.Queries.Android;

public sealed record AndroidSessions(Guid ActorId, DateOnly From, DateOnly Until, Guid? YearId, Guid? ClassId)
    : IRequest<AndroidItems<AndroidAttendanceSession>>;
public sealed record AndroidStudentRoster(Guid ActorId, Guid SessionId) : IRequest<AndroidRoster>;
public sealed record AndroidCatechistRoster(Guid ActorId, Guid SessionId) : IRequest<AndroidItems<AndroidCatechistRow>>;

public sealed record AndroidAttendanceSession(Guid Id, Guid ClassRoomId, string ClassName, Guid YearId, DateOnly Date,
    DateTimeOffset OpensAtUtc, DateTimeOffset ClosesAtUtc, bool StudentAttendanceEnabled, bool CatechistAttendanceEnabled,
    bool Cancelled, string Status, Guid Version, int PresentCount, int StudentCount, int CatechistPresentCount, int CatechistCount)
{
    public int Expected => StudentCount;
    public int Present => PresentCount;
    public int Missing => StudentCount - PresentCount;
}

public sealed record AndroidRoster(AndroidAttendanceSession Session, IReadOnlyList<AndroidStudentRow> Items);
public sealed record AndroidStudentRow(Guid StudentId, string Code, string FullName, string SaintName, string FamilyName,
    string GivenName, bool Present, Guid? RecordId, DateTimeOffset? RecordedAtUtc, DateTimeOffset? CheckedOutAtUtc, Guid? Version);
public sealed record AndroidCatechistRow(Guid Id, string Code, string FullName, string SaintName, string FamilyName, string GivenName,
    AndroidCatechistRecord? Record);
public sealed record AndroidCatechistRecord(Guid Id, DateTimeOffset CheckedInAtUtc, DateTimeOffset? CheckedOutAtUtc, Guid Version);

public interface IAndroidAttendanceQueries
{
    Task<AndroidItems<AndroidAttendanceSession>> ListAsync(AndroidSessions request, CancellationToken ct);
    Task<AndroidRoster> StudentsAsync(Guid actorId, Guid sessionId, CancellationToken ct);
    Task<AndroidItems<AndroidCatechistRow>> CatechistsAsync(Guid actorId, Guid sessionId, CancellationToken ct);
}

internal sealed class AndroidAttendanceQueriesHandler(IAndroidAttendanceQueries service)
    : IRequestHandler<AndroidSessions, AndroidItems<AndroidAttendanceSession>>, IRequestHandler<AndroidStudentRoster, AndroidRoster>,
        IRequestHandler<AndroidCatechistRoster, AndroidItems<AndroidCatechistRow>>
{
    public Task<AndroidItems<AndroidAttendanceSession>> Handle(AndroidSessions request, CancellationToken ct) => service.ListAsync(request, ct);
    public Task<AndroidRoster> Handle(AndroidStudentRoster request, CancellationToken ct) => service.StudentsAsync(request.ActorId, request.SessionId, ct);
    public Task<AndroidItems<AndroidCatechistRow>> Handle(AndroidCatechistRoster request, CancellationToken ct) =>
        service.CatechistsAsync(request.ActorId, request.SessionId, ct);
}
