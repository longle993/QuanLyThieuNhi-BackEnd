using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class GhiDanhService(AppDbContext context) : IGhiDanhService
{
    public async Task<GhiDanh?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await context.GhiDanhs.FindAsync([id], ct);

    public Task<GhiDanh?> GetByChildAndYearAsync(Guid thieuNhiId, Guid namHocId, CancellationToken ct) =>
        context.GhiDanhs.SingleOrDefaultAsync(x => x.ThieuNhiId == thieuNhiId && x.NamHocId == namHocId, ct);

    public Task<List<GhiDanh>> GetListAsync(Guid? namHocId, Guid? lopId, Guid? thieuNhiId, CancellationToken ct) =>
        context.GhiDanhs.AsNoTracking()
            .Where(x => (!namHocId.HasValue || x.NamHocId == namHocId.Value)
                && (!lopId.HasValue || x.LopId == lopId.Value)
                && (!thieuNhiId.HasValue || x.ThieuNhiId == thieuNhiId.Value))
            .OrderByDescending(x => x.NamHoc.TuNgay).ThenByDescending(x => x.NamHoc.DenNgay)
            .ThenBy(x => x.Id)
            .ToListAsync(ct);

    public Task<bool> HasChildAsync(Guid thieuNhiId, CancellationToken ct) =>
        context.GhiDanhs.AnyAsync(x => x.ThieuNhiId == thieuNhiId, ct);

    public void Add(GhiDanh ghiDanh) => context.GhiDanhs.Add(ghiDanh);

    public void Remove(GhiDanh ghiDanh) => context.GhiDanhs.Remove(ghiDanh);
}
