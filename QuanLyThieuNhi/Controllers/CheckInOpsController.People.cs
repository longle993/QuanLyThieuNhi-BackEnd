using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpGet("catalog")]
    public Task<OpsCatalogResult> Catalog([FromQuery] Guid? yearId, [FromQuery] Guid? classId,
        [FromQuery] DateOnly? onDate, CancellationToken ct) =>
        SendAsync(new LoadOpsCatalog(ActorId, yearId, classId, onDate), ct);

    [HttpGet("assignments")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.View)]
    public Task<AndroidItems<AndroidAssignment>> Assignments([FromQuery] Guid yearId, [FromQuery] Guid classId, CancellationToken ct) =>
        SendAsync(new LoadOpsAssignments(ActorId, yearId, classId), ct);

    [HttpPost("assignments")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Create)]
    public Task<AndroidAssignment> CreateAssignment(OpsAssignmentInput body, CancellationToken ct) =>
        SendAsync(new SaveOpsAssignment(ActorId, null, body), ct);

    [HttpPut("assignments/{id:guid}")]
    [Permission(FunctionIds.PhanCongGiaoLyVien, ActionIds.Update)]
    public Task<AndroidAssignment> UpdateAssignment(Guid id, OpsAssignmentInput body, CancellationToken ct) =>
        SendAsync(new SaveOpsAssignment(ActorId, id, body), ct);

    [HttpPost("transfers")]
    [Permission(FunctionIds.GhiDanh, ActionIds.Transfer)]
    public Task<OpsTransferResult> Transfer(OpsTransferInput body, CancellationToken ct) =>
        SendAsync(new TransferOpsStudent(ActorId, body), ct);

    [HttpGet("sessions/{id:guid}/roster")]
    public Task<OpsRoster> Roster(Guid id, CancellationToken ct) => SendAsync(new LoadOpsRoster(ActorId, id), ct);

    [HttpGet("sessions/{id:guid}/corrections")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Correct)]
    public Task<AndroidItems<OpsCorrectionAudit>> Corrections(Guid id, CancellationToken ct) =>
        SendAsync(new LoadOpsCorrections(ActorId, id), ct);

    [HttpPut("sessions/{id:guid}/corrections/{personType}/{personId:guid}")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.Correct)]
    public Task<OpsAttendanceRecord> Correct(Guid id, string personType, Guid personId, CorrectionBody body, CancellationToken ct)
    {
        if (!Enum.TryParse<AttendancePersonType>(personType, ignoreCase: true, out var type) ||
            !type.ToString().Equals(personType, StringComparison.OrdinalIgnoreCase))
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Loại hồ sơ điểm danh không hợp lệ.");
        return SendAsync(new CorrectOpsAttendance(ActorId, id, type, personId,
            new(body.Present!.Value, body.CheckedInAtUtc, body.CheckedOutAtUtc, body.ExpectedVersion, body.Reason)), ct);
    }

    public sealed record CorrectionBody([Required] bool? Present, DateTimeOffset? CheckedInAtUtc, DateTimeOffset? CheckedOutAtUtc,
        Guid? ExpectedVersion, [Required, MaxLength(500)] string Reason);
}
