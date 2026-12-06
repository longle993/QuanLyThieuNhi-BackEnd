using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CatechistAssignments(AppDbContext db, CheckInOpsScope scope, TimeProvider clock)
    : ICatechistAssignments
{
    public async Task<AndroidItems<AndroidAssignment>> AssignmentsAsync(LoadOpsAssignments request, CancellationToken ct)
    {
        await scope.GetClassAsync(request.YearId, request.ClassId, ct);
        await scope.RequireAnyAsync(request.ActorId, request.YearId, request.ClassId, ct);
        return new(await db.CatechistAssignments.AsNoTracking().Where(x => x.YearId == request.YearId && x.ClassId == request.ClassId)
            .OrderBy(x => x.FromDate).ThenBy(x => x.Id)
            .Select(x => new AndroidAssignment(x.Id, x.YearId, x.ClassId, x.CatechistId, x.FromDate, x.UntilDate)).ToListAsync(ct));
    }

    public async Task<AndroidAssignment> SaveAssignmentAsync(SaveOpsAssignment request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.CatechistId == Guid.Empty || input.FromDate == default || input.UntilDate <= input.FromDate)
            throw AndroidFailure.Validation("Người được phân công hoặc khoảng ngày không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AttendanceTransactions.LockClassAsync(db, input.ClassId, ct);
        var cls = await scope.GetClassAsync(input.YearId, input.ClassId, ct);
        if (input.FromDate < cls.From || input.FromDate > cls.Until ||
            (input.UntilDate is { } end && end.DayNumber > cls.Until.DayNumber + 1))
            throw AndroidFailure.Validation("Khoảng phân công nằm ngoài năm học.");
        await scope.RequireAsync(request.ActorId, cls.YearId, cls.ClassId, input.FromDate,
            input.UntilDate?.AddDays(-1) ?? cls.Until, ct);
        if (!await db.GiaoLyViens.AnyAsync(x => x.Id == input.CatechistId && x.Status == UserStatus.Active, ct))
            throw new AndroidFailure(404, "CATECHIST_NOT_FOUND", "Không tìm thấy giáo lý viên hoạt động.");

        var assignment = request.Id is { } id
            ? await db.CatechistAssignments.SingleOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new AndroidFailure(404, "ASSIGNMENT_NOT_FOUND", "Không tìm thấy phân công.")
            : new CatechistAssignment();
        if (request.Id.HasValue)
        {
            if (assignment.YearId != input.YearId || assignment.ClassId != input.ClassId ||
                assignment.CatechistId != input.CatechistId)
                throw AndroidFailure.Validation("Giáo lý viên, lớp và năm học không đổi khi sửa phân công.");

            var today = Today();
            var affectedFrom = assignment.FromDate > today ? assignment.FromDate : today;
            var affectedUntil = assignment.UntilDate?.AddDays(-1) ?? cls.Until;
            if (affectedFrom <= affectedUntil)
                await scope.RequireAsync(request.ActorId, cls.YearId, cls.ClassId, affectedFrom, affectedUntil, ct);
            if (assignment.FromDate <= today &&
                (assignment.FromDate != input.FromDate ||
                    (assignment.UntilDate != input.UntilDate &&
                        (assignment.UntilDate <= today || input.UntilDate < today))))
                throw new AndroidFailure(409, "ASSIGNMENT_FROZEN", "Không thể thay đổi lịch sử phân công đã qua.");
        }

        if (await db.CatechistAssignments.AnyAsync(x => x.Id != assignment.Id && x.YearId == input.YearId &&
            x.ClassId == input.ClassId && x.CatechistId == input.CatechistId &&
            (input.UntilDate == null || x.FromDate < input.UntilDate) &&
            (x.UntilDate == null || input.FromDate < x.UntilDate), ct))
            throw new AndroidFailure(409, "ASSIGNMENT_CONFLICT", "Khoảng phân công này đã chồng lấn.");

        assignment.YearId = input.YearId;
        assignment.ClassId = input.ClassId;
        assignment.CatechistId = input.CatechistId;
        assignment.FromDate = input.FromDate;
        assignment.UntilDate = input.UntilDate;
        if (!request.Id.HasValue)
            db.CatechistAssignments.Add(assignment);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(assignment.Id, assignment.YearId, assignment.ClassId, assignment.CatechistId, assignment.FromDate, assignment.UntilDate);
    }

    private DateOnly Today() => AttendanceTime.LocalDate(clock.GetUtcNow());
}
