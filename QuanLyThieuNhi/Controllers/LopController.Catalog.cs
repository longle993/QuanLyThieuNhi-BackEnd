using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public partial class LopController
{
    private const string LegacyCatalogRoute = "~/api/checkin-ops/catalog-admin/classes";

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost(LegacyCatalogRoute + "/bulk/preview")]
    [HttpPost("catalog/bulk/preview")]
    public Task<CatalogDeletePreview> PreviewDelete(PreviewLopDeleteRequest request, CancellationToken ct) =>
        PreviewCatalogDelete(request, FunctionIds.Lop, ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost(LegacyCatalogRoute + "/bulk/delete")]
    [HttpPost("catalog/bulk/delete")]
    public Task<IActionResult> DeleteBulk(DeleteLopBulkRequest request, CancellationToken ct) =>
        DeleteCatalogRecords(request, FunctionIds.Lop, ct);
}
