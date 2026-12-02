using System.Security.Cryptography;
using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Domain.Entities;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Application.Excel;

public enum ExcelResource { Lop, GiaoLyVien, ThieuNhi }
public enum ExcelMode { Skip, Replace }

public sealed record ExcelRow(int Number, BaseEntity Entity, string? Error = null, Guid? Id = null, Lop? Class = null);
public sealed record ExcelRowResult(int Row, string Action, string Reason, Guid? ExistingId = null, Guid? Id = null,
    IReadOnlyList<Guid>? CandidateIds = null);
public sealed record ExcelReport(int Total, int Created, int Replaced, int Skipped, int Errors,
    bool Committed, IReadOnlyList<ExcelRowResult> Rows);
public sealed record ExcelDownload(byte[] Content, string Name);

public sealed record ExcelExportFilter(Guid? NamHocId, PhanNganh? PhanNganh = null, Guid? LopId = null,
    UserStatus? Status = null);
public sealed record ExcelTemplateQuery(ExcelResource Resource) : IRequest<ExcelDownload>;
public sealed record ExcelExportQuery(ExcelResource Resource, ExcelExportFilter Filter) : IRequest<ExcelDownload>;
public sealed record ExcelImportRequest(ExcelResource Resource, Guid? NamHocId, ExcelMode Mode,
    byte[] Content, bool Commit, Guid? UserId, string? IdempotencyKey) : IRequest<ExcelReport>;

public interface IExcelWorkbook
{
    IReadOnlyList<ExcelRow> Read(ExcelResource resource, byte[] content, CancellationToken ct);
    byte[] Write(ExcelResource resource, IReadOnlyList<ExcelRow> rows, CancellationToken ct);
}

public interface IExcelStore
{
    Task<ExcelReport> ImportAsync(ExcelImportRequest request, string fingerprint,
        Func<IReadOnlyList<ExcelRow>> read, CancellationToken ct);
    Task<IReadOnlyList<ExcelRow>> ExportAsync(ExcelResource resource, ExcelExportFilter filter, CancellationToken ct);
}

public sealed class ExcelRequestHandler(IExcelWorkbook workbook, IExcelStore store)
    : IRequestHandler<ExcelTemplateQuery, ExcelDownload>, IRequestHandler<ExcelExportQuery, ExcelDownload>,
      IRequestHandler<ExcelImportRequest, ExcelReport>
{
    public Task<ExcelDownload> Handle(ExcelTemplateQuery request, CancellationToken ct) =>
        Task.FromResult(Download(request.Resource, "mau", [], ct));

    public async Task<ExcelDownload> Handle(ExcelExportQuery request, CancellationToken ct)
    {
        var filter = request.Filter;
        ValidateScope(request.Resource, filter.NamHocId);
        if ((filter.PhanNganh is { } branch && !Enum.IsDefined(branch)) ||
            (filter.Status is { } status && !Enum.IsDefined(status)) || filter.LopId == Guid.Empty)
            throw new ValidationException("Bộ lọc Excel không hợp lệ.");
        return Download(request.Resource, "danh-sach", await store.ExportAsync(request.Resource, filter, ct), ct);
    }

    public Task<ExcelReport> Handle(ExcelImportRequest request, CancellationToken ct)
    {
        ValidateScope(request.Resource, request.NamHocId);
        if (!Enum.IsDefined(request.Mode))
            throw new ValidationException("Chế độ nhập Excel không hợp lệ.");
        if (request.Content.Length is 0 or > 5 * 1024 * 1024)
            throw new ValidationException("Tệp Excel phải có dữ liệu và không được quá 5 MB.");
        if (request.Commit && (request.UserId is null || request.UserId == Guid.Empty ||
            request.IdempotencyKey is not { Length: > 0 and <= 100 } key ||
            key.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))))
            throw new ValidationException("Idempotency-Key phải có 1–100 ký tự gồm chữ, số, dấu chấm, gạch ngang hoặc gạch dưới.");

        var fingerprint = $"{request.Mode}:{request.NamHocId:D}:{Convert.ToHexString(SHA256.HashData(request.Content))}";
        return store.ImportAsync(request, fingerprint, () => workbook.Read(request.Resource, request.Content, ct), ct);
    }

    private ExcelDownload Download(ExcelResource resource, string name, IReadOnlyList<ExcelRow> rows, CancellationToken ct)
        => new(workbook.Write(resource, rows, ct), $"{resource}-{name}.xlsx");

    private static void ValidateScope(ExcelResource resource, Guid? year)
    {
        if (resource is ExcelResource.Lop or ExcelResource.ThieuNhi ? year is null || year == Guid.Empty : year is not null)
            throw new ValidationException("Năm học không hợp lệ cho tài nguyên này.");
    }
}
