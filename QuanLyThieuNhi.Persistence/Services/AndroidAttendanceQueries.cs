using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AndroidAttendanceQueries(AppDbContext db, AttendanceScope scope, TimeProvider clock)
    : IAndroidAttendanceQueries
{
    public async Task<AndroidItems<AndroidAttendanceSession>> ListAsync(AndroidSessions request, CancellationToken ct)
    {
        if (request.From == default || request.Until == default || request.Until < request.From ||
            request.Until.DayNumber - request.From.DayNumber > 366 || request.YearId == Guid.Empty || request.ClassId == Guid.Empty)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Khoảng ngày hoặc lớp/năm học không hợp lệ.");

        var query = db.AttendanceSessions.AsNoTracking().Where(x => x.Date >= request.From && x.Date <= request.Until &&
            (request.YearId == null || x.YearId == request.YearId) && (request.ClassId == null || x.ClassId == request.ClassId));
        if (!await scope.IsAdminAsync(request.ActorId, ct))
        {
            var assignments = scope.Assignments(request.ActorId);
            if (request.ClassId is { } classId && !await assignments.AnyAsync(x => x.ClassId == classId &&
                (request.YearId == null || x.YearId == request.YearId) &&
                x.FromDate <= request.Until && (x.UntilDate == null || request.From < x.UntilDate), ct))
                throw AndroidFailure.Forbidden();
            query = query.Where(session => assignments.Any(x => x.YearId == session.YearId && x.ClassId == session.ClassId &&
                x.FromDate <= session.Date && (x.UntilDate == null || session.Date < x.UntilDate)));
        }

        return new(await SummariesAsync(query, ct));
    }

    public async Task<AndroidRoster> StudentsAsync(Guid actorId, Guid sessionId, CancellationToken ct)
    {
        var session = await ScopedSessionAsync(actorId, sessionId, ct);
        var summary = (await SummariesAsync(db.AttendanceSessions.AsNoTracking().Where(x => x.Id == session.Id), ct)).Single();
        var rows = await RosterAsync(session.Id, AttendancePersonType.Student, ct);
        return new(summary, rows.Select(x => new AndroidStudentRow(x.Person.PersonId, x.Person.Code, x.Person.FullName,
            x.Person.SaintName, x.Person.FamilyName, x.Person.GivenName, x.Record?.Present == true, x.Record?.Id,
            x.Record?.CheckedInAtUtc, x.Record?.CheckedOutAtUtc, x.Record?.Version)).ToArray());
    }

    public async Task<AndroidItems<AndroidCatechistRow>> CatechistsAsync(Guid actorId, Guid sessionId, CancellationToken ct)
    {
        var session = await ScopedSessionAsync(actorId, sessionId, ct);
        var rows = await RosterAsync(session.Id, AttendancePersonType.Catechist, ct);
        return new(rows.Select(x => new AndroidCatechistRow(x.Person.PersonId, x.Person.Code, x.Person.FullName,
            x.Person.SaintName, x.Person.FamilyName, x.Person.GivenName,
            x.Record is { Present: true, CheckedInAtUtc: { } arrival } r ? new(r.Id, arrival, r.CheckedOutAtUtc, r.Version) : null)).ToArray());
    }

    internal async Task<AttendanceSession> ScopedSessionAsync(Guid actorId, Guid id, CancellationToken ct)
    {
        var session = await db.AttendanceSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            ?? throw new AndroidFailure(404, "SESSION_NOT_FOUND", "Không tìm thấy buổi điểm danh.");
        if (!await scope.IncludesAsync(actorId, session, ct))
            throw AndroidFailure.Forbidden();
        return session;
    }

    internal async Task<IReadOnlyList<AndroidAttendanceSession>> SummariesAsync(IQueryable<AttendanceSession> query, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var rows = await query.OrderBy(x => x.OpensAtUtc).ThenBy(x => x.Id).Select(x => new
        {
            Session = x,
            StudentCount = db.AttendanceRoster.Count(r => r.SessionId == x.Id && r.PersonType == AttendancePersonType.Student),
            PresentCount = db.AttendanceRecords.Count(r => r.SessionId == x.Id && r.Present && r.PersonType == AttendancePersonType.Student),
            CatechistCount = db.AttendanceRoster.Count(r => r.SessionId == x.Id && r.PersonType == AttendancePersonType.Catechist),
            CatechistPresentCount = db.AttendanceRecords.Count(r => r.SessionId == x.Id && r.Present && r.PersonType == AttendancePersonType.Catechist)
        }).ToListAsync(ct);
        return rows.Select(x =>
        {
            var session = x.Session;
            var status = session.Cancelled ? "Cancelled" : now < session.OpensAtUtc ? "Scheduled" :
                now < session.ClosesAtUtc ? "Open" : "Closed";
            return new AndroidAttendanceSession(session.Id, session.ClassId, session.ClassName, session.YearId,
                session.Date, session.OpensAtUtc, session.ClosesAtUtc, session.StudentAttendanceEnabled,
                session.CatechistAttendanceEnabled, session.Cancelled, status, session.Version,
                x.PresentCount, x.StudentCount, x.CatechistPresentCount, x.CatechistCount);
        }).ToArray();
    }

    private Task<List<RosterRecord>> RosterAsync(Guid sessionId, AttendancePersonType type, CancellationToken ct) =>
        (from person in db.AttendanceRoster.AsNoTracking()
         where person.SessionId == sessionId && person.PersonType == type
         join record in db.AttendanceRecords.AsNoTracking() on new { person.SessionId, person.PersonType, person.PersonId }
             equals new { record.SessionId, record.PersonType, record.PersonId } into records
         from record in records.DefaultIfEmpty()
         orderby person.GivenName, person.FamilyName, person.PersonId
         select new RosterRecord(person, record)).ToListAsync(ct);

    private sealed record RosterRecord(AttendanceRosterEntry Person, AttendanceRecord? Record);
}
