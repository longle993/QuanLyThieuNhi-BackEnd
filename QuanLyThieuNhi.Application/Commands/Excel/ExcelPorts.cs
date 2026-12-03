using QuanLyThieuNhi.Application.Commands.Excel.Import;

namespace QuanLyThieuNhi.Application.Commands.Excel;

public interface IExcelTemplateCatalog
{
    Task<ExcelTemplateRevision?> GetActiveAsync(ExcelTemplateKey key, CancellationToken ct);
}

public interface IExcelTemplateDefinitions
{
    ExcelTemplateDefinition Get(ExcelTemplateKey key);
}

public interface IExcelWorkbook
{
    IReadOnlyList<ExcelRow> Read(ExcelTemplateDefinition definition, byte[] content, CancellationToken ct);
    byte[] Write(ExcelTemplateDefinition definition, IReadOnlyList<ExcelRow> rows, CancellationToken ct);
}

public interface IExcelStore
{
    Task<ExcelReport> ImportAsync(ImportExcelCommand request, ExcelTemplateDefinition definition, string fingerprint,
        Func<IReadOnlyList<ExcelRow>> read, CancellationToken ct);
    Task<IReadOnlyList<ExcelRow>> ExportAsync(ExcelTemplateDefinition definition, ExcelExportFilter filter, CancellationToken ct);
}
