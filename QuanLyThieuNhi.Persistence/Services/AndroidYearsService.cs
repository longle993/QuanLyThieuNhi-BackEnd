using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AndroidYearsService(AppDbContext db, AttendanceScope scope) : IAndroidYears
{
    public async Task<IReadOnlyList<AndroidYear>> ListAsync(Guid actorId, CancellationToken ct)
    {
        var query = db.NamHocs.AsNoTracking();
        if (!await scope.IsAdminAsync(actorId, ct))
        {
            var assignments = scope.Assignments(actorId);
            query = query.Where(year => assignments.Any(x => x.YearId == year.Id));
        }

        return await query.OrderByDescending(x => x.TuNgay).ThenBy(x => x.Id)
            .Select(x => new AndroidYear(x.Id, x.TenNamHoc, x.TuNgay, x.DenNgay, x.Status == UserStatus.Active))
            .ToListAsync(ct);
    }
}
