using System.ComponentModel.DataAnnotations;
using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests.Android;

public sealed record CreateAttendanceBody(Guid YearId, Guid ClassId, DateOnly Date, DateTimeOffset OpensAtUtc,
    DateTimeOffset ClosesAtUtc, [Required] bool? StudentAttendanceEnabled, [Required] bool? CatechistAttendanceEnabled)
    : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateAttendanceSession(YearId, ClassId, Date, OpensAtUtc, ClosesAtUtc,
        StudentAttendanceEnabled!.Value, CatechistAttendanceEnabled!.Value);
}

public sealed record CreateAssignmentBody(Guid YearId, Guid ClassId, Guid CatechistId, DateOnly FromDate, DateOnly? UntilDate)
    : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateCatechistAssignment(YearId, ClassId, CatechistId, FromDate, UntilDate);
}

public sealed record AndroidCheckInBody([Required, MaxLength(512)] string Credential, [Required, MaxLength(120)] string ClientRequestId,
    string Method = "QR");

internal sealed record AndroidCheckInApiRequest(Guid ActorId, Guid SessionId, AttendancePersonType PersonType, AndroidCheckInBody Body)
    : IApiRequest<AndroidCheckInResult>
{
    public IRequest<AndroidCheckInResult> ToRequest() =>
        new RecordAndroidCheckIn(ActorId, SessionId, PersonType, Body.Credential, Body.ClientRequestId, Body.Method);
}
