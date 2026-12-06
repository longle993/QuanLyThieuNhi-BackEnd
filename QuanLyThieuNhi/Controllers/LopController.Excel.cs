using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

public partial class LopController
{
    [HttpGet("import/template")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Permission(FunctionIds.Lop, ActionIds.Import)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetImportTemplate([Bind(Prefix = "")] ExcelTemplateRequest request, CancellationToken ct) =>
        DownloadExcel(request.ToRequest(ExcelResource.Lop), ct);

    [HttpPost("import/validate")]
    [Permission(FunctionIds.Lop, ActionIds.Import)]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> ValidateImport([Bind(Prefix = "")] SchoolYearExcelImportRequest request, CancellationToken ct) =>
        ImportExcel(ExcelResource.Lop, FunctionIds.Lop, request, false, null, ct);

    [HttpPost("import")]
    [Permission(FunctionIds.Lop, ActionIds.Import)]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> CommitImport([Bind(Prefix = "")] SchoolYearExcelCommitRequest request, CancellationToken ct) =>
        ImportExcel(ExcelResource.Lop, FunctionIds.Lop, request, true, request.IdempotencyKey, ct);

    [HttpGet("export")]
    [Permission(FunctionIds.Lop, ActionIds.Export)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Export([Bind(Prefix = "")] ClassExcelExportRequest request, CancellationToken ct) =>
        DownloadExcel(request.ToRequest(ExcelResource.Lop), ct);
}
