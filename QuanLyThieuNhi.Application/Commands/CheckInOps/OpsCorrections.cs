using MediatR;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Application.Commands.CheckInOps;

public sealed record OpsCorrectionInput(bool Present, DateTimeOffset? CheckedInAtUtc, DateTimeOffset? CheckedOutAtUtc,
    Guid? ExpectedVersion, string Reason);
public sealed record OpsAttendanceRecord(Guid Id, Guid Version, bool Present, DateTimeOffset? CheckedInAtUtc,
    DateTimeOffset? CheckedOutAtUtc, string PersonType, Guid PersonId, DateTimeOffset UpdatedAtUtc);
public sealed record OpsRosterPerson(Guid PersonId, string PersonType, string FullName, string SaintName, OpsAttendanceRecord? Record);
public sealed record OpsRoster(AndroidAttendanceSession Session, IReadOnlyList<OpsRosterPerson> Students,
    IReadOnlyList<OpsRosterPerson> Catechists);
public sealed record OpsCorrectionAudit(Guid Id, Guid ActorId, string PersonType, Guid PersonId, DateTimeOffset CreatedAtUtc,
    string Reason, OpsAttendanceRecord? Before, OpsAttendanceRecord After);
public sealed record LoadOpsRoster(Guid ActorId, Guid SessionId) : IRequest<OpsRoster>;
public sealed record LoadOpsCorrections(Guid ActorId, Guid SessionId) : IRequest<AndroidItems<OpsCorrectionAudit>>;
public sealed record CorrectOpsAttendance(Guid ActorId, Guid SessionId, AttendancePersonType PersonType, Guid PersonId,
    OpsCorrectionInput Input) : IRequest<OpsAttendanceRecord>;

public interface IOpsCorrections
{
    Task<OpsRoster> RosterAsync(LoadOpsRoster request, CancellationToken ct);
    Task<AndroidItems<OpsCorrectionAudit>> HistoryAsync(LoadOpsCorrections request, CancellationToken ct);
    Task<OpsAttendanceRecord> CorrectAsync(CorrectOpsAttendance request, CancellationToken ct);
}

internal sealed class OpsCorrectionsHandler(IOpsCorrections corrections) : IRequestHandler<LoadOpsRoster, OpsRoster>,
    IRequestHandler<LoadOpsCorrections, AndroidItems<OpsCorrectionAudit>>, IRequestHandler<CorrectOpsAttendance, OpsAttendanceRecord>
{
    public Task<OpsRoster> Handle(LoadOpsRoster request, CancellationToken ct) => corrections.RosterAsync(request, ct);
    public Task<AndroidItems<OpsCorrectionAudit>> Handle(LoadOpsCorrections request, CancellationToken ct) =>
        corrections.HistoryAsync(request, ct);
    public Task<OpsAttendanceRecord> Handle(CorrectOpsAttendance request, CancellationToken ct) => corrections.CorrectAsync(request, ct);
}
