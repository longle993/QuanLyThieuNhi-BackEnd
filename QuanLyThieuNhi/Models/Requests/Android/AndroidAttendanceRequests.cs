using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Queries.Android;
using System.ComponentModel.DataAnnotations;
using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests.Android;

public sealed record CreateAttendanceRequest(Guid YearId, Guid ClassId, DateOnly Date, DateTimeOffset OpensAtUtc,
    DateTimeOffset ClosesAtUtc, [Required] bool? StudentAttendanceEnabled, [Required] bool? CatechistAttendanceEnabled)
    : IRawApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateAttendanceSession(YearId, ClassId, Date, OpensAtUtc, ClosesAtUtc,
        StudentAttendanceEnabled!.Value, CatechistAttendanceEnabled!.Value);
}

public sealed record CreateAssignmentRequest(Guid YearId, Guid ClassId, Guid CatechistId, DateOnly FromDate, DateOnly? UntilDate)
    : IRawApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateCatechistAssignment(YearId, ClassId, CatechistId, FromDate, UntilDate);
}

public sealed record AndroidCheckInBody([Required, MaxLength(512)] string Credential, [Required, MaxLength(120)] string ClientRequestId,
    string Method = "QR");

public sealed class ListAndroidSessionsRequest : IActorApiRequest<AndroidItems<AndroidAttendanceSession>>
{
    [FromQuery(Name = "from")]
    public DateOnly From { get; init; }

    [FromQuery(Name = "until")]
    public DateOnly Until { get; init; }

    [FromQuery(Name = "yearId")]
    public Guid? YearId { get; init; }

    [FromQuery(Name = "classId")]
    public Guid? ClassId { get; init; }

    public IRequest<AndroidItems<AndroidAttendanceSession>> ToRequest(Guid actorId) =>
        new AndroidSessions(actorId, From, Until, YearId, ClassId);
}

public sealed class GetAndroidStudentRosterRequest : IActorApiRequest<AndroidRoster>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<AndroidRoster> ToRequest(Guid actorId) =>
        new AndroidStudentRoster(actorId, Id);
}

public sealed class GetAndroidCatechistRosterRequest : IActorApiRequest<AndroidItems<AndroidCatechistRow>>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<AndroidItems<AndroidCatechistRow>> ToRequest(Guid actorId) =>
        new AndroidCatechistRoster(actorId, Id);
}

public sealed class ListAndroidYearsRequest : IActorApiRequest<AndroidItems<AndroidYear>>
{
    public IRequest<AndroidItems<AndroidYear>> ToRequest(Guid actorId) =>
        new AndroidYears(actorId);
}

public abstract class AndroidCheckInRequest : IActorApiRequest<AndroidCheckInResult>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required AndroidCheckInBody Body { get; init; }

    protected abstract AttendancePersonType PersonType { get; }

    public IRequest<AndroidCheckInResult> ToRequest(Guid actorId) =>
        new RecordAndroidCheckIn(actorId, Id, PersonType, Body.Credential, Body.ClientRequestId, Body.Method);
}

public sealed class AndroidStudentCheckInRequest : AndroidCheckInRequest
{
    protected override AttendancePersonType PersonType => AttendancePersonType.Student;
}

public sealed class AndroidCatechistCheckInRequest : AndroidCheckInRequest
{
    protected override AttendancePersonType PersonType => AttendancePersonType.Catechist;
}

public sealed class GetManagedAttendanceSessionRequest : IRawApiRequest<AndroidAttendanceSession>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<AndroidAttendanceSession> ToRequest() =>
        new GetManagedAttendanceSession(Id);
}

public sealed class GetCatechistAssignmentRequest : IRawApiRequest<AndroidAssignment>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<AndroidAssignment> ToRequest() =>
        new GetCatechistAssignment(Id);
}

public sealed class CancelAttendanceSessionRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() =>
        new CancelAttendanceSession(Id);
}

public sealed class SyncAttendanceRosterRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() =>
        new SyncAttendanceRoster(Id);
}

public sealed class DeleteCatechistAssignmentRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest ToRequest() =>
        new DeleteCatechistAssignment(Id);
}
