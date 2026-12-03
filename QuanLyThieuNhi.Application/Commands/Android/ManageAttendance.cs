using MediatR;
using QuanLyThieuNhi.Application.Queries.Android;

namespace QuanLyThieuNhi.Application.Commands.Android;

public sealed record CreateAttendanceSession(Guid YearId, Guid ClassId, DateOnly Date, DateTimeOffset OpensAtUtc,
    DateTimeOffset ClosesAtUtc, bool StudentAttendanceEnabled, bool CatechistAttendanceEnabled) : IRequest<Guid>;
public sealed record GetManagedAttendanceSession(Guid Id) : IRequest<AndroidAttendanceSession>;
public sealed record CancelAttendanceSession(Guid Id) : IRequest;
public sealed record SyncAttendanceRoster(Guid Id) : IRequest;

public sealed record CreateCatechistAssignment(Guid YearId, Guid ClassId, Guid CatechistId, DateOnly FromDate, DateOnly? UntilDate)
    : IRequest<Guid>;
public sealed record GetCatechistAssignment(Guid Id) : IRequest<AndroidAssignment>;
public sealed record DeleteCatechistAssignment(Guid Id) : IRequest;
public sealed record AndroidAssignment(Guid Id, Guid YearId, Guid ClassId, Guid CatechistId, DateOnly FromDate, DateOnly? UntilDate);

public interface IManageAndroidAttendance
{
    Task<Guid> CreateSessionAsync(CreateAttendanceSession request, CancellationToken ct);
    Task<AndroidAttendanceSession> GetSessionAsync(Guid id, CancellationToken ct);
    Task CancelAsync(Guid id, CancellationToken ct);
    Task SyncAsync(Guid id, CancellationToken ct);
    Task<Guid> CreateAssignmentAsync(CreateCatechistAssignment request, CancellationToken ct);
    Task<AndroidAssignment> GetAssignmentAsync(Guid id, CancellationToken ct);
    Task DeleteAssignmentAsync(Guid id, CancellationToken ct);
}

internal sealed class ManageAttendanceHandler(IManageAndroidAttendance service)
    : IRequestHandler<CreateAttendanceSession, Guid>, IRequestHandler<GetManagedAttendanceSession, AndroidAttendanceSession>,
        IRequestHandler<CancelAttendanceSession>, IRequestHandler<SyncAttendanceRoster>, IRequestHandler<CreateCatechistAssignment, Guid>,
        IRequestHandler<GetCatechistAssignment, AndroidAssignment>, IRequestHandler<DeleteCatechistAssignment>
{
    public Task<Guid> Handle(CreateAttendanceSession request, CancellationToken ct) => service.CreateSessionAsync(request, ct);
    public Task<AndroidAttendanceSession> Handle(GetManagedAttendanceSession request, CancellationToken ct) => service.GetSessionAsync(request.Id, ct);
    public Task Handle(CancelAttendanceSession request, CancellationToken ct) => service.CancelAsync(request.Id, ct);
    public Task Handle(SyncAttendanceRoster request, CancellationToken ct) => service.SyncAsync(request.Id, ct);
    public Task<Guid> Handle(CreateCatechistAssignment request, CancellationToken ct) => service.CreateAssignmentAsync(request, ct);
    public Task<AndroidAssignment> Handle(GetCatechistAssignment request, CancellationToken ct) => service.GetAssignmentAsync(request.Id, ct);
    public Task Handle(DeleteCatechistAssignment request, CancellationToken ct) => service.DeleteAssignmentAsync(request.Id, ct);
}
