using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Controllers;

public sealed partial class ThieuNhiController
{
    [HttpGet("import/template")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Import)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> GetImportTemplate([FromQuery, Required] string templateId, CancellationToken ct)
        => DownloadExcel(ExcelResource.ThieuNhi, templateId, null, ct);

    [HttpPost("import/validate")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Import)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> ValidateImport(IFormFile file, [FromQuery, Required] string templateId, [FromQuery] Guid namHocId,
        CancellationToken ct, [FromQuery] ExcelMode mode = ExcelMode.Skip)
        => ImportExcel(ExcelResource.ThieuNhi, FunctionIds.ThieuNhi, templateId, namHocId, mode, file, false, null, ct);

    [HttpPost("import")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Import)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> CommitImport(IFormFile file, [FromQuery, Required] string templateId, [FromQuery] Guid namHocId,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey, CancellationToken ct,
        [FromQuery] ExcelMode mode = ExcelMode.Skip)
        => ImportExcel(ExcelResource.ThieuNhi, FunctionIds.ThieuNhi, templateId, namHocId, mode, file, true, idempotencyKey, ct);

    [HttpGet("export")]
    [Permission(FunctionIds.ThieuNhi, ActionIds.Export)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Export([FromQuery, Required] string templateId, [FromQuery] Guid namHocId, [FromQuery] PhanNganh? phanNganh, [FromQuery] Guid? lopId,
        [FromQuery] UserStatus? status, CancellationToken ct)
        => DownloadExcel(ExcelResource.ThieuNhi, templateId, new ExcelExportFilter(namHocId, phanNganh, lopId, Status: status), ct);
}
