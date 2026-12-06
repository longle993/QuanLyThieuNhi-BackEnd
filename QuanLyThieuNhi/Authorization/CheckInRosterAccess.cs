using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Authorization;

internal static class CheckInRosterAccess
{
    internal static async Task<QrPersonKind> AuthorizePersonAsync(HttpContext context,
        Guid sessionId, string personType, Guid personId, string action, IAuthorizationService authorization,
        CancellationToken ct)
    {
        var kind = await CheckInOpsProfilePermission.AuthorizeAsync(authorization, context,
            personType, action, allowActiveAdmin: true);

        var actorId = Guid.Parse(context.User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var sender = context.RequestServices.GetRequiredService<ISender>();
        var roster = await sender.Send(new LoadOpsRoster(actorId, sessionId), ct);
        var people = kind == QrPersonKind.ThieuNhi ? roster.Students : roster.Catechists;
        if (!people.Any(person => person.PersonId == personId))
            throw new AndroidFailure(404, "ROSTER_PERSON_NOT_FOUND", "Hồ sơ không nằm trong danh sách của buổi.");
        return kind;
    }
}
