using MediatR;

namespace QuanLyThieuNhi.Application.Commands.GhiDanhCommand;

public sealed record OpsTransferInput(Guid YearId, Guid StudentId, Guid SourceClassId, Guid TargetClassId, DateOnly EffectiveDate);
public sealed record OpsTransferResult(Guid Id, Guid YearId, Guid StudentId, Guid SourceClassId, Guid TargetClassId, DateOnly EffectiveDate);
public sealed record TransferOpsStudent(Guid ActorId, OpsTransferInput Input) : IRequest<OpsTransferResult>;

public interface IStudentClassTransfer
{
    Task<OpsTransferResult> TransferAsync(TransferOpsStudent request, CancellationToken ct);
}

internal sealed class StudentClassTransferHandler(IStudentClassTransfer transfer)
    : IRequestHandler<TransferOpsStudent, OpsTransferResult>
{
    public Task<OpsTransferResult> Handle(TransferOpsStudent request, CancellationToken ct) =>
        transfer.TransferAsync(request, ct);
}
