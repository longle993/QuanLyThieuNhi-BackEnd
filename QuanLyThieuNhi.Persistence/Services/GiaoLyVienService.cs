using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Exceptions;
using System.Linq.Expressions;

namespace QuanLyThieuNhi.Persistence.Repositories
{
    public sealed class GiaoLyVienService(AppDbContext context) : IGiaoLyVienService
    {
        
        public void Add(GiaoLyVien giaoLyVien)
        {
            context.GiaoLyViens.Add(giaoLyVien);
        }

        public Task<bool> AnyAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct)
        {
            return context.GiaoLyViens.AnyAsync(predicate, ct);
        }

        public Task<bool> HasLinkedAccountAsync(Guid id, CancellationToken ct) =>
            context.Users.AnyAsync(x => x.GiaoLyVienId == id, ct);

        public void Remove(GiaoLyVien giaoLyVien) => context.GiaoLyViens.Remove(giaoLyVien);

        public async Task<List<GiaoLyVien>> GetAllAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct)
        {
            return await context.GiaoLyViens.AsNoTracking().Where(predicate)
                .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem).ThenBy(x => x.Id)
                .ToListAsync(ct);
        }

        public async Task<GiaoLyVien?> GetByIdAsync(Guid id, CancellationToken ct)  
        {
            return await context.GiaoLyViens.FindAsync(new object?[] { id }, ct);
        }

        public async Task<GiaoLyVien?> GetFirstOrDefaultAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct)
        {
            return await context.GiaoLyViens.Where(predicate).FirstOrDefaultAsync(ct);
        }


    }
}
