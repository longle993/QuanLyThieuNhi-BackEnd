using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CheckInOpsScope(AppDbContext db, AttendanceScope scope)
{
    internal static DateOnly LocalDate(DateTimeOffset instant) => DateOnly.FromDateTime(instant.ToOffset(TimeSpan.FromHours(7)).DateTime);
    internal static DateTimeOffset LocalToUtc(DateOnly date, TimeOnly time) =>
        new DateTimeOffset(date.ToDateTime(time), TimeSpan.FromHours(7)).ToUniversalTime();

    internal async Task<OpsClass> GetClassAsync(Guid yearId, Guid classId, CancellationToken ct)
    {
        if (yearId == Guid.Empty || classId == Guid.Empty)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Cần chọn năm học và lớp.");
        return await db.Lops.AsNoTracking().Where(x => x.Id == classId && x.NamHocId == yearId)
            .Select(x => new OpsClass(x.NamHocId, x.Id, x.TenLop, x.NamHoc.TuNgay, x.NamHoc.DenNgay))
            .SingleOrDefaultAsync(ct) ?? throw new AndroidFailure(404, "CLASS_NOT_FOUND", "Không tìm thấy lớp thuộc năm học.");
    }

    internal async Task RequireAsync(Guid actorId, Guid yearId, Guid classId, DateOnly from, DateOnly until, CancellationToken ct)
    {
        if (await scope.IsAdminAsync(actorId, ct))
            return;
        if (!await scope.Assignments(actorId).AnyAsync(x => x.YearId == yearId && x.ClassId == classId &&
            x.FromDate <= from && (x.UntilDate == null || x.UntilDate > until), ct))
            throw AndroidFailure.Forbidden();
    }

    internal async Task RequireAnyAsync(Guid actorId, Guid yearId, Guid classId, CancellationToken ct)
    {
        if (!await scope.IsAdminAsync(actorId, ct) &&
            !await scope.Assignments(actorId).AnyAsync(x => x.YearId == yearId && x.ClassId == classId, ct))
            throw AndroidFailure.Forbidden();
    }

    internal Task<AttendanceSession> RequireSessionAsync(Guid actorId, Guid sessionId, AndroidAttendanceQueries queries, CancellationToken ct) =>
        queries.ScopedSessionAsync(actorId, sessionId, ct);

    internal sealed record OpsClass(Guid YearId, Guid ClassId, string Name, DateOnly From, DateOnly Until);
}
