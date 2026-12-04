using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models;
using QuanLyThieuNhi.Models.Requests;
using QuanLyThieuNhi.Models.Requests.Android;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpPost("sessions/{id:guid}/students/check-ins")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    public Task<AndroidCheckInResult> CheckInStudent(Guid id, AndroidCheckInBody body, CancellationToken ct) =>
        SendAsync(new AndroidCheckInApiRequest(ActorId, id, AttendancePersonType.Student, body).ToRequest(), ct);

    [HttpPost("sessions/{id:guid}/catechists/check-ins")]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckInCatechist)]
    public Task<AndroidCheckInResult> CheckInCatechist(Guid id, AndroidCheckInBody body, CancellationToken ct) =>
        SendAsync(new AndroidCheckInApiRequest(ActorId, id, AttendancePersonType.Catechist, body).ToRequest(), ct);

    [HttpGet("sessions/{id:guid}/cards/{personType}/{personId:guid}/qr")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/png")]
    public async Task<IActionResult> PrintCard(Guid id, string personType, Guid personId,
        [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await AuthorizeRosterCardAsync(id, personType, personId, ActionIds.View, authorization, ct);
        var code = await SendAsync(new RequestGetPersonQrCode(kind, personId).ToRequest(), ct);
        return File(QrPng.Render(code), "image/png");
    }

    [HttpPost("sessions/{id:guid}/cards/{personType}/{personId:guid}/qr")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> IssuePrintedCard(Guid id, string personType, Guid personId,
        [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await AuthorizeRosterCardAsync(id, personType, personId, ActionIds.Update, authorization, ct);
        return await Handler(new RequestIssuePersonQrCode(kind, personId), ct);
    }

    private async Task<QrPersonKind> AuthorizeRosterCardAsync(Guid id, string personType, Guid personId,
        string action, IAuthorizationService authorization, CancellationToken ct)
    {
        var (kind, function, student) = personType.ToUpperInvariant() switch
        {
            "STUDENT" => (QrPersonKind.ThieuNhi, FunctionIds.ThieuNhi, true),
            "CATECHIST" => (QrPersonKind.GiaoLyVien, FunctionIds.GiaoLyVien, false),
            _ => throw new AndroidFailure(400, "PERSON_TYPE_INVALID", "Loại hồ sơ không hợp lệ.")
        };
        var policy = PermissionAttribute.GetPolicyName(function, action, allowActiveAdmin: true);
        if (!(await authorization.AuthorizeAsync(User, HttpContext, policy)).Succeeded)
            throw AndroidFailure.Forbidden();

        var roster = await SendAsync(new LoadOpsRoster(ActorId, id), ct);
        if (!(student ? roster.Students : roster.Catechists).Any(person => person.PersonId == personId))
            throw new AndroidFailure(404, "ROSTER_PERSON_NOT_FOUND", "Hồ sơ không nằm trong danh sách của buổi.");
        return kind;
    }
}
