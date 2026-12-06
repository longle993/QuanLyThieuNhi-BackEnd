using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Requests.Android;
using QuanLyThieuNhi.Models.Requests;
using QuanLyThieuNhi.Models;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class ThieuNhiController : BaseController
{
    private const string LegacyRoute = "~/api/checkin-ops/catalog-admin/students";

    [HttpGet]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View, allowActiveAdmin: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<ApiResult<IReadOnlyList<ThieuNhiDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResult<IReadOnlyList<ThieuNhiDto>>>> GetList([Bind(Prefix = "")] RequestGetThieuNhiList request, CancellationToken ct)
    {
        if (!request.YearId.HasValue && !request.ClassId.HasValue)
            return await Handler(request, ct);

        if (request.ClassId.HasValue && !request.YearId.HasValue)
            throw AndroidFailure.Validation("Cần chọn năm học của lớp.");

        var people = await Handler(request.ToRequest(), ct);
        var enrolled = (await Handler(request.ToEnrollmentsRequest(), ct))
            .ToDictionary(row => row.ThieuNhiId, row => row.LopId);
        var filtered = people.Where(person => enrolled.ContainsKey(person.Id))
            .Select(person => person with { LopId = enrolled[person.Id] }).ToArray();
        return Ok(ApiResult<IReadOnlyList<ThieuNhiDto>>.Success(filtered));
    }

    [HttpGet("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View, allowActiveAdmin: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<ApiResult<ThieuNhiDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<ThieuNhiDto>>> GetById([Bind(Prefix = "")] RequestGetThieuNhiById request, CancellationToken ct) =>
        Handler(request, ct);

    [HttpPost]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Create, allowActiveAdmin: true)]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<object>>> Create(RequestCreateThieuNhi request, CancellationToken ct) =>
        Handler(request, ct, nameof(GetById));

    [HttpPut("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update, allowActiveAdmin: true)]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update(UpdateThieuNhiRequest request, CancellationToken ct)
        => Handler(request, ct);

    [HttpPost("{id:guid}/qr")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> IssueQr([Bind(Prefix = "")] PersonQrRequest request, CancellationToken ct) =>
        NoContentAfter(request.ToIssueRequest(QrPersonKind.ThieuNhi), ct);

    [HttpGet("{id:guid}/qr")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.View, allowActiveAdmin: true)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "image/png")]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetQr([Bind(Prefix = "")] PersonQrRequest request, CancellationToken ct)
    {
        var code = await Handler(request.ToReadRequest(QrPersonKind.ThieuNhi), ct);
        return File(QrPng.Render(code), "image/png");
    }

    [HttpPost("{id:guid}/qr/rotate")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Update, allowActiveAdmin: true)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RotateQr([Bind(Prefix = "")] PersonQrRequest request, CancellationToken ct) =>
        NoContentAfter(request.ToRotateRequest(QrPersonKind.ThieuNhi), ct);

    [HttpDelete("{id:guid}")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Delete, allowActiveAdmin: true)]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Delete([Bind(Prefix = "")] RequestDeleteThieuNhi request, CancellationToken ct) =>
        Handler(request, ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost(LegacyRoute + "/bulk/preview")]
    [HttpPost("bulk/preview")]
    [HttpPost("catalog/bulk/preview")]
    public Task<CatalogDeletePreview> PreviewDelete(PreviewThieuNhiDeleteRequest request, CancellationToken ct) =>
        PreviewCatalogDelete(request, FunctionIds.ThieuNhi, ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost(LegacyRoute + "/bulk/delete")]
    [HttpPost("bulk/delete")]
    [HttpPost("catalog/bulk/delete")]
    public Task<IActionResult> DeleteBulk(DeleteThieuNhiBulkRequest request, CancellationToken ct) =>
        DeleteCatalogRecords(request, FunctionIds.ThieuNhi, ct);

    [HttpPost("sessions/{id:guid}/check-ins")]
    [HttpPost("~/api/checkin-ops/sessions/{id:guid}/students/check-ins")]
    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Permission(FunctionIds.BuoiDiemDanh, ActionIds.CheckIn)]
    public Task<AndroidCheckInResult> CheckInStudent([Bind(Prefix = "")] AndroidStudentCheckInRequest request, CancellationToken ct) =>
        Handler(request, ct);
}
