using System.Data;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AndroidAttendanceManagement(AppDbContext db, AndroidAttendanceQueries queries, TimeProvider clock)
    : IManageAndroidAttendance
{
    public async Task<Guid> CreateSessionAsync(CreateAttendanceSession request, CancellationToken ct)
    {
        if (request.OpensAtUtc >= request.ClosesAtUtc || request.Date == default ||
            DateOnly.FromDateTime(request.OpensAtUtc.ToOffset(TimeSpan.FromHours(7)).DateTime) != request.Date)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Ngày hoặc khung giờ của buổi không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-class:{request.ClassId:D}", ct);
        var cls = await ResolveClassAsync(request.YearId, request.ClassId, ct);
        if (request.Date < cls.From || request.Date > cls.Until)
            throw new AndroidFailure(400, "INVALID_DATE", "Ngày điểm danh nằm ngoài năm học.");
        if (await db.AttendanceSessions.AnyAsync(x => x.ClassId == request.ClassId &&
            x.OpensAtUtc == request.OpensAtUtc && x.ClosesAtUtc == request.ClosesAtUtc, ct))
            throw new AndroidFailure(409, "SESSION_CONFLICT", "Khung giờ này đã có buổi điểm danh.");

        var session = new AttendanceSession
        {
            YearId = request.YearId, ClassId = request.ClassId, ClassName = cls.Name, Date = request.Date,
            OpensAtUtc = request.OpensAtUtc.ToUniversalTime(), ClosesAtUtc = request.ClosesAtUtc.ToUniversalTime(),
            StudentAttendanceEnabled = request.StudentAttendanceEnabled,
            CatechistAttendanceEnabled = request.CatechistAttendanceEnabled, UpdatedAt = clock.GetUtcNow()
        };
        db.AttendanceSessions.Add(session);
        await db.SaveChangesAsync(ct);
        await SnapshotAsync(session, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return session.Id;
    }

    public async Task<AndroidAttendanceSession> GetSessionAsync(Guid id, CancellationToken ct) =>
        (await queries.SummariesAsync(db.AttendanceSessions.AsNoTracking().Where(x => x.Id == id), ct)).SingleOrDefault()
        ?? throw NotFound();

    public async Task CancelAsync(Guid id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-session:{id:D}", ct);
        var session = await GetEntityAsync(id, ct);
        if (!session.Cancelled || !session.ManuallyCancelled)
        {
            session.Cancelled = true;
            session.ManuallyCancelled = true;
            Touch(session);
            await db.SaveChangesAsync(ct);
        }
        await transaction.CommitAsync(ct);
    }

    public async Task SyncAsync(Guid id, CancellationToken ct)
    {
        var classId = await db.AttendanceSessions.Where(x => x.Id == id).Select(x => (Guid?)x.ClassId)
            .SingleOrDefaultAsync(ct) ?? throw NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-class:{classId:D}", ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-session:{id:D}", ct);
        var session = await GetEntityAsync(id, ct);
        if (session.Cancelled || clock.GetUtcNow() >= session.OpensAtUtc ||
            await db.AttendanceRecords.AnyAsync(x => x.SessionId == id, ct))
            throw new AndroidFailure(409, "ROSTER_FROZEN", "Danh sách điểm danh đã được khóa.");

        await db.AttendanceRoster.Where(x => x.SessionId == id).ExecuteDeleteAsync(ct);
        await SnapshotAsync(session, ct);
        Touch(session);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<Guid> CreateAssignmentAsync(CreateCatechistAssignment request, CancellationToken ct)
    {
        if (request.FromDate == default || request.UntilDate <= request.FromDate)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Khoảng thời gian phân công không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-class:{request.ClassId:D}", ct);
        var cls = await ResolveClassAsync(request.YearId, request.ClassId, ct);
        if (request.FromDate < cls.From || request.FromDate > cls.Until ||
            (request.UntilDate is { } until && until.DayNumber > cls.Until.DayNumber + 1))
            throw new AndroidFailure(400, "INVALID_DATE", "Khoảng phân công nằm ngoài năm học.");
        if (!await db.GiaoLyViens.AnyAsync(x => x.Id == request.CatechistId && x.Status == UserStatus.Active, ct))
            throw new AndroidFailure(404, "CATECHIST_NOT_FOUND", "Không tìm thấy giáo lý viên hoạt động.");
        if (await db.CatechistAssignments.AnyAsync(x => x.ClassId == request.ClassId && x.CatechistId == request.CatechistId &&
            (request.UntilDate == null || x.FromDate < request.UntilDate) &&
            (x.UntilDate == null || request.FromDate < x.UntilDate), ct))
            throw new AndroidFailure(409, "ASSIGNMENT_CONFLICT", "Khoảng phân công này đã chồng lấn.");

        var assignment = new CatechistAssignment
        {
            YearId = request.YearId, ClassId = request.ClassId, CatechistId = request.CatechistId,
            FromDate = request.FromDate, UntilDate = request.UntilDate
        };
        db.CatechistAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return assignment.Id;
    }

    public async Task<AndroidAssignment> GetAssignmentAsync(Guid id, CancellationToken ct) =>
        await db.CatechistAssignments.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new AndroidAssignment(x.Id, x.YearId, x.ClassId, x.CatechistId, x.FromDate, x.UntilDate))
            .SingleOrDefaultAsync(ct) ?? throw AssignmentNotFound();

    public async Task DeleteAssignmentAsync(Guid id, CancellationToken ct)
    {
        if (await db.CatechistAssignments.Where(x => x.Id == id).ExecuteDeleteAsync(ct) == 0)
            throw AssignmentNotFound();
    }

    internal async Task SnapshotAsync(AttendanceSession session, CancellationToken ct) =>
        db.AttendanceRoster.AddRange(await BuildRosterAsync(session, ct));

    internal async Task<IReadOnlyList<AttendanceRosterEntry>> BuildRosterAsync(AttendanceSession session, CancellationToken ct)
    {
        var children = await AttendanceEnrollmentResolver.StudentsForClass(db, session.YearId, session.ClassId, session.Date)
            .ToListAsync(ct);
        var teachers = await (
            from assignment in db.CatechistAssignments.AsNoTracking()
            join teacher in db.GiaoLyViens.AsNoTracking() on assignment.CatechistId equals teacher.Id
            where assignment.YearId == session.YearId && assignment.ClassId == session.ClassId &&
                assignment.FromDate <= session.Date && (assignment.UntilDate == null || session.Date < assignment.UntilDate) &&
                teacher.Status == UserStatus.Active
            select teacher).Distinct().ToListAsync(ct);

        return children.Select(x => Entry(x, AttendancePersonType.Student))
            .Concat(teachers.Select(x => Entry(x, AttendancePersonType.Catechist))).ToArray();

        AttendanceRosterEntry Entry(Domain.Entities.BaseUserEntity person, AttendancePersonType type) => new()
        {
            SessionId = session.Id, PersonType = type, PersonId = person.Id,
            Code = type == AttendancePersonType.Catechist ? "GLV-" + person.Id.ToString("N")[..8].ToUpperInvariant()
                : person.Id.ToString("D"),
            SaintName = person.TenThanh, FamilyName = person.HoTenDem, GivenName = person.Ten
        };
    }

    private async Task<ClassScope> ResolveClassAsync(Guid year, Guid cls, CancellationToken ct)
    {
        if (year == Guid.Empty || cls == Guid.Empty)
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Cần lớp và năm học hợp lệ.");

        return await db.Lops.AsNoTracking().Where(x => x.Id == cls && x.NamHocId == year)
            .Select(x => new ClassScope(x.TenLop, x.NamHoc.TuNgay, x.NamHoc.DenNgay)).SingleOrDefaultAsync(ct)
            ?? throw new AndroidFailure(404, "CLASS_NOT_FOUND", "Không tìm thấy lớp thuộc năm học đã chọn.");
    }

    private async Task<AttendanceSession> GetEntityAsync(Guid id, CancellationToken ct) =>
        await db.AttendanceSessions.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw NotFound();

    private void Touch(AttendanceSession session)
    {
        session.UpdatedAt = clock.GetUtcNow();
        session.Version = Guid.NewGuid();
    }

    private static AndroidFailure NotFound() => new(404, "SESSION_NOT_FOUND", "Không tìm thấy buổi điểm danh.");
    private static AndroidFailure AssignmentNotFound() => new(404, "ASSIGNMENT_NOT_FOUND", "Không tìm thấy phân công.");
    private sealed record ClassScope(string Name, DateOnly From, DateOnly Until);
}
