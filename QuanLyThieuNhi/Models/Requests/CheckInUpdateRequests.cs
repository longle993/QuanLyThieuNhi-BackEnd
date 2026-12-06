using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class UpdateWeeklySlotRequest : IActorApiRequest<WeeklySlotDto>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required WeeklySlotInput Body { get; init; }

    public IRequest<WeeklySlotDto> ToRequest(Guid actorId) => new SaveWeeklySlot(actorId, Id, Body);
}

public sealed class SaveWeeklyExceptionRequest : IActorApiRequest<WeeklyExceptionDto>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromRoute(Name = "date")]
    public DateOnly Date { get; init; }

    [FromBody]
    public required WeeklyExceptionInput Body { get; init; }

    public IRequest<WeeklyExceptionDto> ToRequest(Guid actorId) => new SaveWeeklyException(actorId, Id, Date, Body);
}

public sealed class CorrectOpsAttendanceRequest : IActorApiRequest<OpsAttendanceRecord>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromRoute(Name = "personType")]
    public required string PersonType { get; init; }

    [FromRoute(Name = "personId")]
    public Guid PersonId { get; init; }

    [FromBody]
    public required CorrectionBody Body { get; init; }

    public IRequest<OpsAttendanceRecord> ToRequest(Guid actorId)
    {
        if (!Enum.TryParse<AttendancePersonType>(PersonType, ignoreCase: true, out var type) ||
            !type.ToString().Equals(PersonType, StringComparison.OrdinalIgnoreCase))
            throw AndroidFailure.Validation("Loại hồ sơ điểm danh không hợp lệ.");

        return new CorrectOpsAttendance(actorId, Id, type, PersonId,
            new(Body.Present!.Value, Body.CheckedInAtUtc, Body.CheckedOutAtUtc, Body.ExpectedVersion, Body.Reason));
    }
}

public sealed record CorrectionBody([Required] bool? Present, DateTimeOffset? CheckedInAtUtc, DateTimeOffset? CheckedOutAtUtc,
    Guid? ExpectedVersion, [Required, MaxLength(500)] string Reason);

public sealed record SaveDashboardLayoutRequest(string[] Widgets) : IActorApiRequest<DashboardLayout>
{
    public IRequest<DashboardLayout> ToRequest(Guid actorId) => new SaveDashboardLayout(actorId, Widgets);
}
