using MediatR;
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

internal static class CatalogAvatarProfile
{
    internal const string LegacyRoutePrefix = "~/api/checkin-ops/catalog-admin/people/";

    internal static async Task<IActionResult> ReadAsync(HttpContext context, CheckInAvatarStore store,
        string personType, Guid id, CancellationToken ct)
    {
        var kind = await VerifyAsync(context, personType, id, ActionIds.View, ct);
        return new FileContentResult(await store.ReadAsync(kind, id, ct), "image/png");
    }

    internal static async Task<IActionResult> SaveAsync(HttpContext context, CheckInAvatarStore store,
        string personType, Guid id, IFormFile file, CancellationToken ct)
    {
        var kind = await VerifyAsync(context, personType, id, ActionIds.Update, ct);
        await store.SaveAsync(kind, id, await AvatarUpload.ReadAsync(file, ct), ct);
        return new NoContentResult();
    }

    internal static async Task<IActionResult> DeleteAsync(HttpContext context, CheckInAvatarStore store,
        string personType, Guid id, CancellationToken ct)
    {
        var kind = await VerifyAsync(context, personType, id, ActionIds.Update, ct);
        store.Delete(kind, id);
        return new NoContentResult();
    }

    private static async Task<QrPersonKind> VerifyAsync(HttpContext context, string personType, Guid id,
        string action, CancellationToken ct)
    {
        var authorization = context.RequestServices.GetRequiredService<IAuthorizationService>();
        var kind = await CheckInOpsProfilePermission.AuthorizeAsync(authorization, context,
            personType, action, allowActiveAdmin: false);
        var sender = context.RequestServices.GetRequiredService<ISender>();
        if (kind == QrPersonKind.ThieuNhi)
            await sender.Send(new GetThieuNhiByIdQuery(id), ct);
        else if (await sender.Send(new GetGiaoLyVienByIdQuery(id), ct) is null)
            throw new AndroidFailure(404, "PROFILE_NOT_FOUND", "Không tìm thấy hồ sơ.");
        return kind;
    }
}
