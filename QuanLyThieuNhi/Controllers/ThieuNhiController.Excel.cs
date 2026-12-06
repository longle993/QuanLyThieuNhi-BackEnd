using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class ThieuNhiController
{
    [HttpGet("import/template")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Import)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetImportTemplate([Bind(Prefix = "")] ExcelTemplateRequest request, CancellationToken ct) =>
        DownloadExcel(request.ToRequest(ExcelResource.ThieuNhi), ct);

    [HttpPost("import/validate")]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Import)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> ValidateImport([Bind(Prefix = "")] SchoolYearExcelImportRequest request, CancellationToken ct) =>
        ImportExcel(ExcelResource.ThieuNhi, FunctionIds.ThieuNhi, request, false, null, ct);

    [HttpPost("import")]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Import)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> CommitImport([Bind(Prefix = "")] SchoolYearExcelCommitRequest request, CancellationToken ct) =>
        ImportExcel(ExcelResource.ThieuNhi, FunctionIds.ThieuNhi, request, true, request.IdempotencyKey, ct);

    [HttpGet("export")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Export)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Export([Bind(Prefix = "")] StudentExcelExportRequest request, CancellationToken ct) =>
        DownloadExcel(request.ToRequest(ExcelResource.ThieuNhi), ct);
}
