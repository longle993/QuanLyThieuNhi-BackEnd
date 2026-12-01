using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace QuanLyThieuNhi.Persistence.Services
{
    public class LopService(AppDbContext context) : ILopService
    {
        public void Add(Lop lop)
        {
            context.Lops.Add(lop);
        }

        public Task<bool> AnyAsync(Expression<Func<Lop, bool>> predicate, CancellationToken ct)
        {
            return context.Lops.AnyAsync(predicate, ct);
        }

        public async Task<Lop?> GetByIdAsync(Guid id, CancellationToken ct)
        {
            return await context.Lops.FindAsync(new object[] { id }, ct);
        }

        public Task<List<Lop>> GetAllAsync(Guid? namHocId, CancellationToken ct) =>
            context.Lops.AsNoTracking()
                .Where(x => !namHocId.HasValue || x.NamHocId == namHocId.Value)
                .OrderBy(x => x.PhanNganh).ThenBy(x => x.TenLop).ThenBy(x => x.Id)
                .ToListAsync(ct);

        public Task<bool> HasGhiDanhAsync(Guid id, CancellationToken ct) =>
            context.GhiDanhs.AnyAsync(x => x.LopId == id, ct);

        public void Remove(Lop lop) => context.Lops.Remove(lop);
    }
}
