using FluentValidation;
using MediatR;

namespace QuanLyThieuNhi.Application.Commands.Excel.Export;

public sealed record ExportExcelQuery(ExcelResource Resource, string TemplateId, ExcelExportFilter Filter) : IRequest<ExcelDownload>;

internal sealed class ExportExcelQueryHandler(ExcelTemplateSelection selection, IExcelWorkbook workbook, IExcelStore store)
    : IRequestHandler<ExportExcelQuery, ExcelDownload>
{
    public async Task<ExcelDownload> Handle(ExportExcelQuery request, CancellationToken ct)
    {
        var filter = request.Filter;
        ExcelTemplateSelection.ValidateScope(request.Resource, filter.NamHocId);
        if ((filter.PhanNganh is { } branch && !Enum.IsDefined(branch)) ||
            (filter.Status is { } status && !Enum.IsDefined(status)) || filter.LopId == Guid.Empty)
            throw new ValidationException("Bộ lọc Excel không hợp lệ.");

        var definition = await selection.GetAsync(ExcelDirection.Export, request.Resource, request.TemplateId, ct);
        var rows = await store.ExportAsync(definition, filter, ct);
        return new(workbook.Write(definition, rows, ct), $"{request.Resource}-danh-sach.xlsx");
    }
}
