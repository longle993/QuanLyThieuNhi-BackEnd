using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CheckInOpsCorrections(AppDbContext db, AndroidAttendanceQueries queries, TimeProvider clock) : IOpsCorrections
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<OpsRoster> RosterAsync(LoadOpsRoster request, CancellationToken ct)
    {
        var session = await queries.ScopedSessionAsync(request.ActorId, request.SessionId, ct);
        var summary = (await queries.SummariesAsync(db.AttendanceSessions.AsNoTracking().Where(x => x.Id == session.Id), ct)).Single();
        var rows = await (
            from person in db.AttendanceRoster.AsNoTracking()
            where person.SessionId == session.Id
            join record in db.AttendanceRecords.AsNoTracking() on new { person.SessionId, person.PersonType, person.PersonId }
                equals new { record.SessionId, record.PersonType, record.PersonId } into records
            from record in records.DefaultIfEmpty()
            orderby person.GivenName, person.FamilyName, person.PersonId
            select new { Person = person, Record = record }).ToListAsync(ct);

        OpsRosterPerson[] For(AttendancePersonType type) => rows.Where(x => x.Person.PersonType == type)
            .Select(x => new OpsRosterPerson(x.Person.PersonId, type.ToString(), x.Person.FullName, x.Person.SaintName,
                x.Record is { } record ? ToDto(record) : null)).ToArray();

        return new(summary, For(AttendancePersonType.Student), For(AttendancePersonType.Catechist));
    }

    public async Task<AndroidItems<OpsCorrectionAudit>> HistoryAsync(LoadOpsCorrections request, CancellationToken ct)
    {
        await queries.ScopedSessionAsync(request.ActorId, request.SessionId, ct);
        var rows = await db.AttendanceCorrectionAudits.AsNoTracking().Where(x => x.SessionId == request.SessionId)
            .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id).ToListAsync(ct);
        return new(rows.Select(x => new OpsCorrectionAudit(x.Id, x.ActorId, x.PersonType.ToString(), x.PersonId, x.CreatedAtUtc,
            x.Reason, x.BeforeJson is { } before ? JsonSerializer.Deserialize<OpsAttendanceRecord>(before, JsonOptions) : null,
            JsonSerializer.Deserialize<OpsAttendanceRecord>(x.AfterJson, JsonOptions)!)).ToArray());
    }

    public async Task<OpsAttendanceRecord> CorrectAsync(CorrectOpsAttendance request, CancellationToken ct)
    {
        var input = request.Input;
        var reason = input.Reason?.Trim();
        if (reason is not { Length: > 0 and <= 500 } || request.PersonId == Guid.Empty)
            throw Validation("Cần nhập lý do chỉnh sửa từ 1 đến 500 ký tự.");
        var arrival = input.CheckedInAtUtc?.ToUniversalTime();
        var departure = input.CheckedOutAtUtc?.ToUniversalTime();
        if (input.Present ? arrival is null || departure < arrival : arrival is not null || departure is not null)
            throw Validation("Giờ vào, giờ ra không phù hợp với trạng thái có mặt.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-session:{request.SessionId:D}", ct);
        var session = await queries.ScopedSessionAsync(request.ActorId, request.SessionId, ct);
        var now = clock.GetUtcNow();
        if (session.Cancelled || now < session.OpensAtUtc)
            throw new AndroidFailure(409, "SESSION_NOT_EDITABLE", "Buổi đã hủy hoặc chưa mở.");
        var student = request.PersonType == AttendancePersonType.Student;
        if (student ? !session.StudentAttendanceEnabled : !session.CatechistAttendanceEnabled)
            throw new AndroidFailure(409, student ? "STUDENT_ATTENDANCE_DISABLED" : "CATECHIST_ATTENDANCE_DISABLED",
                "Buổi không bật điểm danh cho nhóm này.");

        if (!await db.AttendanceRoster.AnyAsync(x => x.SessionId == session.Id && x.PersonType == request.PersonType &&
            x.PersonId == request.PersonId, ct))
            throw new AndroidFailure(404, "ROSTER_PERSON_NOT_FOUND", "Hồ sơ không nằm trong roster của buổi.");

        var row = await db.AttendanceRecords.SingleOrDefaultAsync(x => x.SessionId == session.Id && x.PersonType == request.PersonType &&
            x.PersonId == request.PersonId, ct);
        if (row?.Version != input.ExpectedVersion)
            throw new AndroidFailure(409, "VERSION_CONFLICT", "Bản ghi điểm danh vừa thay đổi.");
        var before = row is null ? null : ToDto(row);
        if (row is null)
        {
            row = new AttendanceRecord
            {
                SessionId = session.Id, PersonType = request.PersonType, PersonId = request.PersonId, RecordedAtUtc = now
            };
            db.AttendanceRecords.Add(row);
        }
        row.Present = input.Present;
        row.CheckedInAtUtc = arrival;
        row.CheckedOutAtUtc = departure;
        row.Version = Guid.NewGuid();
        row.UpdatedAtUtc = now;
        session.Version = Guid.NewGuid();
        session.UpdatedAt = now;
        db.AttendanceSessions.Attach(session);
        db.Entry(session).Property(x => x.Version).IsModified = true;
        db.Entry(session).Property(x => x.UpdatedAt).IsModified = true;

        var after = ToDto(row);
        db.AttendanceCorrectionAudits.Add(new AttendanceCorrectionAudit
        {
            RecordId = row.Id, SessionId = session.Id, ActorId = request.ActorId, PersonType = request.PersonType,
            PersonId = request.PersonId, Reason = reason, CreatedAtUtc = now,
            BeforeJson = before is null ? null : JsonSerializer.Serialize(before, JsonOptions),
            AfterJson = JsonSerializer.Serialize(after, JsonOptions)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return after;
    }

    private static OpsAttendanceRecord ToDto(AttendanceRecord row) =>
        new(row.Id, row.Version, row.Present, row.CheckedInAtUtc, row.CheckedOutAtUtc,
            row.PersonType.ToString(), row.PersonId, row.UpdatedAtUtc);
    private static AndroidFailure Validation(string message) => new(400, "VALIDATION_ERROR", message);
}
