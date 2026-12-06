using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;

namespace QuanLyThieuNhi.Persistence.Services;

internal static class AttendanceTransactions
{
    internal static Task LockClassAsync(AppDbContext db, Guid classId, CancellationToken ct) =>
        LockAsync(db, $"attendance-class:{classId:D}", ct);

    internal static async Task LockAsync(AppDbContext db, string key, CancellationToken ct)
    {
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {key}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 10000;
            SELECT @result AS [Value];
            """).ToListAsync(ct);
        if (result.Single() < 0)
            throw new AndroidFailure(409, "CONCURRENT_UPDATE", "Dữ liệu điểm danh vừa thay đổi. Hãy thử lại.");
    }
}
