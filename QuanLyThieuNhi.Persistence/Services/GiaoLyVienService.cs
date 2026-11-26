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

        public async Task DeleteAsync(Guid id, CancellationToken ct)
        {
            await context.GiaoLyViens.Where(x => x.Id == id).ExecuteDeleteAsync();
        }

        public async Task<List<GiaoLyVien>> GetAllAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct)
        {
            return await context.GiaoLyViens.Where(predicate).ToListAsync(ct);
        }

        public async Task<GiaoLyVien?> GetByIdAsync(Guid id, CancellationToken ct)  
        {
            return await context.GiaoLyViens.FindAsync(new object?[] { id }, ct);
        }

        public async Task<GiaoLyVien?> GetFirstOrDefaultAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct)
        {
            return await context.GiaoLyViens.Where(predicate).FirstOrDefaultAsync(ct);
        }

        public async Task UpdateAsync(GiaoLyVien giaoLyVien, CancellationToken ct)
        {
            var giaoLyVienUpdate = await GetByIdAsync(giaoLyVien.Id, ct) ?? throw new NotFoundException(nameof(GiaoLyVien), giaoLyVien.Id);

            giaoLyVienUpdate.TenThanh = giaoLyVien.TenThanh;
            giaoLyVien.HoTenDem = giaoLyVien.HoTenDem;
            giaoLyVien.Ten = giaoLyVien.Ten;
            giaoLyVien.GioiTinh = giaoLyVien.GioiTinh;
            giaoLyVien.NgaySinh = giaoLyVien.NgaySinh;
            giaoLyVien.SoDienThoai = giaoLyVien.SoDienThoai;
            giaoLyVien.Email = giaoLyVien.Email;
            giaoLyVien.Status = giaoLyVien.Status;
            giaoLyVien.UpdatedAt = DateTime.UtcNow;

        }
    }
}
