using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Queries.CheckInOps;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class DashboardLayoutStore(AppDbContext db) : IDashboardLayoutStore
{
    public async Task<DashboardLayout> ReadAsync(Guid userId, CancellationToken ct)
    {
        var row = await db.CheckInDashboardLayouts.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, ct);
        return new(row is null ? ["summary", "selection", "shortcuts"] : row.Widgets.Split(','));
    }

    public async Task<DashboardLayout> SaveAsync(Guid userId, string[] widgets, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AttendanceTransactions.LockAsync(db, $"checkin-dashboard:{userId:D}", ct);
        var row = await db.CheckInDashboardLayouts.SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (row is null)
        {
            row = new CheckInDashboardLayout { UserId = userId };
            db.CheckInDashboardLayouts.Add(row);
        }
        row.Widgets = string.Join(',', widgets);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(widgets);
    }
}

public sealed class CheckInDashboardLayout
{
    public Guid UserId { get; set; }
    public string Widgets { get; set; } = string.Empty;
}
