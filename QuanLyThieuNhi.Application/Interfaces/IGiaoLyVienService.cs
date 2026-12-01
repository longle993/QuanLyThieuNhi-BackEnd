using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace QuanLyThieuNhi.Application.Interfaces
{
    public interface IGiaoLyVienService
    {
        Task<GiaoLyVien?> GetByIdAsync(Guid id, CancellationToken ct);
        Task<GiaoLyVien?> GetFirstOrDefaultAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct);
        Task<List<GiaoLyVien>> GetAllAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct);

        Task<bool> AnyAsync(Expression<Func<GiaoLyVien, bool>> predicate, CancellationToken ct);
        void Add(GiaoLyVien giaoLyVien);
        Task<bool> HasLinkedAccountAsync(Guid id, CancellationToken ct);
        void Remove(GiaoLyVien giaoLyVien);
        
    }
}
