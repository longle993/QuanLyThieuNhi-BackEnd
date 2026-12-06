using QuanLyThieuNhi.Models.Requests;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Controllers;

public partial class GiaoLyVienController
{
    [HttpGet("import/template")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Import)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetImportTemplate([Bind(Prefix = "")] ExcelTemplateRequest request, CancellationToken ct) =>
        DownloadExcel(request.ToRequest(ExcelResource.GiaoLyVien), ct);

    [HttpPost("import/validate")]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Import)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> ValidateImport([Bind(Prefix = "")] ExcelImportRequest request, CancellationToken ct) =>
        ImportExcel(ExcelResource.GiaoLyVien, FunctionIds.GiaoLyVien, request, false, null, ct);

    [HttpPost("import")]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Import)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> CommitImport([Bind(Prefix = "")] ExcelCommitRequest request, CancellationToken ct) =>
        ImportExcel(ExcelResource.GiaoLyVien, FunctionIds.GiaoLyVien, request, true, request.IdempotencyKey, ct);

    [HttpGet("export")]
    [Permission(FunctionIds.GiaoLyVien, ActionIds.Export)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Export([Bind(Prefix = "")] CatechistExcelExportRequest request, CancellationToken ct) =>
        DownloadExcel(request.ToRequest(ExcelResource.GiaoLyVien), ct);
}
