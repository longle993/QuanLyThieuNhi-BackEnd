using MediatR;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Application.Commands.Android;

public sealed record RecordAndroidCheckIn(Guid ActorId, Guid SessionId, AttendancePersonType PersonType,
    string Credential, string ClientRequestId, string Method) : IRequest<AndroidCheckInResult>;

public sealed record AndroidCheckInResult(string ResultCode, Guid AttendanceRecordId, Guid StudentId, string StudentName,
    string StudentCode, bool Present, DateTimeOffset RecordedAtUtc, Guid Version, string PersonType);

public interface IAndroidCheckIn
{
    Task<AndroidCheckInResult> RecordAsync(RecordAndroidCheckIn request, CancellationToken ct);
}

internal sealed class RecordAndroidCheckInHandler(IAndroidCheckIn service) : IRequestHandler<RecordAndroidCheckIn, AndroidCheckInResult>
{
    public Task<AndroidCheckInResult> Handle(RecordAndroidCheckIn request, CancellationToken ct) => service.RecordAsync(request, ct);
}
