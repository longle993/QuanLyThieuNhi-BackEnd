using System.Security.Cryptography;
using System.Text.Json;
using FluentValidation;
using MediatR;

namespace QuanLyThieuNhi.Application.Commands.Excel.Import;

public sealed record ImportExcelCommand(ExcelResource Resource, string TemplateId, Guid? NamHocId, ExcelMode Mode,
    byte[] Content, bool Commit, Guid? UserId, string? IdempotencyKey) : IRequest<ExcelReport>
{
    public const int MaximumFileBytes = 5 * 1024 * 1024;
}

internal sealed class ImportExcelCommandHandler(ExcelTemplateSelection selection, IExcelWorkbook workbook, IExcelStore store)
    : IRequestHandler<ImportExcelCommand, ExcelReport>
{
    public async Task<ExcelReport> Handle(ImportExcelCommand request, CancellationToken ct)
    {
        ExcelTemplateSelection.ValidateScope(request.Resource, request.NamHocId);
        if (!Enum.IsDefined(request.Mode))
            throw new ValidationException("Chế độ nhập Excel không hợp lệ.");
        if (request.Content.Length is 0 or > ImportExcelCommand.MaximumFileBytes)
            throw new ValidationException("Tệp Excel phải có dữ liệu và không được quá 5 MB.");
        if (request.Commit && (request.UserId is null || request.UserId == Guid.Empty ||
            request.IdempotencyKey is not { Length: > 0 and <= 100 } key ||
            key.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))))
            throw new ValidationException("Idempotency-Key phải có 1–100 ký tự gồm chữ, số, dấu chấm, gạch ngang hoặc gạch dưới.");

        var definition = await selection.GetAsync(ExcelDirection.Import, request.Resource, request.TemplateId, ct);
        var revision = definition.Revision;
        object?[] identity = [revision.Key.Direction.ToString(), revision.Key.Resource.ToString(), revision.Key.TemplateId,
            revision.Version, revision.Hash, request.Mode.ToString(), request.NamHocId?.ToString("D"),
            Convert.ToHexString(SHA256.HashData(request.Content))];
        var fingerprint = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(identity)));
        return await store.ImportAsync(request, definition, fingerprint, () => workbook.Read(definition, request.Content, ct), ct);
    }
}
