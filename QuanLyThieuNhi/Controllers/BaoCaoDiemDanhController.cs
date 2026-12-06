using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

[Route("api/[controller]")]
[Route("api/checkin-ops/reports")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class BaoCaoDiemDanhController : BaseController
{
    [HttpGet("attendance")]
    [ProducesResponseType<AttendanceReport>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Report)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<AttendanceReport> AttendanceReport([FromQuery] AttendanceReportRequest input, CancellationToken ct) =>
        Handler(input, ct);

    [HttpGet("history")]
    [ProducesResponseType<AttendanceHistory>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Report)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<AttendanceHistory> AttendanceHistory([FromQuery] AttendanceHistoryRequest input, CancellationToken ct) =>
        Handler(input, ct);

    [HttpGet("timing")]
    [ProducesResponseType<TimingReport>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Report)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<TimingReport> TimingReport([FromQuery] TimingReportRequest input, CancellationToken ct) =>
        Handler(input, ct);
}
