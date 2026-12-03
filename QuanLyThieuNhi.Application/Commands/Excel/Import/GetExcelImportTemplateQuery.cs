using MediatR;

namespace QuanLyThieuNhi.Application.Commands.Excel.Import;

public sealed record GetExcelImportTemplateQuery(ExcelResource Resource, string TemplateId) : IRequest<ExcelDownload>;

internal sealed class GetExcelImportTemplateQueryHandler(ExcelTemplateSelection selection, IExcelWorkbook workbook)
    : IRequestHandler<GetExcelImportTemplateQuery, ExcelDownload>
{
    public async Task<ExcelDownload> Handle(GetExcelImportTemplateQuery request, CancellationToken ct)
    {
        var definition = await selection.GetAsync(ExcelDirection.Import, request.Resource, request.TemplateId, ct);
        return new(workbook.Write(definition, [], ct), $"{request.Resource}-mau.xlsx");
    }
}
