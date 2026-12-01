using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Interfaces;

public interface IGhiDanhService
{
    Task<GhiDanh?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<GhiDanh?> GetByChildAndYearAsync(Guid thieuNhiId, Guid namHocId, CancellationToken ct);
    Task<List<GhiDanh>> GetListAsync(Guid? namHocId, Guid? lopId, Guid? thieuNhiId, CancellationToken ct);
    Task<bool> HasChildAsync(Guid thieuNhiId, CancellationToken ct);
    void Add(GhiDanh ghiDanh);
    void Remove(GhiDanh ghiDanh);
}
