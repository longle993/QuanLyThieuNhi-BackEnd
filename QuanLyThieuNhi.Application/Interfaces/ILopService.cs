using QuanLyThieuNhi.Domain.Entities.UserEntities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Text;

namespace QuanLyThieuNhi.Application.Interfaces
{
    public interface ILopService
    {
        Task<Lop?> GetByIdAsync(Guid id, CancellationToken ct);
        Task<bool> AnyAsync(Expression<Func<Lop, bool>> predicate, CancellationToken ct);
        void Add(Lop lop);
        Task<List<Lop>> GetAllAsync(Guid? namHocId, CancellationToken ct);
        Task<bool> HasGhiDanhAsync(Guid id, CancellationToken ct);
        void Remove(Lop lop);
    }
}
