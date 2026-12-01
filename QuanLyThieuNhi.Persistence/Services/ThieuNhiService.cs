using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class ThieuNhiService(AppDbContext context) : IThieuNhiService
{
    private static readonly Expression<Func<ThieuNhi, ThieuNhiDto>> Project = x => new ThieuNhiDto(
        x.Id, x.TenThanh, x.HoTenDem, x.Ten, x.NgaySinh, x.GioiTinh,
        x.GhiDanhs.OrderByDescending(ghiDanh => ghiDanh.NamHoc.TuNgay)
            .ThenByDescending(ghiDanh => ghiDanh.NamHoc.DenNgay)
            .ThenByDescending(ghiDanh => ghiDanh.NamHocId)
            .Select(ghiDanh => (Guid?)ghiDanh.LopId).FirstOrDefault(),
        x.SoDienThoaiPhuHuynh);

    public async Task<ThieuNhi?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await context.ThieuNhis.FindAsync([id], ct);

    public Task<ThieuNhiDto?> GetDetailsAsync(Guid id, CancellationToken ct) =>
        context.ThieuNhis.AsNoTracking().Where(x => x.Id == id).Select(Project).SingleOrDefaultAsync(ct);

    public Task<List<ThieuNhiDto>> GetAllAsync(CancellationToken ct) =>
        context.ThieuNhis.AsNoTracking()
            .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem).ThenBy(x => x.Id)
            .Select(Project).ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) =>
        context.ThieuNhis.AnyAsync(x => x.Id == id, ct);

    public void Add(ThieuNhi thieuNhi) => context.ThieuNhis.Add(thieuNhi);

    public void Remove(ThieuNhi thieuNhi) => context.ThieuNhis.Remove(thieuNhi);
}
