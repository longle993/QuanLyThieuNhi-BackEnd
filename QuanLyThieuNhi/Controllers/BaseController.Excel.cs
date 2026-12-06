using QuanLyThieuNhi.Models.Requests;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.Excel.Import;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Controllers;

public abstract partial class BaseController
{
    protected const int ExcelFileLimit = ImportExcelCommand.MaximumFileBytes;
    protected const int ExcelRequestLimit = ExcelFileLimit + 64 * 1024;
    protected const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    protected async Task<IActionResult> DownloadExcel(IRequest<ExcelDownload> request, CancellationToken ct)
    {
        var download = await Handler(request, ct);
        return File(download.Content, ExcelContentType, download.Name);
    }

    protected async Task<ActionResult<ApiResult<ExcelReport>>> ImportExcel(ExcelResource resource, string function, ExcelImportRequest request,
        bool commit, string? key, CancellationToken ct)
    {
        var file = request.File;
        if (request.Mode == ExcelMode.Replace)
        {
            var authorization = HttpContext.RequestServices.GetRequiredService<IAuthorizationService>();
            if (!(await authorization.AuthorizeAsync(User, HttpContext,
                PermissionAttribute.GetPolicyName(function, ActionIds.Delete, allowActiveAdmin: false))).Succeeded)
                return Forbid();
        }

        if (file.Length is 0 or > ExcelFileLimit ||
            !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase) ||
            (await Request.ReadFormAsync(ct)).Files.Count != 1)
            throw new ValidationException("Cần đúng một tệp .xlsx có dữ liệu và không quá 5 MB.");

        var manager = HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var userId = Guid.TryParse(manager.GetUserId(User), out var id) ? id : (Guid?)null;
        using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);
        var report = await Handler(request.ToRequest(resource, buffer.ToArray(), commit, userId, key), ct);

        if (commit && !report.Committed)
        {
            var failure = ApiResult<ExcelReport>.Failure(
                [new(ApiResultErrorCodes.ModelValidation, "Tệp Excel có dòng lỗi. Toàn bộ lần nhập đã bị từ chối.")]);
            failure.Data = report;
            return BadRequest(failure);
        }

        return Ok(ApiResult<ExcelReport>.Success(report));
    }
}
