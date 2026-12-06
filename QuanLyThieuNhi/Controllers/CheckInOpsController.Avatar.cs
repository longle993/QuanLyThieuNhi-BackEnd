using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Services;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpGet("sessions/{id:guid}/people/{personType}/{personId:guid}/avatar")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetRosterAvatar([Bind(Prefix = "")] RosterAvatarRequest request,
        [FromServices] CheckInAvatarStore store, [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await CheckInRosterAccess.AuthorizePersonAsync(HttpContext, request.Id, request.PersonType, request.PersonId, ActionIds.View, authorization, ct);
        return File(await store.ReadAsync(kind, request.PersonId, ct), "image/png");
    }

    [HttpPut("sessions/{id:guid}/people/{personType}/{personId:guid}/avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(CheckInAvatarStore.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = CheckInAvatarStore.ImageLimit)]
    public async Task<IActionResult> PutRosterAvatar(UpdateRosterAvatarRequest request,
        [FromServices] CheckInAvatarStore store, [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await CheckInRosterAccess.AuthorizePersonAsync(HttpContext, request.Id, request.PersonType, request.PersonId, ActionIds.Update, authorization, ct);
        await store.SaveAsync(kind, request.PersonId, await AvatarUpload.ReadAsync(request.File, ct), ct);
        return NoContent();
    }

    [HttpDelete("sessions/{id:guid}/people/{personType}/{personId:guid}/avatar")]
    public async Task<IActionResult> DeleteRosterAvatar([Bind(Prefix = "")] RosterAvatarRequest request,
        [FromServices] CheckInAvatarStore store, [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await CheckInRosterAccess.AuthorizePersonAsync(HttpContext, request.Id, request.PersonType, request.PersonId, ActionIds.Update, authorization, ct);
        store.Delete(kind, request.PersonId);
        return NoContent();
    }
}

internal static class AvatarUpload
{
    internal static async Task<byte[]> ReadAsync(IFormFile file, CancellationToken ct)
    {
        if (file.Length is < 1 or > CheckInAvatarStore.ImageLimit)
            throw CheckInAvatarStore.InvalidImage();

        var bytes = new byte[checked((int)file.Length)];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(bytes, ct);
        return bytes;
    }
}
