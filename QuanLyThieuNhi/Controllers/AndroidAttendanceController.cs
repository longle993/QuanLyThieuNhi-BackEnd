using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Models.Requests.Android;

namespace QuanLyThieuNhi.Controllers;

[Route("api/v1/attendance-sessions")]
[Authorize(AuthenticationSchemes = AndroidBearer.Scheme)]
public sealed class AndroidAttendanceController : BaseController
{
    private Guid ActorId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
    public Task<AndroidItems<AndroidAttendanceSession>> List([FromQuery] DateOnly from, [FromQuery] DateOnly until,
        [FromQuery] Guid? yearId, [FromQuery] Guid? classId, CancellationToken ct) =>
        SendAsync(new AndroidSessions(ActorId, from, until, yearId, classId), ct);

    [HttpGet("{id:guid}/roster")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
    public Task<AndroidRoster> Roster(Guid id, CancellationToken ct) => SendAsync(new AndroidStudentRoster(ActorId, id), ct);

    [HttpGet("{id:guid}/catechists")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
    public Task<AndroidItems<AndroidCatechistRow>> Catechists(Guid id, CancellationToken ct) =>
        SendAsync(new AndroidCatechistRoster(ActorId, id), ct);

    [HttpPost("{id:guid}/students/check-ins")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    public Task<AndroidCheckInResult> CheckInStudent(Guid id, AndroidCheckInBody body, CancellationToken ct) =>
        CheckIn(id, AttendancePersonType.Student, body, ct);

    [HttpPost("{id:guid}/catechists/check-ins")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckInCatechist)]
    public Task<AndroidCheckInResult> CheckInCatechist(Guid id, AndroidCheckInBody body, CancellationToken ct) =>
        CheckIn(id, AttendancePersonType.Catechist, body, ct);

    private Task<AndroidCheckInResult> CheckIn(Guid id, AttendancePersonType type, AndroidCheckInBody body, CancellationToken ct) =>
        SendAsync(new AndroidCheckInApiRequest(ActorId, id, type, body).ToRequest(), ct);
}
