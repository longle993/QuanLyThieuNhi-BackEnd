using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;

namespace QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand;

public sealed record OpsAssignmentInput(Guid YearId, Guid ClassId, Guid CatechistId, DateOnly FromDate, DateOnly? UntilDate);
public sealed record LoadOpsAssignments(Guid ActorId, Guid YearId, Guid ClassId) : IRequest<AndroidItems<AndroidAssignment>>;
public sealed record SaveOpsAssignment(Guid ActorId, Guid? Id, OpsAssignmentInput Input) : IRequest<AndroidAssignment>;

public interface ICatechistAssignments
{
    Task<AndroidItems<AndroidAssignment>> AssignmentsAsync(LoadOpsAssignments request, CancellationToken ct);
    Task<AndroidAssignment> SaveAssignmentAsync(SaveOpsAssignment request, CancellationToken ct);
}

internal sealed class CatechistAssignmentsHandler(ICatechistAssignments assignments)
    : IRequestHandler<LoadOpsAssignments, AndroidItems<AndroidAssignment>>, IRequestHandler<SaveOpsAssignment, AndroidAssignment>
{
    public Task<AndroidItems<AndroidAssignment>> Handle(LoadOpsAssignments request, CancellationToken ct) =>
        assignments.AssignmentsAsync(request, ct);

    public Task<AndroidAssignment> Handle(SaveOpsAssignment request, CancellationToken ct) =>
        assignments.SaveAssignmentAsync(request, ct);
}
