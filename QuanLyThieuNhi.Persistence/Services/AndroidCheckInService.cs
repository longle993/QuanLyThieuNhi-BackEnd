using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AndroidCheckInService(AppDbContext db, AndroidAttendanceQueries queries, TimeProvider clock)
    : IAndroidCheckIn
{
    public async Task<AndroidCheckInResult> RecordAsync(RecordAndroidCheckIn request, CancellationToken ct)
    {
        var credential = request.Credential.Trim();
        if (credential.Length is < 1 or > 512 ||
            request.ClientRequestId.Length is < 1 or > 120 || string.IsNullOrWhiteSpace(request.ClientRequestId) ||
            request.Method is not ("QR" or "Barcode"))
            throw new AndroidFailure(400, "VALIDATION_ERROR", "Mã thẻ, khóa yêu cầu hoặc cách điểm danh không hợp lệ.");

        var key = Hash(request.ClientRequestId);
        var credentialHash = Hash(credential);
        var fingerprint = Hash(JsonSerializer.Serialize(new { request.SessionId, request.PersonType, credentialHash, request.Method }));
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-receipt:{request.ActorId:D}:{key}", ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-session:{request.SessionId:D}", ct);
        var session = await queries.ScopedSessionAsync(request.ActorId, request.SessionId, ct);
        var receipt = await db.AttendanceReceipts.AsNoTracking().SingleOrDefaultAsync(x =>
            x.ActorId == request.ActorId && x.RequestKeyHash == key, ct);
        if (receipt is not null)
        {
            if (receipt.Fingerprint != fingerprint)
                throw new AndroidFailure(409, "IDEMPOTENCY_CONFLICT", "Khóa yêu cầu đã được dùng cho lượt quét khác.");
            return JsonSerializer.Deserialize<AndroidCheckInResult>(receipt.ResultJson)!;
        }

        var now = clock.GetUtcNow();
        if (session.Cancelled || now < session.OpensAtUtc || now >= session.ClosesAtUtc)
            throw new AndroidFailure(409, "SESSION_CLOSED", "Buổi điểm danh đã đóng hoặc chưa mở.");
        var student = request.PersonType == AttendancePersonType.Student;
        if (student ? !session.StudentAttendanceEnabled : !session.CatechistAttendanceEnabled)
            throw new AndroidFailure(409, student ? "STUDENT_ATTENDANCE_DISABLED" : "CATECHIST_ATTENDANCE_DISABLED",
                "Buổi này không bật điểm danh cho nhóm đã chọn.");

        var personId = await ResolvePersonAsync(credential, credentialHash, request.PersonType, ct);
        var person = await db.AttendanceRoster.AsNoTracking().SingleOrDefaultAsync(x =>
            x.SessionId == session.Id && x.PersonType == request.PersonType && x.PersonId == personId, ct)
            ?? throw new AndroidFailure(409, "WRONG_CLASS", "Hồ sơ không thuộc danh sách điểm danh của buổi.");

        var record = await db.AttendanceRecords.AsNoTracking().SingleOrDefaultAsync(x =>
            x.SessionId == session.Id && x.PersonType == request.PersonType && x.PersonId == personId, ct);
        var created = record is null;
        if (created)
        {
            record = new AttendanceRecord
            {
                SessionId = session.Id, PersonType = request.PersonType, PersonId = personId, RecordedAtUtc = now,
                CheckedInAtUtc = now, UpdatedAtUtc = now
            };
            db.AttendanceRecords.Add(record);
            session.Version = Guid.NewGuid();
            session.UpdatedAt = now;
            db.AttendanceSessions.Attach(session);
            db.Entry(session).Property(x => x.Version).IsModified = true;
            db.Entry(session).Property(x => x.UpdatedAt).IsModified = true;
            db.AttendanceAudits.Add(new AttendanceAudit
            {
                ActorId = request.ActorId, RecordId = record.Id, CreatedAtUtc = now, Method = request.Method
            });
        }

        var result = new AndroidCheckInResult(created ? "Created" : "AlreadyCheckedIn", record!.Id, personId,
            $"{person.SaintName} {person.FullName}".Trim(),
            person.Code, record.Present, record.CheckedInAtUtc ?? record.RecordedAtUtc, record.Version, request.PersonType.ToString());
        db.AttendanceReceipts.Add(new AttendanceReceipt
        {
            ActorId = request.ActorId, RequestKeyHash = key, Fingerprint = fingerprint, ResultJson = JsonSerializer.Serialize(result)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    private async Task<Guid> ResolvePersonAsync(string credential, string hash, AttendancePersonType expected, CancellationToken ct)
    {
        var qr = credential.Length == 64
            ? await db.PersonQrCodes.AsNoTracking().SingleOrDefaultAsync(x => x.Code == credential && x.Status == UserStatus.Active, ct)
            : null;
        AttendancePersonType actual;
        Guid id;
        if (qr is not null && string.Equals(qr.Code, credential, StringComparison.OrdinalIgnoreCase))
        {
            actual = qr.ThieuNhiId.HasValue ? AttendancePersonType.Student : AttendancePersonType.Catechist;
            id = (qr.ThieuNhiId ?? qr.GiaoLyVienId)!.Value;
        }
        else
        {
            var legacy = await db.LegacyCheckInCredentials.AsNoTracking().SingleOrDefaultAsync(x => x.TokenHash == hash, ct);
            if (legacy is null || legacy.RevokedAtUtc is not null)
                throw InvalidCredential();
            actual = legacy.PersonType;
            id = legacy.PersonId;
        }

        if (actual != expected)
            throw new AndroidFailure(400, "WRONG_CARD_TYPE", "Mã thẻ không thuộc nhóm điểm danh đã chọn.");

        var active = actual == AttendancePersonType.Student
            ? await db.ThieuNhis.AnyAsync(x => x.Id == id && x.Status == UserStatus.Active, ct)
            : await db.GiaoLyViens.AnyAsync(x => x.Id == id && x.Status == UserStatus.Active, ct);
        return active ? id : throw InvalidCredential();
    }

    private static AndroidFailure InvalidCredential() =>
        new(400, "CREDENTIAL_INVALID", "Thẻ không hợp lệ hoặc đã được thu hồi.");

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
