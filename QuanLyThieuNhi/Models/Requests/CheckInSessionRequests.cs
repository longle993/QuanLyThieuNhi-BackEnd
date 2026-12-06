using QuanLyThieuNhi.Application.Commands.Android;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class ReadDashboardLayoutRequest : IActorApiRequest<DashboardLayout>
{
    public IRequest<DashboardLayout> ToRequest(Guid actorId) => new ReadDashboardLayout(actorId);
}

public sealed class GenerateOpsSessionsRequest : IActorApiRequest<AndroidItems<AndroidAttendanceSession>>
{
    [FromBody]
    public required OpsPeriod Body { get; init; }

    public IRequest<AndroidItems<AndroidAttendanceSession>> ToRequest(Guid actorId) =>
        new GenerateOpsSessions(actorId, Body);
}

public sealed class ListOpsSessionsRequest : IActorApiRequest<AndroidItems<AndroidAttendanceSession>>
{
    [FromQuery(Name = "yearId")]
    public Guid YearId { get; init; }

    [FromQuery(Name = "classId")]
    public Guid ClassId { get; init; }

    [FromQuery(Name = "fromDate")]
    public DateOnly FromDate { get; init; }

    [FromQuery(Name = "untilDate")]
    public DateOnly UntilDate { get; init; }

    public IRequest<AndroidItems<AndroidAttendanceSession>> ToRequest(Guid actorId) =>
        new ListOpsSessions(actorId, new(YearId, ClassId, FromDate, UntilDate));
}

public sealed class LoadOpsRosterRequest : IActorApiRequest<OpsRoster>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<OpsRoster> ToRequest(Guid actorId) => new LoadOpsRoster(actorId, Id);
}

public sealed class LoadOpsCorrectionsRequest : IActorApiRequest<AndroidItems<OpsCorrectionAudit>>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<AndroidItems<OpsCorrectionAudit>> ToRequest(Guid actorId) => new LoadOpsCorrections(actorId, Id);
}

public sealed class ListWeeklySlotsRequest : IActorApiRequest<AndroidItems<WeeklySlotDto>>
{
    [FromQuery(Name = "yearId")]
    public Guid YearId { get; init; }

    [FromQuery(Name = "classId")]
    public Guid ClassId { get; init; }

    public IRequest<AndroidItems<WeeklySlotDto>> ToRequest(Guid actorId) => new ListWeeklySlots(actorId, YearId, ClassId);
}

public sealed class CreateWeeklySlotRequest : IActorApiRequest<WeeklySlotDto>
{
    [FromBody]
    public required WeeklySlotInput Body { get; init; }

    public IRequest<WeeklySlotDto> ToRequest(Guid actorId) => new SaveWeeklySlot(actorId, null, Body);
}
