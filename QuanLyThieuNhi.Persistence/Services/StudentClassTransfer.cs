using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class StudentClassTransfer(AppDbContext db, CheckInOpsScope scope, TimeProvider clock)
    : IStudentClassTransfer
{
    public async Task<OpsTransferResult> TransferAsync(TransferOpsStudent request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.SourceClassId == input.TargetClassId || input.StudentId == Guid.Empty || input.EffectiveDate == default)
            throw AndroidFailure.Validation("Lớp nguồn, lớp đích, thiếu nhi hoặc ngày hiệu lực không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-enrollment:{input.YearId:D}:{input.StudentId:D}", ct);
        foreach (var classId in new[] { input.SourceClassId, input.TargetClassId }.Order())
            await AttendanceTransactions.LockClassAsync(db, classId, ct);
        var source = await scope.GetClassAsync(input.YearId, input.SourceClassId, ct);
        await scope.GetClassAsync(input.YearId, input.TargetClassId, ct);
        var date = input.EffectiveDate;
        if (date < source.From || date > source.Until || date < Today())
            throw AndroidFailure.Validation("Ngày chuyển lớp phải thuộc năm học và chưa qua.");
        await scope.RequireAsync(request.ActorId, input.YearId, input.SourceClassId, date, date, ct);
        await scope.RequireAsync(request.ActorId, input.YearId, input.TargetClassId, date, date, ct);
        if (!await db.ThieuNhis.AnyAsync(x => x.Id == input.StudentId && x.Status == UserStatus.Active, ct))
            throw new AndroidFailure(404, "STUDENT_NOT_FOUND", "Không tìm thấy thiếu nhi hoạt động.");

        var history = await db.AttendanceEnrollmentPeriods.Where(x => x.YearId == input.YearId && x.StudentId == input.StudentId)
            .OrderBy(x => x.FromDate).ToListAsync(ct);
        var now = clock.GetUtcNow();
        var current = history.SingleOrDefault(x => x.FromDate <= date && (x.UntilDate == null || date < x.UntilDate));
        if (history.Count == 0)
        {
            var enrollment = await db.GhiDanhs.AsNoTracking().SingleOrDefaultAsync(x => x.NamHocId == input.YearId &&
                x.ThieuNhiId == input.StudentId && x.Status == UserStatus.Active, ct);
            if (enrollment?.LopId != input.SourceClassId)
                throw TransferConflict();
            if (source.From < date)
                db.AttendanceEnrollmentPeriods.Add(NewPeriod(input.SourceClassId, source.From, date));
        }
        else if (current?.ClassId != input.SourceClassId)
        {
            throw TransferConflict();
        }

        var replacement = NewPeriod(input.TargetClassId, date, current?.UntilDate);
        if (current is not null && current.FromDate == date)
        {
            // A future transfer can be redirected on the same date without creating an empty interval.
            current.ClassId = input.TargetClassId;
            current.UpdatedAt = now;
            replacement = current;
        }
        else
        {
            if (current is not null)
            {
                current.UntilDate = date;
                current.UpdatedAt = now;
            }
            db.AttendanceEnrollmentPeriods.Add(replacement);
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(replacement.Id, input.YearId, input.StudentId, input.SourceClassId, input.TargetClassId, date);

        AttendanceEnrollmentPeriod NewPeriod(Guid classId, DateOnly from, DateOnly? until) => new()
        {
            YearId = input.YearId, StudentId = input.StudentId, ClassId = classId, FromDate = from, UntilDate = until, UpdatedAt = now
        };
    }

    private DateOnly Today() => AttendanceTime.LocalDate(clock.GetUtcNow());
    private static AndroidFailure TransferConflict() => new(409, "TRANSFER_CONFLICT", "Thiếu nhi không thuộc lớp nguồn vào ngày hiệu lực.");
}
