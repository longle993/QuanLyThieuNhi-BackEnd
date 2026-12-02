using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class LichDiemDanhService(AppDbContext context) : ILichDiemDanhService
{
    public async Task<LichDiemDanh?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await context.LichDiemDanhs.FindAsync([id], ct);

    public Task<List<LichDiemDanh>> GetAllAsync(Expression<Func<LichDiemDanh, bool>> predicate, CancellationToken ct) =>
        context.LichDiemDanhs.AsNoTracking().Where(predicate)
            .OrderBy(item => item.Ngay).ThenBy(item => item.GioTu).ThenBy(item => item.Id).ToListAsync(ct);

    public Task<LichDiemDanh?> GetFirstOrDefaultAsync(Expression<Func<LichDiemDanh, bool>> predicate, CancellationToken ct) =>
        context.LichDiemDanhs.AsNoTracking().Where(predicate)
            .OrderBy(item => item.Ngay).ThenBy(item => item.GioTu).FirstOrDefaultAsync(ct);

    public void Add(LichDiemDanh item) => context.LichDiemDanhs.Add(item);
    public void Remove(LichDiemDanh item) => context.LichDiemDanhs.Remove(item);
}
