using System.Data;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AttendanceReports(AppDbContext db, AttendanceScope scope, TimeProvider clock) : IAttendanceReports
{
    public async Task<AttendanceReport> AttendanceAsync(AttendanceReportQuery request, CancellationToken ct)
    {
        var filter = request.Filters;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var sessions = await ScopedSessionsAsync(request.ActorId, filter, ct);
        var rows = Occurrences(sessions, filter.PersonType);
        var groups = rows.GroupBy(x => new { x.Person.PersonType, x.Person.PersonId });
        var totals = await rows.GroupBy(_ => 1).Select(group => new
        {
            Expected = group.Count(),
            Present = group.Count(x => x.Record != null && x.Record.Present)
        }).SingleOrDefaultAsync(ct);
        var count = await groups.CountAsync(ct);

        IReadOnlyList<AttendanceReportRow> items = [];
        if (TryOffset(filter, count, out var offset))
        {
            var page = await groups.Select(group => new
            {
                group.Key.PersonType,
                group.Key.PersonId,
                Expected = group.Count(),
                Present = group.Count(x => x.Record != null && x.Record.Present),
                FullName = group.OrderByDescending(x => x.Session.Date).ThenByDescending(x => x.Session.OpensAtUtc)
                    .ThenByDescending(x => x.Session.Id).Select(x => (x.Person.FamilyName + " " + x.Person.GivenName).Trim()).First(),
                SaintName = group.OrderByDescending(x => x.Session.Date).ThenByDescending(x => x.Session.OpensAtUtc)
                    .ThenByDescending(x => x.Session.Id).Select(x => x.Person.SaintName).First()
            }).OrderBy(x => x.FullName).ThenBy(x => x.PersonType).ThenBy(x => x.PersonId)
                .Skip(offset).Take(filter.PageSize).ToListAsync(ct);
            items = page.Select(x => new AttendanceReportRow(x.PersonId, x.PersonType.ToString(), x.FullName,
                x.SaintName, x.Expected, x.Present, x.Expected - x.Present)).ToArray();
        }

        await transaction.CommitAsync(ct);
        var expected = totals?.Expected ?? 0;
        var present = totals?.Present ?? 0;
        return new(items, count, filter.Page, filter.PageSize, expected, present, expected - present);
    }

    public async Task<AttendanceHistory> HistoryAsync(AttendanceHistoryQuery request, CancellationToken ct)
    {
        var sessions = await ScopedSessionsAsync(request.ActorId, request.Filters, ct);
        var rows = await Occurrences(sessions, request.Filters.PersonType)
            .Where(x => x.Person.PersonId == request.PersonId)
            .OrderByDescending(x => x.Session.Date).ThenByDescending(x => x.Session.OpensAtUtc).ThenBy(x => x.Session.Id)
            .Select(x => new AttendanceHistoryRow(x.Session.Id, x.Session.Date, x.Session.ClassName,
                x.Session.OpensAtUtc, x.Session.ClosesAtUtc, x.Record != null && x.Record.Present,
                x.Record == null ? null : x.Record.CheckedInAtUtc, x.Record == null ? null : x.Record.CheckedOutAtUtc))
            .ToListAsync(ct);
        return new(rows);
    }

    public async Task<TimingReport> TimingAsync(TimingReportQuery request, CancellationToken ct)
    {
        var filter = request.Filters;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var sessions = await ScopedSessionsAsync(request.ActorId, filter, ct);
        var violations = Occurrences(sessions, filter.PersonType).Where(x => x.Record != null && x.Record.Present &&
            x.Record.CheckedInAtUtc != null);

        violations = request.Violation switch
        {
            TimingViolation.Late => violations.Where(x => x.Record!.CheckedInAtUtc > x.Session.OpensAtUtc),
            TimingViolation.Early => violations.Where(x => x.Record!.CheckedOutAtUtc < x.Session.ClosesAtUtc),
            _ => violations.Where(x => x.Record!.CheckedInAtUtc > x.Session.OpensAtUtc ||
                x.Record.CheckedOutAtUtc < x.Session.ClosesAtUtc)
        };

        // Keep fractional parts of a minute. The day and time calculations also avoid the
        // Int32 limit of DATEDIFF(minute) across the full DateTimeOffset range.
        var timed =
            from x in violations
            let arrival = x.Record!.CheckedInAtUtc!.Value
            let departure = x.Record!.CheckedOutAtUtc
            let open = x.Session.OpensAtUtc
            let close = x.Session.ClosesAtUtc
            let lateDays = EF.Functions.DateDiffDay(open, arrival)
            let lateBoundary = EF.Functions.DateDiffMinute(open.TimeOfDay, arrival.TimeOfDay)
            let earlyDays = EF.Functions.DateDiffDay(departure, close)
            let earlyBoundary = EF.Functions.DateDiffMinute(departure.Value.TimeOfDay, close.TimeOfDay)
            select new
            {
                x.Session,
                x.Person,
                RecordId = x.Record!.Id,
                Arrival = arrival,
                Departure = departure,
                Late = arrival <= open ? 0L : 1440L * lateDays + lateBoundary +
                    (arrival.AddDays(-lateDays).AddMinutes(-lateBoundary) > open ? 1 : 0),
                Early = departure == null || departure >= close ? 0L : 1440L * earlyDays!.Value + earlyBoundary +
                    (close.AddDays(-earlyDays.Value).AddMinutes(-earlyBoundary) > departure ? 1 : 0)
            };

        var totals = await timed.GroupBy(_ => 1).Select(group => new
        {
            Total = group.Count(),
            Late = group.Sum(x => x.Late),
            Early = group.Sum(x => x.Early)
        }).SingleOrDefaultAsync(ct);
        var count = totals?.Total ?? 0;
        IReadOnlyList<TimingReportRow> items = [];
        if (TryOffset(filter, count, out var offset))
        {
            var page = await timed.OrderByDescending(x => x.Session.Date).ThenByDescending(x => x.Session.OpensAtUtc)
                .ThenBy(x => x.Session.Id).ThenBy(x => x.Person.PersonType).ThenBy(x => x.Person.PersonId)
                .Skip(offset).Take(filter.PageSize).Select(x => new
                {
                    x.Session.Id,
                    x.Session.Date,
                    x.Session.ClassId,
                    x.Session.ClassName,
                    x.Person.PersonId,
                    x.Person.PersonType,
                    x.Person.FamilyName,
                    x.Person.GivenName,
                    x.Person.SaintName,
                    x.Session.OpensAtUtc,
                    x.Session.ClosesAtUtc,
                    x.Arrival,
                    x.Departure,
                    x.Late,
                    x.Early,
                    Adjusted = db.AttendanceCorrectionAudits.Any(audit => audit.RecordId == x.RecordId)
                }).ToListAsync(ct);

            items = page.Select(x => new TimingReportRow(x.Id, x.Date, x.ClassId, x.ClassName, x.PersonId,
                x.PersonType.ToString(), $"{x.FamilyName} {x.GivenName}".Trim(), x.SaintName, x.OpensAtUtc, x.ClosesAtUtc,
                x.Arrival, x.Departure, x.Late, x.Early, x.Adjusted)).ToArray();
        }

        await transaction.CommitAsync(ct);
        return new(items, count, filter.Page, filter.PageSize, totals?.Late ?? 0, totals?.Early ?? 0);
    }

    private async Task<IQueryable<AttendanceSession>> ScopedSessionsAsync(Guid actorId, ReportFilters filter, CancellationToken ct)
    {
        var year = await db.NamHocs.AsNoTracking().Where(x => x.Id == filter.YearId)
            .Select(x => new { x.TuNgay, x.DenNgay }).SingleOrDefaultAsync(ct)
            ?? throw new AndroidFailure(404, "YEAR_NOT_FOUND", "Không tìm thấy năm học.");
        if (filter.FromDate < year.TuNgay || filter.UntilDate > year.DenNgay)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Khoảng báo cáo nằm ngoài năm học.");

        var now = clock.GetUtcNow();
        var sessions = db.AttendanceSessions.AsNoTracking().Where(x => x.YearId == filter.YearId && !x.Cancelled &&
            x.Date >= filter.FromDate && x.Date <= filter.UntilDate && x.ClosesAtUtc <= now &&
            (filter.ClassId == null || x.ClassId == filter.ClassId));

        if (!await scope.IsAdminAsync(actorId, ct))
        {
            var assignments = scope.Assignments(actorId).Where(x => x.YearId == filter.YearId);
            if (filter.ClassId is { } classId && !await assignments.AnyAsync(x => x.ClassId == classId &&
                x.FromDate <= filter.UntilDate && (x.UntilDate == null || filter.FromDate < x.UntilDate), ct))
                throw AndroidFailure.Forbidden();

            sessions = sessions.Where(session => assignments.Any(x => x.ClassId == session.ClassId &&
                x.FromDate <= session.Date && (x.UntilDate == null || session.Date < x.UntilDate)));
        }

        else if (filter.ClassId is { } classId &&
            !await db.Lops.AnyAsync(x => x.Id == classId && x.NamHocId == filter.YearId, ct) &&
            !await db.AttendanceSessions.AnyAsync(x => x.ClassId == classId && x.YearId == filter.YearId, ct))
        {
            throw new AndroidFailure(404, "CLASS_NOT_FOUND", "Không tìm thấy lớp trong năm học.");
        }

        return sessions;
    }

    private IQueryable<ReportOccurrence> Occurrences(IQueryable<AttendanceSession> sessions, AttendancePersonType? personType) =>
        from session in sessions
        join person in db.AttendanceRoster.AsNoTracking() on session.Id equals person.SessionId
        where (personType == null || person.PersonType == personType) &&
            (person.PersonType == AttendancePersonType.Student ? session.StudentAttendanceEnabled : session.CatechistAttendanceEnabled)
        join record in db.AttendanceRecords.AsNoTracking() on new { person.SessionId, person.PersonId, person.PersonType }
            equals new { record.SessionId, record.PersonId, record.PersonType } into records
        from record in records.DefaultIfEmpty()
        select new ReportOccurrence { Session = session, Person = person, Record = record };

    private static bool TryOffset(ReportFilters filter, int count, out int offset)
    {
        var start = (filter.Page - 1L) * filter.PageSize;
        offset = start < count ? (int)start : 0;
        return start < count;
    }

    private sealed class ReportOccurrence
    {
        public required AttendanceSession Session { get; init; }
        public required AttendanceRosterEntry Person { get; init; }
        public AttendanceRecord? Record { get; init; }
    }
}
