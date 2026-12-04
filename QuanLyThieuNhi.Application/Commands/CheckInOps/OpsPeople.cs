using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;

namespace QuanLyThieuNhi.Application.Commands.CheckInOps;

public sealed record OpsAssignmentInput(Guid YearId, Guid ClassId, Guid CatechistId, DateOnly FromDate, DateOnly? UntilDate);
public sealed record OpsTransferInput(Guid YearId, Guid StudentId, Guid SourceClassId, Guid TargetClassId, DateOnly EffectiveDate);
public sealed record OpsTransferResult(Guid Id, Guid YearId, Guid StudentId, Guid SourceClassId, Guid TargetClassId, DateOnly EffectiveDate);
public sealed record OpsCatalogClass(Guid Id, Guid YearId, string Name);
public sealed record OpsCatalogPerson(Guid Id, string FullName, string SaintName);
public sealed record OpsCatalogResult(IReadOnlyList<AndroidYear> Years, IReadOnlyList<OpsCatalogClass> Classes,
    IReadOnlyList<OpsCatalogPerson> Students, IReadOnlyList<OpsCatalogPerson> Catechists);
public sealed record LoadOpsCatalog(Guid ActorId, Guid? YearId, Guid? ClassId, DateOnly? OnDate) : IRequest<OpsCatalogResult>;
public sealed record LoadOpsAssignments(Guid ActorId, Guid YearId, Guid ClassId) : IRequest<AndroidItems<AndroidAssignment>>;
public sealed record SaveOpsAssignment(Guid ActorId, Guid? Id, OpsAssignmentInput Input) : IRequest<AndroidAssignment>;
public sealed record TransferOpsStudent(Guid ActorId, OpsTransferInput Input) : IRequest<OpsTransferResult>;

public interface IOpsPeople
{
    Task<OpsCatalogResult> CatalogAsync(LoadOpsCatalog request, CancellationToken ct);
    Task<AndroidItems<AndroidAssignment>> AssignmentsAsync(LoadOpsAssignments request, CancellationToken ct);
    Task<AndroidAssignment> SaveAssignmentAsync(SaveOpsAssignment request, CancellationToken ct);
    Task<OpsTransferResult> TransferAsync(TransferOpsStudent request, CancellationToken ct);
}

internal sealed class OpsPeopleHandler(IOpsPeople people) : IRequestHandler<LoadOpsCatalog, OpsCatalogResult>,
    IRequestHandler<LoadOpsAssignments, AndroidItems<AndroidAssignment>>, IRequestHandler<SaveOpsAssignment, AndroidAssignment>,
    IRequestHandler<TransferOpsStudent, OpsTransferResult>
{
    public Task<OpsCatalogResult> Handle(LoadOpsCatalog request, CancellationToken ct) => people.CatalogAsync(request, ct);
    public Task<AndroidItems<AndroidAssignment>> Handle(LoadOpsAssignments request, CancellationToken ct) => people.AssignmentsAsync(request, ct);
    public Task<AndroidAssignment> Handle(SaveOpsAssignment request, CancellationToken ct) => people.SaveAssignmentAsync(request, ct);
    public Task<OpsTransferResult> Handle(TransferOpsStudent request, CancellationToken ct) => people.TransferAsync(request, ct);
}
