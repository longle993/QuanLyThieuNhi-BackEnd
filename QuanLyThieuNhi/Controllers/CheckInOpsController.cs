using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

[Route("api/checkin-ops")]
[Route("api/DiemDanh")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed partial class CheckInOpsController : BaseController
{
    [HttpPost("sessions/generate")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Create)]
    public Task<AndroidItems<AndroidAttendanceSession>> Generate(GenerateOpsSessionsRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpGet("sessions")]
    public Task<AndroidItems<AndroidAttendanceSession>> Sessions([Bind(Prefix = "")] ListOpsSessionsRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
