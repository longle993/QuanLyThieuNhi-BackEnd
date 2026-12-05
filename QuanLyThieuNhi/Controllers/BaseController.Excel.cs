using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.Excel.Import;
using QuanLyThieuNhi.Application.Commands.Excel.Export;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Models.Interfaces;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Controllers;

public abstract partial class BaseController
{
    protected const int ExcelFileLimit = ImportExcelCommand.MaximumFileBytes;
    protected const int ExcelRequestLimit = ExcelFileLimit + 64 * 1024;
    protected const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    protected async Task<IActionResult> DownloadExcel(ExcelResource resource, string templateId, ExcelExportFilter? filter, CancellationToken ct)
    {
        var request = new ExcelDownloadApiRequest(resource, templateId, filter);
        var download = await SendAsync(request.ToRequest(), ct);
        return File(download.Content, ExcelContentType, download.Name);
    }

    protected async Task<ActionResult<ApiResult<ExcelReport>>> ImportExcel(ExcelResource resource, string function, string templateId,
        Guid? year, ExcelMode mode, IFormFile file, bool commit, string? key, CancellationToken ct)
    {
        if (mode == ExcelMode.Replace)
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
        var request = new ExcelImportApiRequest(resource, templateId, year, mode, buffer.ToArray(), commit, userId, key);
        var report = await SendAsync(request.ToRequest(), ct);

        if (commit && !report.Committed)
        {
            var failure = ApiResult<ExcelReport>.Failure(
                [new(ApiResultErrorCodes.ModelValidation, "Tệp Excel có dòng lỗi. Toàn bộ lần nhập đã bị từ chối.")]);
            failure.Data = report;
            return BadRequest(failure);
        }

        return Ok(ApiResult<ExcelReport>.Success(report));
    }

    private sealed record ExcelDownloadApiRequest(ExcelResource Resource, string TemplateId, ExcelExportFilter? Filter) : IApiRequest<ExcelDownload>
    {
        public IRequest<ExcelDownload> ToRequest() => Filter is null
            ? new GetExcelImportTemplateQuery(Resource, TemplateId)
            : new ExportExcelQuery(Resource, TemplateId, Filter);
    }

    private sealed record ExcelImportApiRequest(ExcelResource Resource, string TemplateId, Guid? Year, ExcelMode Mode, byte[] Content,
        bool Commit, Guid? UserId, string? Key) : IApiRequest<ExcelReport>
    {
        public IRequest<ExcelReport> ToRequest() => new ImportExcelCommand(Resource, TemplateId, Year, Mode, Content, Commit, UserId, Key);
    }
}
