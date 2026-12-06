using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests.Android;

namespace QuanLyThieuNhi.Controllers;

[Route("api/v1/attendance-sessions")]
[Authorize(AuthenticationSchemes = AndroidBearer.Scheme)]
public sealed class AndroidAttendanceController : BaseController
{
    [HttpGet]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
    public Task<AndroidItems<AndroidAttendanceSession>> List([Bind(Prefix = "")] ListAndroidSessionsRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpGet("{id:guid}/roster")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
    public Task<AndroidRoster> Roster([Bind(Prefix = "")] GetAndroidStudentRosterRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpGet("{id:guid}/catechists")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.View)]
    public Task<AndroidItems<AndroidCatechistRow>> Catechists([Bind(Prefix = "")] GetAndroidCatechistRosterRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("{id:guid}/students/check-ins")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    public Task<AndroidCheckInResult> CheckInStudent([Bind(Prefix = "")] AndroidStudentCheckInRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("{id:guid}/catechists/check-ins")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckInCatechist)]
    public Task<AndroidCheckInResult> CheckInCatechist([Bind(Prefix = "")] AndroidCatechistCheckInRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
