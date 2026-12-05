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
    public async Task<IActionResult> CreateSession(CreateAttendanceBody body, CancellationToken ct)
    {
        var id = await SendAsync(body.ToRequest(), ct);
        return CreatedAtAction(nameof(GetSession), new { id }, new { id });
    }

    [HttpGet("attendance-sessions/{id:guid}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.ManageView)]
    [ProducesResponseType<AndroidAttendanceSession>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<AndroidAttendanceSession> GetSession(Guid id, CancellationToken ct) =>
        SendAsync(new GetManagedAttendanceSession(id), ct);

    [HttpPost("attendance-sessions/{id:guid}/cancel")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelSession(Guid id, CancellationToken ct)
    {
        await SendAsync(new CancelAttendanceSession(id), ct);
        return NoContent();
    }

    [HttpPost("attendance-sessions/{id:guid}/sync-roster")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SyncRoster(Guid id, CancellationToken ct)
    {
        await SendAsync(new SyncAttendanceRoster(id), ct);
        return NoContent();
    }

    [HttpPost("catechist-assignments")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Create)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateAssignment(CreateAssignmentBody body, CancellationToken ct)
    {
        var id = await SendAsync(body.ToRequest(), ct);
        return CreatedAtAction(nameof(GetAssignment), new { id }, new { id });
    }

    [HttpGet("catechist-assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.View)]
    [ProducesResponseType<AndroidAssignment>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<AndroidAssignment> GetAssignment(Guid id, CancellationToken ct) =>
        SendAsync(new GetCatechistAssignment(id), ct);

    [HttpDelete("catechist-assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAssignment(Guid id, CancellationToken ct)
    {
        await SendAsync(new DeleteCatechistAssignment(id), ct);
        return NoContent();
    }
}
