using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Interfaces;

public interface INamHocService
{
    Task<NamHoc?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<List<NamHoc>> GetListAsync(CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    Task<bool> HasLopAsync(Guid id, CancellationToken ct);
    void Add(NamHoc namHoc);
    void Remove(NamHoc namHoc);
}
