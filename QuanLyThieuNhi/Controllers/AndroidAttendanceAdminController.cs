using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests.Android;

namespace QuanLyThieuNhi.Controllers;

[Route("api/v1/admin")]
public sealed class AndroidAttendanceAdminController : BaseController
{
    [HttpPost("attendance-sessions")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Create)]
    public async Task<IActionResult> CreateSession(CreateAttendanceBody body, CancellationToken ct)
    {
        var id = await SendAsync(body.ToRequest(), ct);
        return CreatedAtAction(nameof(GetSession), new { id }, new { id });
    }

    [HttpGet("attendance-sessions/{id:guid}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.ManageView)]
    public Task<AndroidAttendanceSession> GetSession(Guid id, CancellationToken ct) =>
        SendAsync(new GetManagedAttendanceSession(id), ct);

    [HttpPost("attendance-sessions/{id:guid}/cancel")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    public async Task<IActionResult> CancelSession(Guid id, CancellationToken ct)
    {
        await SendAsync(new CancelAttendanceSession(id), ct);
        return NoContent();
    }

    [HttpPost("attendance-sessions/{id:guid}/sync-roster")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Update)]
    public async Task<IActionResult> SyncRoster(Guid id, CancellationToken ct)
    {
        await SendAsync(new SyncAttendanceRoster(id), ct);
        return NoContent();
    }

    [HttpPost("catechist-assignments")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Create)]
    public async Task<IActionResult> CreateAssignment(CreateAssignmentBody body, CancellationToken ct)
    {
        var id = await SendAsync(body.ToRequest(), ct);
        return CreatedAtAction(nameof(GetAssignment), new { id }, new { id });
    }

    [HttpGet("catechist-assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.View)]
    public Task<AndroidAssignment> GetAssignment(Guid id, CancellationToken ct) =>
        SendAsync(new GetCatechistAssignment(id), ct);

    [HttpDelete("catechist-assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Delete)]
    public async Task<IActionResult> DeleteAssignment(Guid id, CancellationToken ct)
    {
        await SendAsync(new DeleteCatechistAssignment(id), ct);
        return NoContent();
    }
}
