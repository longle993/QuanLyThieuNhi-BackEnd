using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class NamHocService(AppDbContext context) : INamHocService
{
    public async Task<NamHoc?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await context.NamHocs.FindAsync([id], ct);

    public Task<List<NamHoc>> GetListAsync(CancellationToken ct) =>
        context.NamHocs.AsNoTracking().OrderByDescending(x => x.TuNgay)
            .ThenByDescending(x => x.DenNgay).ThenBy(x => x.Id).ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) =>
        context.NamHocs.AnyAsync(x => x.Id == id, ct);

    public Task<bool> HasLopAsync(Guid id, CancellationToken ct) =>
        context.Lops.AnyAsync(x => x.NamHocId == id, ct);

    public void Add(NamHoc namHoc) => context.NamHocs.Add(namHoc);

    public void Remove(NamHoc namHoc) => context.NamHocs.Remove(namHoc);
}
