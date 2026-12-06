using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class NamHocController
{
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("bulk/preview")]
    public Task<CatalogDeletePreview> PreviewDelete(PreviewNamHocDeleteRequest request, CancellationToken ct) =>
        PreviewCatalogDelete(request, FunctionIds.NamHoc, ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("bulk/delete")]
    public Task<IActionResult> DeleteBulk(DeleteNamHocBulkRequest request, CancellationToken ct) =>
        DeleteCatalogRecords(request, FunctionIds.NamHoc, ct);
}
