using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Application.Models.Dtos;

namespace QuanLyThieuNhi.Application.Interfaces;

public interface IThieuNhiService
{
    Task<ThieuNhi?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ThieuNhiDto?> GetDetailsAsync(Guid id, CancellationToken ct);
    Task<List<ThieuNhiDto>> GetAllAsync(CancellationToken ct);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct);
    void Add(ThieuNhi thieuNhi);
    void Remove(ThieuNhi thieuNhi);
}
