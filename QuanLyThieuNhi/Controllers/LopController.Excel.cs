using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Excel;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Controllers;

public partial class LopController
{
    [HttpGet("import/template")]
    [Permission(FunctionIds.Lop, ActionIds.Import)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    public Task<IActionResult> GetImportTemplate(CancellationToken ct)
        => DownloadExcel(ExcelResource.Lop, null, ct);

    [HttpPost("import/validate")]
    [Permission(FunctionIds.Lop, ActionIds.Import)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<ApiResult<ExcelReport>>> ValidateImport(IFormFile file, [FromQuery] Guid namHocId,
        CancellationToken ct, [FromQuery] ExcelMode mode = ExcelMode.Skip)
        => ImportExcel(ExcelResource.Lop, FunctionIds.Lop, namHocId, mode, file, false, null, ct);

    [HttpPost("import")]
    [Permission(FunctionIds.Lop, ActionIds.Import)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ExcelRequestLimit)]
    [RequestFormLimits(MultipartBodyLengthLimit = ExcelFileLimit)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<ExcelReport>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<ExcelReport>>> CommitImport(IFormFile file, [FromQuery] Guid namHocId,
        [FromHeader(Name = "Idempotency-Key")] string idempotencyKey, CancellationToken ct,
        [FromQuery] ExcelMode mode = ExcelMode.Skip)
        => ImportExcel(ExcelResource.Lop, FunctionIds.Lop, namHocId, mode, file, true, idempotencyKey, ct);

    [HttpGet("export")]
    [Permission(FunctionIds.Lop, ActionIds.Export)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, ExcelContentType)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public Task<IActionResult> Export([FromQuery] Guid namHocId, [FromQuery] PhanNganh? phanNganh,
        [FromQuery] UserStatus? status, CancellationToken ct)
        => DownloadExcel(ExcelResource.Lop, new ExcelExportFilter(namHocId, phanNganh, Status: status), ct);
}
