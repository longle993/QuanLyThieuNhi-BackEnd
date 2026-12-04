using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CheckInOpsCalendar(AppDbContext db, CheckInOpsScope scope, AndroidAttendanceQueries queries,
    AndroidAttendanceManagement management, TimeProvider clock) : IOpsCalendar
{
    public async Task<AndroidItems<WeeklySlotDto>> ListSlotsAsync(ListWeeklySlots request, CancellationToken ct)
    {
        await scope.GetClassAsync(request.YearId, request.ClassId, ct);
        await scope.RequireAnyAsync(request.ActorId, request.YearId, request.ClassId, ct);
        var slots = await db.WeeklyAttendanceSlots.AsNoTracking()
            .Where(x => x.YearId == request.YearId && x.ClassId == request.ClassId)
            .OrderBy(x => x.DayOfWeek).ThenBy(x => x.OpensAt).ThenBy(x => x.Id).ToListAsync(ct);
        var ids = slots.Select(x => x.Id).ToArray();
        var exceptions = (await db.WeeklyAttendanceExceptions.AsNoTracking().Where(x => ids.Contains(x.SlotId))
            .OrderBy(x => x.Date).ToListAsync(ct)).ToLookup(x => x.SlotId);
        return new(slots.Select(slot => ToDto(slot, exceptions[slot.Id])).ToArray());
    }

    public async Task<WeeklySlotDto> SaveSlotAsync(SaveWeeklySlot request, CancellationToken ct)
    {
        var input = request.Input;
        ValidateWindow(input.OpensAt, input.ClosesAt);
        if (!Enum.IsDefined(input.DayOfWeek) || input.FromDate == default || input.UntilDate <= input.FromDate)
            throw Validation("Thứ hoặc khoảng hiệu lực của lịch không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockClassAsync(input.ClassId, ct);
        var cls = await scope.GetClassAsync(input.YearId, input.ClassId, ct);
        ValidateEffective(input.FromDate, input.UntilDate, cls);
        await scope.RequireAsync(request.ActorId, cls.YearId, cls.ClassId, input.FromDate,
            input.UntilDate?.AddDays(-1) ?? cls.Until, ct);
        var slot = request.SlotId is { } id ? await GetSlotAsync(id, ct) : new WeeklyAttendanceSlot();
        if (request.SlotId.HasValue)
        {
            if (slot.YearId != input.YearId || slot.ClassId != input.ClassId)
                throw Validation("Không thể chuyển khung lịch sang lớp hoặc năm học khác.");
            await scope.RequireAsync(request.ActorId, cls.YearId, cls.ClassId, slot.FromDate,
                slot.UntilDate?.AddDays(-1) ?? cls.Until, ct);
            if (slot.Version != input.Version)
                throw new AndroidFailure(409, "VERSION_CONFLICT", "Khung lịch vừa được thay đổi.");
        }

        // Effective windows and daily time windows both have to overlap before a slot conflicts.
        if (await db.WeeklyAttendanceSlots.AnyAsync(x => x.Id != slot.Id && x.ClassId == input.ClassId &&
            x.DayOfWeek == input.DayOfWeek && (input.UntilDate == null || x.FromDate < input.UntilDate) &&
            (x.UntilDate == null || input.FromDate < x.UntilDate) &&
            x.OpensAt < input.ClosesAt && x.ClosesAt > input.OpensAt, ct))
            throw Conflict("Khung lịch này chồng lấn với khung lịch khác.");

        slot.YearId = input.YearId;
        slot.ClassId = input.ClassId;
        slot.DayOfWeek = input.DayOfWeek;
        slot.FromDate = input.FromDate;
        slot.UntilDate = input.UntilDate;
        slot.OpensAt = input.OpensAt;
        slot.ClosesAt = input.ClosesAt;
        slot.StudentAttendanceEnabled = input.StudentAttendanceEnabled;
        slot.CatechistAttendanceEnabled = input.CatechistAttendanceEnabled;
        slot.Version = Guid.NewGuid();
        slot.UpdatedAt = clock.GetUtcNow();
        if (!request.SlotId.HasValue)
            db.WeeklyAttendanceSlots.Add(slot);

        var exceptions = await db.WeeklyAttendanceExceptions.AsNoTracking().Where(x => x.SlotId == slot.Id)
            .OrderBy(x => x.Date).ToListAsync(ct);
        if (exceptions.Any(x => Matches(slot, x.Date) && !x.Cancelled &&
            (x.OpensAt ?? slot.OpensAt) >= (x.ClosesAt ?? slot.ClosesAt)))
            throw Validation("Giờ mới xung đột với ngoại lệ đang có.");
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToDto(slot, exceptions);
    }

    public async Task<WeeklyExceptionDto> SaveExceptionAsync(SaveWeeklyException request, CancellationToken ct)
    {
        var initial = await db.WeeklyAttendanceSlots.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.SlotId, ct)
            ?? throw SlotNotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockClassAsync(initial.ClassId, ct);
        var slot = await GetSlotAsync(request.SlotId, ct);
        await scope.RequireAsync(request.ActorId, slot.YearId, slot.ClassId, request.Date, request.Date, ct);
        if (!Matches(slot, request.Date))
            throw Validation("Ngày ngoại lệ không khớp lịch tuần.");
        var input = request.Input;
        var opensAt = input.OpensAt ?? slot.OpensAt;
        var closesAt = input.ClosesAt ?? slot.ClosesAt;
        if (!input.Cancelled)
            ValidateWindow(opensAt, closesAt);

        var occurrenceId = await db.AttendanceSessions.Where(x => x.WeeklySlotId == slot.Id && x.OccurrenceDate == request.Date)
            .Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
        AttendanceSession? occurrence = null;
        if (occurrenceId is { } id)
        {
            await AttendanceTransactions.LockAsync(db, $"attendance-session:{id:D}", ct);
            occurrence = await db.AttendanceSessions.SingleAsync(x => x.Id == id, ct);
        }
        var now = clock.GetUtcNow();
        var open = occurrence?.OpensAtUtc ?? CheckInOpsScope.LocalToUtc(request.Date, slot.OpensAt);
        if (open <= now || (!input.Cancelled && CheckInOpsScope.LocalToUtc(request.Date, opensAt) <= now))
            throw Conflict("Buổi đã mở không thể đổi ngoại lệ.");

        var exception = await db.WeeklyAttendanceExceptions.FindAsync([slot.Id, request.Date], ct);
        if (exception is null)
        {
            exception = new WeeklyAttendanceException { SlotId = slot.Id, Date = request.Date };
            db.WeeklyAttendanceExceptions.Add(exception);
        }
        exception.Cancelled = input.Cancelled;
        exception.OpensAt = input.OpensAt;
        exception.ClosesAt = input.ClosesAt;
        exception.StudentAttendanceEnabled = input.StudentAttendanceEnabled;
        exception.CatechistAttendanceEnabled = input.CatechistAttendanceEnabled;
        exception.UpdatedAt = now;
        if (occurrence is { ManuallyCancelled: false })
        {
            var target = new Occurrence(CheckInOpsScope.LocalToUtc(request.Date, opensAt),
                CheckInOpsScope.LocalToUtc(request.Date, closesAt),
                input.StudentAttendanceEnabled ?? slot.StudentAttendanceEnabled,
                input.CatechistAttendanceEnabled ?? slot.CatechistAttendanceEnabled, input.Cancelled);
            if (!target.Cancelled && await db.AttendanceSessions.AnyAsync(x => x.Id != occurrence.Id &&
                x.ClassId == slot.ClassId && !x.Cancelled &&
                (x.WeeklySlotId != null && x.OpensAtUtc < target.Closes && x.ClosesAtUtc > target.Opens ||
                 x.OpensAtUtc == target.Opens && x.ClosesAtUtc == target.Closes), ct))
                throw Conflict("Giờ ngoại lệ trùng với buổi đang có.");
            if (Changed(occurrence, target))
                Apply(occurrence, target, now);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return ToDto(exception);
    }

    public async Task<AndroidItems<AndroidAttendanceSession>> ListSessionsAsync(ListOpsSessions request, CancellationToken ct)
    {
        var period = request.Period;
        await ValidatePeriodAsync(request.ActorId, period, ct);
        return await ReadSessionsAsync(period, ct);
    }

    public async Task<AndroidItems<AndroidAttendanceSession>> GenerateAsync(GenerateOpsSessions request, CancellationToken ct)
    {
        var period = request.Period;
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockClassAsync(period.ClassId, ct);
        if (period.UntilDate.DayNumber - period.FromDate.DayNumber >= 31)
            throw Validation("Mỗi lần sinh buổi chỉ được chọn tối đa 31 ngày.");
        var cls = await ValidatePeriodAsync(request.ActorId, period, ct);
        var existingIds = await SessionRange(period).Select(x => x.Id).ToListAsync(ct);
        foreach (var id in existingIds.Order())
            await AttendanceTransactions.LockAsync(db, $"attendance-session:{id:D}", ct);

        var existing = await SessionRange(period).ToListAsync(ct);
        var occupied = await db.AttendanceRecords.AsNoTracking().Where(x => existingIds.Contains(x.SessionId))
            .Select(x => x.SessionId).Distinct().ToHashSetAsync(ct);
        var slots = await db.WeeklyAttendanceSlots.AsNoTracking().Where(x => x.YearId == period.YearId && x.ClassId == period.ClassId)
            .ToListAsync(ct);
        var slotIds = slots.Select(x => x.Id).ToArray();
        var exceptions = await db.WeeklyAttendanceExceptions.AsNoTracking()
            .Where(x => slotIds.Contains(x.SlotId) && x.Date >= period.FromDate && x.Date <= period.UntilDate)
            .ToDictionaryAsync(x => (x.SlotId, x.Date), ct);
        var planned = MakePlan(period, slots, exceptions);
        var now = clock.GetUtcNow();

        var additions = new List<AttendanceSession>();
        var adjustments = new List<(AttendanceSession Session, Occurrence? Planned)>();
        var matching = existing.Where(x => x.WeeklySlotId.HasValue && x.OccurrenceDate.HasValue)
            .ToDictionary(x => (x.WeeklySlotId!.Value, x.OccurrenceDate!.Value));
        foreach (var (identity, target) in planned)
        {
            if (matching.TryGetValue(identity, out var session))
            {
                if (!Frozen(session) && (target.Cancelled || target.Opens > now) && Changed(session, target))
                    adjustments.Add((session, target));
                continue;
            }
            if (target.Cancelled || target.Opens <= now)
                continue;
            var created = new AttendanceSession
            {
                YearId = period.YearId, ClassId = period.ClassId, ClassName = cls.Name, Date = identity.Item2,
                WeeklySlotId = identity.Item1, OccurrenceDate = identity.Item2
            };
            Apply(created, target, now);
            additions.Add(created);
        }
        foreach (var (identity, session) in matching)
            if (!planned.ContainsKey(identity) && !session.Cancelled && !Frozen(session))
                adjustments.Add((session, null));

        var updates = adjustments.ToDictionary(x => x.Session.Id, x => x.Planned);
        var final = existing.Where(x => !updates.ContainsKey(x.Id) && !x.Cancelled).Select(x => (x.OpensAtUtc, x.ClosesAtUtc, x.Date,
                Generated: x.WeeklySlotId.HasValue, Changed: false))
            .Concat(additions.Select(x => (x.OpensAtUtc, x.ClosesAtUtc, x.Date, Generated: true, Changed: true)))
            .Concat(adjustments.Where(x => x.Planned is { Cancelled: false })
                .Select(x => (OpensAtUtc: x.Planned!.Opens, ClosesAtUtc: x.Planned!.Closes, x.Session.Date, Generated: true, Changed: true)))
            .GroupBy(x => x.Date);
        foreach (var day in final)
        {
            var windows = day.OrderBy(x => x.OpensAtUtc).ToArray();
            for (var i = 0; i < windows.Length; i++)
                for (var j = i + 1; j < windows.Length && windows[j].OpensAtUtc < windows[i].ClosesAtUtc; j++)
                    if ((windows[i].Changed || windows[j].Changed) &&
                        (windows[i].Generated && windows[j].Generated ||
                        (windows[i].OpensAtUtc == windows[j].OpensAtUtc && windows[i].ClosesAtUtc == windows[j].ClosesAtUtc)))
                        throw Conflict("Buổi sinh tự động trùng khung với buổi đã có.");
        }

        // Temporarily release the active-window unique key when two future slots move.
        foreach (var (session, _) in adjustments)
            session.Cancelled = true;
        if (adjustments.Count > 0)
            await db.SaveChangesAsync(ct);
        foreach (var (session, target) in adjustments)
            Apply(session, target, now);
        db.AttendanceSessions.AddRange(additions);
        await db.SaveChangesAsync(ct);
        foreach (var session in additions)
            await management.SnapshotAsync(session, ct);
        await RefreshFutureRostersAsync(existing.Where(x => x.WeeklySlotId.HasValue && !x.Cancelled && !Frozen(x)).ToArray(), ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return await ReadSessionsAsync(period, ct);

        bool Frozen(AttendanceSession session) => session.ManuallyCancelled || session.OpensAtUtc <= now || occupied.Contains(session.Id);
    }

    private async Task RefreshFutureRostersAsync(AttendanceSession[] sessions, CancellationToken ct)
    {
        if (sessions.Length == 0)
            return;
        var ids = sessions.Select(x => x.Id).ToArray();
        var snapshots = (await db.AttendanceRoster.AsNoTracking().Where(x => ids.Contains(x.SessionId)).ToListAsync(ct))
            .ToLookup(x => x.SessionId);
        foreach (var session in sessions)
        {
            var proposed = await management.BuildRosterAsync(session, ct);
            if (snapshots[session.Id].Select(RosterValue).ToHashSet().SetEquals(proposed.Select(RosterValue)))
                continue;
            await db.AttendanceRoster.Where(x => x.SessionId == session.Id).ExecuteDeleteAsync(ct);
            db.AttendanceRoster.AddRange(proposed);
            session.Version = Guid.NewGuid();
            session.UpdatedAt = clock.GetUtcNow();
        }

        static (AttendancePersonType, Guid, string, string, string, string) RosterValue(AttendanceRosterEntry entry) =>
            (entry.PersonType, entry.PersonId, entry.Code, entry.SaintName, entry.FamilyName, entry.GivenName);
    }

    private async Task<CheckInOpsScope.OpsClass> ValidatePeriodAsync(Guid actor, OpsPeriod period, CancellationToken ct)
    {
        if (period.FromDate == default || period.UntilDate < period.FromDate)
            throw Validation("Khoảng ngày không hợp lệ.");
        var cls = await scope.GetClassAsync(period.YearId, period.ClassId, ct);
        if (period.FromDate < cls.From || period.UntilDate > cls.Until)
            throw Validation("Khoảng ngày nằm ngoài năm học.");
        await scope.RequireAsync(actor, period.YearId, period.ClassId, period.FromDate, period.UntilDate, ct);
        return cls;
    }

    private Task LockClassAsync(Guid id, CancellationToken ct) => AttendanceTransactions.LockAsync(db, $"attendance-class:{id:D}", ct);
    private IQueryable<AttendanceSession> SessionRange(OpsPeriod p) => db.AttendanceSessions.Where(x => x.YearId == p.YearId &&
        x.ClassId == p.ClassId && x.Date >= p.FromDate && x.Date <= p.UntilDate);
    private async Task<AndroidItems<AndroidAttendanceSession>> ReadSessionsAsync(OpsPeriod p, CancellationToken ct) =>
        new(await queries.SummariesAsync(SessionRange(p).AsNoTracking(), ct));
    private async Task<WeeklyAttendanceSlot> GetSlotAsync(Guid id, CancellationToken ct) =>
        await db.WeeklyAttendanceSlots.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw SlotNotFound();

    private static Dictionary<(Guid, DateOnly), Occurrence> MakePlan(OpsPeriod period, IReadOnlyList<WeeklyAttendanceSlot> slots,
        IReadOnlyDictionary<(Guid, DateOnly), WeeklyAttendanceException> exceptions)
    {
        var rows = new Dictionary<(Guid, DateOnly), Occurrence>();
        for (var day = period.FromDate.DayNumber; day <= period.UntilDate.DayNumber; day++)
        {
            var date = DateOnly.FromDayNumber(day);
            foreach (var slot in slots.Where(x => Matches(x, date)))
            {
                var key = (slot.Id, date);
                var exception = exceptions.GetValueOrDefault(key);
                var open = exception?.OpensAt ?? slot.OpensAt;
                var close = exception?.ClosesAt ?? slot.ClosesAt;
                rows[key] = new(CheckInOpsScope.LocalToUtc(date, open), CheckInOpsScope.LocalToUtc(date, close),
                    exception?.StudentAttendanceEnabled ?? slot.StudentAttendanceEnabled,
                    exception?.CatechistAttendanceEnabled ?? slot.CatechistAttendanceEnabled, exception?.Cancelled == true);
            }
        }
        return rows;
    }

    private static bool Matches(WeeklyAttendanceSlot slot, DateOnly date) => slot.DayOfWeek == date.DayOfWeek &&
        slot.FromDate <= date && (slot.UntilDate == null || date < slot.UntilDate);

    private static bool Changed(AttendanceSession row, Occurrence expected) =>
        row.Cancelled != expected.Cancelled || (!expected.Cancelled && (row.OpensAtUtc != expected.Opens || row.ClosesAtUtc != expected.Closes ||
        row.StudentAttendanceEnabled != expected.StudentEnabled || row.CatechistAttendanceEnabled != expected.CatechistEnabled));

    private static void Apply(AttendanceSession row, Occurrence? expected, DateTimeOffset now)
    {
        row.Cancelled = expected is null || expected.Cancelled;
        if (expected is { Cancelled: false })
        {
            row.OpensAtUtc = expected.Opens;
            row.ClosesAtUtc = expected.Closes;
            row.StudentAttendanceEnabled = expected.StudentEnabled;
            row.CatechistAttendanceEnabled = expected.CatechistEnabled;
        }
        row.Version = Guid.NewGuid();
        row.UpdatedAt = now;
    }

    private static void ValidateEffective(DateOnly from, DateOnly? until, CheckInOpsScope.OpsClass cls)
    {
        if (from < cls.From || from > cls.Until || (until.HasValue && until.Value.DayNumber > cls.Until.DayNumber + 1))
            throw Validation("Ngày hiệu lực nằm ngoài năm học.");
    }

    private static void ValidateWindow(TimeOnly open, TimeOnly close)
    {
        if (open >= close)
            throw Validation("Giờ mở phải trước giờ đóng.");
    }

    private static WeeklySlotDto ToDto(WeeklyAttendanceSlot x, IEnumerable<WeeklyAttendanceException> exceptions) =>
        new(x.Id, x.Version, x.YearId, x.ClassId, x.DayOfWeek, x.FromDate, x.UntilDate, x.OpensAt, x.ClosesAt,
            x.StudentAttendanceEnabled, x.CatechistAttendanceEnabled, exceptions.Select(ToDto).ToArray());

    private static WeeklyExceptionDto ToDto(WeeklyAttendanceException x) =>
        new(x.Date, x.Cancelled, x.OpensAt, x.ClosesAt, x.StudentAttendanceEnabled, x.CatechistAttendanceEnabled);

    private static AndroidFailure Validation(string message) => new(400, "VALIDATION_ERROR", message);
    private static AndroidFailure Conflict(string message) => new(409, "SCHEDULE_CONFLICT", message);
    private static AndroidFailure SlotNotFound() => new(404, "SCHEDULE_NOT_FOUND", "Không tìm thấy khung lịch.");
    private sealed record Occurrence(DateTimeOffset Opens, DateTimeOffset Closes, bool StudentEnabled, bool CatechistEnabled, bool Cancelled);
}
