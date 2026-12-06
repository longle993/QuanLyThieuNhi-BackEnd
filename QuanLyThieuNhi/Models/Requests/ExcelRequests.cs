using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.Excel.Export;
using QuanLyThieuNhi.Application.Commands.Excel.Import;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Models.Requests;

public class ExcelTemplateRequest
{
    [FromQuery(Name = "templateId"), Required, Display(Name = "templateId")]
    public required string TemplateId { get; init; }

    public virtual IRequest<ExcelDownload> ToRequest(ExcelResource resource) => new GetExcelImportTemplateQuery(resource, TemplateId);
}

public class ExcelImportRequest : ExcelTemplateRequest
{
    [ModelBinder(Name = "file"), Display(Name = "file")]
    public required IFormFile File { get; init; }

    [FromQuery(Name = "mode")]
    public ExcelMode Mode { get; init; } = ExcelMode.Skip;

    internal virtual Guid? Year => null;

    public IRequest<ExcelReport> ToRequest(ExcelResource resource, byte[] content, bool commit, Guid? userId, string? key) =>
        new ImportExcelCommand(resource, TemplateId, Year, Mode, content, commit, userId, key);
}

public sealed class ExcelCommitRequest : ExcelImportRequest
{
    [FromHeader(Name = "Idempotency-Key"), Display(Name = "idempotencyKey")]
    public required string IdempotencyKey { get; init; }
}

public class SchoolYearExcelImportRequest : ExcelImportRequest
{
    [FromQuery(Name = "namHocId")]
    public Guid NamHocId { get; init; }

    internal override Guid? Year => NamHocId;
}

public sealed class SchoolYearExcelCommitRequest : SchoolYearExcelImportRequest
{
    [FromHeader(Name = "Idempotency-Key"), Display(Name = "idempotencyKey")]
    public required string IdempotencyKey { get; init; }
}

public class CatechistExcelExportRequest : ExcelTemplateRequest
{
    [FromQuery(Name = "status")]
    public UserStatus? Status { get; init; }

    public override IRequest<ExcelDownload> ToRequest(ExcelResource resource) => new ExportExcelQuery(resource, TemplateId, Filters);

    protected virtual ExcelExportFilter Filters => new(null, Status: Status);
}

public class ClassExcelExportRequest : CatechistExcelExportRequest
{
    [FromQuery(Name = "namHocId")]
    public Guid NamHocId { get; init; }

    [FromQuery(Name = "phanNganh")]
    public PhanNganh? PhanNganh { get; init; }

    protected override ExcelExportFilter Filters => new(NamHocId, PhanNganh, Status: Status);
}

public sealed class StudentExcelExportRequest : ClassExcelExportRequest
{
    [FromQuery(Name = "lopId")]
    public Guid? LopId { get; init; }

    protected override ExcelExportFilter Filters => new(NamHocId, PhanNganh, LopId, Status);
}
