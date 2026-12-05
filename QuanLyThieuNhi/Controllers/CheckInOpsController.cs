using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

[Route("api/checkin-ops")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed partial class CheckInOpsController : BaseController
{
    private Guid ActorId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("schedules")]
    public Task<AndroidItems<WeeklySlotDto>> Schedules([FromQuery] Guid yearId, [FromQuery] Guid classId, CancellationToken ct) =>
        SendAsync(new ListWeeklySlots(ActorId, yearId, classId), ct);

    [HttpPost("schedules")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Create)]
    public Task<WeeklySlotDto> CreateSchedule(WeeklySlotInput body, CancellationToken ct) =>
        SendAsync(new SaveWeeklySlot(ActorId, null, body), ct);

    [HttpPut("schedules/{id:guid}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    public Task<WeeklySlotDto> UpdateSchedule(Guid id, WeeklySlotInput body, CancellationToken ct) =>
        SendAsync(new SaveWeeklySlot(ActorId, id, body), ct);

    [HttpPut("schedules/{id:guid}/exceptions/{date}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    public Task<WeeklyExceptionDto> SaveException(Guid id, DateOnly date, WeeklyExceptionInput body, CancellationToken ct) =>
        SendAsync(new SaveWeeklyException(ActorId, id, date, body), ct);

    [HttpPost("sessions/generate")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Create)]
    public Task<AndroidItems<AndroidAttendanceSession>> Generate(OpsPeriod body, CancellationToken ct) =>
        SendAsync(new GenerateOpsSessions(ActorId, body), ct);

    [HttpGet("sessions")]
    public Task<AndroidItems<AndroidAttendanceSession>> Sessions([FromQuery] Guid yearId, [FromQuery] Guid classId,
        [FromQuery] DateOnly fromDate, [FromQuery] DateOnly untilDate, CancellationToken ct) =>
        SendAsync(new ListOpsSessions(ActorId, new(yearId, classId, fromDate, untilDate)), ct);
}
