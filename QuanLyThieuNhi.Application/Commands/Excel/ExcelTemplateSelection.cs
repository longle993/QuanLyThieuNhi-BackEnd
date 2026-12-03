using FluentValidation;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.Excel;

public sealed class ExcelTemplateSelection(IExcelTemplateCatalog catalog, IExcelTemplateDefinitions definitions)
{
    public async Task<ExcelTemplateDefinition> GetAsync(ExcelDirection direction, ExcelResource resource, string templateId,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(templateId) || templateId.Length > 64 ||
            templateId.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_')))
            throw new ValidationException("templateId phải có 1–64 ký tự gồm chữ, số, gạch ngang hoặc gạch dưới.");

        var key = new ExcelTemplateKey(direction, resource, templateId);
        var active = await catalog.GetActiveAsync(key, ct);
        if (active is null)
            throw new NotFoundException("Không tìm thấy mẫu Excel.");

        var definition = definitions.Get(key);
        if (definition.Revision != active)
            throw new InvalidOperationException($"Bản triển khai không khớp cấu hình Excel đang hiệu lực ({key}).");

        return definition;
    }

    internal static void ValidateScope(ExcelResource resource, Guid? year)
    {
        if (resource is ExcelResource.Lop or ExcelResource.ThieuNhi ? year is null || year == Guid.Empty : year is not null)
            throw new ValidationException("Năm học không hợp lệ cho tài nguyên này.");
    }

    public static ResourceConflictException StaleWorkbook() =>
        new("Mẫu Excel không còn hiệu lực hoặc không đúng mẫu đã chọn. Hãy tải lại mẫu nhập Excel.");
}
