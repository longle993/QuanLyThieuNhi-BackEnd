using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Services;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class ThieuNhiController
{
    // The literal CATECHIST route takes precedence. Keep the route parameter for legacy invalid-type responses.
    private const string LegacyAvatarRoute = CatalogAvatarProfile.LegacyRoutePrefix + "{personType}/{id:guid}/avatar";

    private const string AvatarRoute = "{id:guid}/avatar";
    private const string CheckInAvatarRoute = "~/api/checkin-ops/students/{id:guid}/avatar";

    [HttpGet(AvatarRoute)]
    [HttpGet(CheckInAvatarRoute)]
    [HttpGet(LegacyAvatarRoute)]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> GetCatalogAvatar([Bind(Prefix = "")] CatalogAvatarRequest request, [FromServices] CheckInAvatarStore store,
        CancellationToken ct) =>
        CatalogAvatarProfile.ReadAsync(HttpContext, store, request.PersonType ?? "STUDENT", request.Id, ct);

    [HttpPut(AvatarRoute)]
    [HttpPut(CheckInAvatarRoute)]
    [HttpPut(LegacyAvatarRoute)]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(CheckInAvatarStore.RequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = CheckInAvatarStore.ImageLimit)]
    public Task<IActionResult> PutCatalogAvatar(UpdateCatalogAvatarRequest request, [FromServices] CheckInAvatarStore store,
        CancellationToken ct) =>
        CatalogAvatarProfile.SaveAsync(HttpContext, store, request.PersonType ?? "STUDENT", request.Id, request.File, ct);

    [HttpDelete(AvatarRoute)]
    [HttpDelete(CheckInAvatarRoute)]
    [HttpDelete(LegacyAvatarRoute)]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> DeleteCatalogAvatar([Bind(Prefix = "")] CatalogAvatarRequest request, [FromServices] CheckInAvatarStore store,
        CancellationToken ct) =>
        CatalogAvatarProfile.DeleteAsync(HttpContext, store, request.PersonType ?? "STUDENT", request.Id, ct);
}
