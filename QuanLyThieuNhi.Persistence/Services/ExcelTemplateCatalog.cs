using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Excel;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class ExcelTemplateCatalog(AppDbContext db) : IExcelTemplateCatalog
{
    public Task<ExcelTemplateRevision?> GetActiveAsync(ExcelTemplateKey key, CancellationToken ct) =>
        GetActiveAsync(db, key, ct);

    internal static async Task<ExcelTemplateRevision?> GetActiveAsync(AppDbContext db, ExcelTemplateKey key, CancellationToken ct)
    {
        var row = await db.ExcelTemplates.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Direction == key.Direction && x.Resource == key.Resource && x.TemplateId == key.TemplateId, ct);
        return row is not null && row.TemplateId == key.TemplateId ? new(key, row.Version, row.Hash) : null;
    }
}
