using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpGet("sessions/{id:guid}/roster")]
    public Task<OpsRoster> Roster([Bind(Prefix = "")] LoadOpsRosterRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpGet("sessions/{id:guid}/corrections")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Correct)]
    public Task<AndroidItems<OpsCorrectionAudit>> Corrections([Bind(Prefix = "")] LoadOpsCorrectionsRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPut("sessions/{id:guid}/corrections/{personType}/{personId:guid}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Correct)]
    public Task<OpsAttendanceRecord> Correct(CorrectOpsAttendanceRequest request, CancellationToken ct)
        => Handler(request, ct);
}
