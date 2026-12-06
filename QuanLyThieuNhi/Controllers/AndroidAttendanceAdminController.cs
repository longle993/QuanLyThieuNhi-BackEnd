using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests.Android;

namespace QuanLyThieuNhi.Controllers;

[Route("api/v1/admin")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class AndroidAttendanceAdminController : BaseController
{
    [HttpPost("attendance-sessions")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Create)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateSession([FromBody] CreateAttendanceRequest request, CancellationToken ct)
    {
        var id = await Handler(request, ct);
        return CreatedAtAction(nameof(GetSession), new { id }, new { id });
    }

    [HttpGet("attendance-sessions/{id:guid}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.ManageView)]
    [ProducesResponseType<AndroidAttendanceSession>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<AndroidAttendanceSession> GetSession([Bind(Prefix = "")] GetManagedAttendanceSessionRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("attendance-sessions/{id:guid}/cancel")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> CancelSession([Bind(Prefix = "")] CancelAttendanceSessionRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("attendance-sessions/{id:guid}/sync-roster")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SyncRoster([Bind(Prefix = "")] SyncAttendanceRosterRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost("catechist-assignments")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Create)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAssignment([FromBody] CreateAssignmentRequest request, CancellationToken ct)
    {
        var id = await Handler(request, ct);
        return CreatedAtAction(nameof(GetAssignment), new { id }, new { id });
    }

    [HttpGet("catechist-assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.View)]
    [ProducesResponseType<AndroidAssignment>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<AndroidAssignment> GetAssignment([Bind(Prefix = "")] GetCatechistAssignmentRequest request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpDelete("catechist-assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IActionResult> DeleteAssignment([Bind(Prefix = "")] DeleteCatechistAssignmentRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
