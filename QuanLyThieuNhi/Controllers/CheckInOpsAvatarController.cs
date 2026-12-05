using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.GiaoLyVien;
using QuanLyThieuNhi.Application.Queries.ThieuNhi;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Services;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class CheckInOpsController
{
    [HttpGet("sessions/{id:guid}/people/{personType}/{personId:guid}/avatar")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> GetRosterAvatar(Guid id, string personType, Guid personId,
        [FromServices] CheckInAvatarStore store, [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await AuthorizeRosterCardAsync(id, personType, personId, ActionIds.View, authorization, ct);
        return File(await store.ReadAsync(kind, personId, ct), "image/png");
    }

    [HttpPut("sessions/{id:guid}/people/{personType}/{personId:guid}/avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(CheckInAvatarStore.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = CheckInAvatarStore.ImageLimit)]
    public async Task<IActionResult> PutRosterAvatar(Guid id, string personType, Guid personId, IFormFile file,
        [FromServices] CheckInAvatarStore store, [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await AuthorizeRosterCardAsync(id, personType, personId, ActionIds.Update, authorization, ct);
        await store.SaveAsync(kind, personId, await AvatarUpload.ReadAsync(file, ct), ct);
        return NoContent();
    }

    [HttpDelete("sessions/{id:guid}/people/{personType}/{personId:guid}/avatar")]
    public async Task<IActionResult> DeleteRosterAvatar(Guid id, string personType, Guid personId,
        [FromServices] CheckInAvatarStore store, [FromServices] IAuthorizationService authorization, CancellationToken ct)
    {
        var kind = await AuthorizeRosterCardAsync(id, personType, personId, ActionIds.Update, authorization, ct);
        store.Delete(kind, personId);
        return NoContent();
    }
}

[Route("api/checkin-ops/catalog-admin/people/{personType}/{id:guid}/avatar")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckInOpsAvatarController(CheckInAvatarStore store, IAuthorizationService authorization) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> Get(string personType, Guid id, CancellationToken ct)
    {
        var kind = await VerifyAsync(personType, id, ActionIds.View, ct);
        return File(await store.ReadAsync(kind, id, ct), "image/png");
    }

    [HttpPut]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(CheckInAvatarStore.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = CheckInAvatarStore.ImageLimit)]
    public async Task<IActionResult> Put(string personType, Guid id, IFormFile file, CancellationToken ct)
    {
        var kind = await VerifyAsync(personType, id, ActionIds.Update, ct);
        await store.SaveAsync(kind, id, await AvatarUpload.ReadAsync(file, ct), ct);
        return NoContent();
    }

    [HttpDelete]
    public async Task<IActionResult> Delete(string personType, Guid id, CancellationToken ct)
    {
        var kind = await VerifyAsync(personType, id, ActionIds.Update, ct);
        store.Delete(kind, id);
        return NoContent();
    }

    private async Task<QrPersonKind> VerifyAsync(string personType, Guid id, string action, CancellationToken ct)
    {
        var (kind, function) = personType.ToUpperInvariant() switch
        {
            "STUDENT" => (QrPersonKind.ThieuNhi, FunctionIds.ThieuNhi),
            "CATECHIST" => (QrPersonKind.GiaoLyVien, FunctionIds.GiaoLyVien),
            _ => throw new AndroidFailure(400, "PERSON_TYPE_INVALID", "Loại hồ sơ không hợp lệ.")
        };
        var policy = PermissionAttribute.GetPolicyName(function, action, allowActiveAdmin: false);
        if (!(await authorization.AuthorizeAsync(User, HttpContext, policy)).Succeeded)
            throw AndroidFailure.Forbidden();
        if (kind == QrPersonKind.ThieuNhi)
            await SendAsync(new GetThieuNhiByIdQuery(id), ct);
        else if (await SendAsync(new GetGiaoLyVienByIdQuery(id), ct) is null)
            throw new AndroidFailure(404, "PROFILE_NOT_FOUND", "Không tìm thấy hồ sơ.");
        return kind;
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
