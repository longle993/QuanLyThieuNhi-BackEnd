using System.Linq.Expressions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Interfaces;

public interface ILichDiemDanhService
{
    Task<LichDiemDanh?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<List<LichDiemDanh>> GetAllAsync(Expression<Func<LichDiemDanh, bool>> predicate, CancellationToken ct);
    Task<LichDiemDanh?> GetFirstOrDefaultAsync(Expression<Func<LichDiemDanh, bool>> predicate, CancellationToken ct);
    void Add(LichDiemDanh item);
    void Remove(LichDiemDanh item);
}
