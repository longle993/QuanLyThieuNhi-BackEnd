using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CheckInOpsPeople(AppDbContext db, AttendanceScope attendanceScope, CheckInOpsScope scope, IPermissionService permissions, TimeProvider clock)
    : IOpsPeople
{
    public async Task<OpsCatalogResult> CatalogAsync(LoadOpsCatalog request, CancellationToken ct)
    {
        if (request.YearId == Guid.Empty || request.ClassId == Guid.Empty || request.ClassId.HasValue && !request.YearId.HasValue)
            throw Validation("Cần chọn năm học hợp lệ cho lớp.");
        var date = request.OnDate ?? Today();
        var yearQuery = db.NamHocs.AsNoTracking();
        var classQuery = db.Lops.AsNoTracking().Where(x => request.YearId == null || x.NamHocId == request.YearId);
        if (!await attendanceScope.IsAdminAsync(request.ActorId, ct))
        {
            var assignments = attendanceScope.Assignments(request.ActorId);
            yearQuery = yearQuery.Where(year => assignments.Any(x => x.YearId == year.Id));
            classQuery = classQuery.Where(lop => assignments.Any(x => x.YearId == lop.NamHocId && x.ClassId == lop.Id));
        }

        var years = await yearQuery.OrderByDescending(x => x.TuNgay).ThenBy(x => x.Id)
            .Select(x => new AndroidYear(x.Id, x.TenNamHoc, x.TuNgay, x.DenNgay, x.Status == UserStatus.Active)).ToListAsync(ct);
        var classes = await classQuery.OrderBy(x => x.TenLop).ThenBy(x => x.Id)
            .Select(x => new OpsCatalogClass(x.Id, x.NamHocId, x.TenLop)).ToListAsync(ct);
        if (request.ClassId is not { } classId)
            return new(years, classes, [], []);

        var cls = await scope.GetClassAsync(request.YearId!.Value, classId, ct);
        await scope.RequireAsync(request.ActorId, cls.YearId, cls.ClassId, date, date, ct);
        var students = await AttendanceEnrollmentResolver.StudentsForClass(db, cls.YearId, cls.ClassId, date)
            .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem)
            .Select(x => new OpsCatalogPerson(x.Id, x.HoTenDem + " " + x.Ten, x.TenThanh)).ToListAsync(ct);
        var directory = db.GiaoLyViens.AsNoTracking().Where(x => x.Status == UserStatus.Active);
        var grants = await permissions.GetPermissionAsync(request.ActorId, ct);
        var prefix = FunctionIds.PhanCongGiaoLyVien + ":";
        if (!grants.Contains(prefix + ActionIds.Create) && !grants.Contains(prefix + ActionIds.Update))
        {
            if (!grants.Contains(prefix + ActionIds.View))
                return new(years, classes, students, []);
            directory = directory.Where(person => db.CatechistAssignments.Any(x =>
                x.YearId == cls.YearId && x.ClassId == cls.ClassId && x.CatechistId == person.Id));
        }
        var teachers = await directory.OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem)
            .Select(x => new OpsCatalogPerson(x.Id, x.HoTenDem + " " + x.Ten, x.TenThanh)).ToListAsync(ct);
        return new(years, classes, students, teachers);
    }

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
            throw Validation("Người được phân công hoặc khoảng ngày không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockClassAsync(input.ClassId, ct);
        var cls = await scope.GetClassAsync(input.YearId, input.ClassId, ct);
        if (input.FromDate < cls.From || input.FromDate > cls.Until ||
            (input.UntilDate is { } end && end.DayNumber > cls.Until.DayNumber + 1))
            throw Validation("Khoảng phân công nằm ngoài năm học.");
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
                throw Validation("Giáo lý viên, lớp và năm học không đổi khi sửa phân công.");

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

    public async Task<OpsTransferResult> TransferAsync(TransferOpsStudent request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.SourceClassId == input.TargetClassId || input.StudentId == Guid.Empty || input.EffectiveDate == default)
            throw Validation("Lớp nguồn, lớp đích, thiếu nhi hoặc ngày hiệu lực không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await AttendanceTransactions.LockAsync(db, $"attendance-enrollment:{input.YearId:D}:{input.StudentId:D}", ct);
        foreach (var classId in new[] { input.SourceClassId, input.TargetClassId }.Order())
            await LockClassAsync(classId, ct);
        var source = await scope.GetClassAsync(input.YearId, input.SourceClassId, ct);
        await scope.GetClassAsync(input.YearId, input.TargetClassId, ct);
        var date = input.EffectiveDate;
        if (date < source.From || date > source.Until || date < Today())
            throw Validation("Ngày chuyển lớp phải thuộc năm học và chưa qua.");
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

    private DateOnly Today() => CheckInOpsScope.LocalDate(clock.GetUtcNow());
    private Task LockClassAsync(Guid id, CancellationToken ct) => AttendanceTransactions.LockAsync(db, $"attendance-class:{id:D}", ct);
    private static AndroidFailure Validation(string message) => new(400, "VALIDATION_ERROR", message);
    private static AndroidFailure TransferConflict() => new(409, "TRANSFER_CONFLICT", "Thiếu nhi không thuộc lớp nguồn vào ngày hiệu lực.");
}
