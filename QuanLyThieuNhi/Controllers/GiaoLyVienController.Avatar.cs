using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Services;

namespace QuanLyThieuNhi.Controllers;

public partial class GiaoLyVienController
{
    private const string LegacyAvatarRoute = CatalogAvatarProfile.LegacyRoutePrefix + "CATECHIST/{id:guid}/avatar";

    private const string AvatarRoute = "{id:guid}/avatar";
    private const string CheckInAvatarRoute = "~/api/checkin-ops/catechists/{id:guid}/avatar";

    [HttpGet(AvatarRoute)]
    [HttpGet(CheckInAvatarRoute)]
    [HttpGet(LegacyAvatarRoute)]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> GetCatalogAvatar([Bind(Prefix = "")] CatalogAvatarByIdRequest request, [FromServices] CheckInAvatarStore store,
        CancellationToken ct) =>
        CatalogAvatarProfile.ReadAsync(HttpContext, store, "CATECHIST", request.Id, ct);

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
        CatalogAvatarProfile.SaveAsync(HttpContext, store, "CATECHIST", request.Id, request.File, ct);

    [HttpDelete(AvatarRoute)]
    [HttpDelete(CheckInAvatarRoute)]
    [HttpDelete(LegacyAvatarRoute)]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public Task<IActionResult> DeleteCatalogAvatar([Bind(Prefix = "")] CatalogAvatarByIdRequest request, [FromServices] CheckInAvatarStore store,
        CancellationToken ct) =>
        CatalogAvatarProfile.DeleteAsync(HttpContext, store, "CATECHIST", request.Id, ct);
}
