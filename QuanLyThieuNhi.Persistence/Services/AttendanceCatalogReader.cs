using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Common.Catalog;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Queries.Android;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AttendanceCatalogReader(AppDbContext db, AttendanceScope attendanceScope, CheckInOpsScope scope,
    IPermissionService permissions, TimeProvider clock) : IAttendanceCatalogReader
{
    public async Task<IReadOnlyList<AndroidYear>> YearsAsync(Guid actorId, CancellationToken ct)
    {
        var years = db.NamHocs.AsNoTracking();
        if (!await attendanceScope.IsAdminAsync(actorId, ct))
        {
            var assignments = attendanceScope.Assignments(actorId);
            years = years.Where(year => assignments.Any(x => x.YearId == year.Id));
        }

        return await years.OrderByDescending(x => x.TuNgay).ThenBy(x => x.Id)
            .Select(x => new AndroidYear(x.Id, x.TenNamHoc, x.TuNgay, x.DenNgay, x.Status == UserStatus.Active)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpsCatalogClass>> ClassesAsync(Guid actorId, Guid? yearId, CancellationToken ct)
    {
        if (yearId == Guid.Empty)
            throw AndroidFailure.Validation("Cần chọn năm học hợp lệ cho lớp.");

        var classes = db.Lops.AsNoTracking().Where(x => yearId == null || x.NamHocId == yearId);
        if (!await attendanceScope.IsAdminAsync(actorId, ct))
        {
            var assignments = attendanceScope.Assignments(actorId);
            classes = classes.Where(lop => assignments.Any(x => x.YearId == lop.NamHocId && x.ClassId == lop.Id));
        }

        return await classes.OrderBy(x => x.TenLop).ThenBy(x => x.Id)
            .Select(x => new OpsCatalogClass(x.Id, x.NamHocId, x.TenLop)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpsCatalogPerson>> StudentsAsync(Guid actorId, Guid yearId, Guid classId, DateOnly? onDate, CancellationToken ct)
    {
        var date = onDate ?? Today();
        await RequireCatalogClassAsync(actorId, yearId, classId, date, ct);

        return await AttendanceEnrollmentResolver.StudentsForClass(db, yearId, classId, date)
            .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem)
            .Select(x => new OpsCatalogPerson(x.Id, x.HoTenDem + " " + x.Ten, x.TenThanh)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpsCatalogPerson>> CatechistsAsync(Guid actorId, Guid yearId, Guid classId, DateOnly? onDate, CancellationToken ct)
    {
        var date = onDate ?? Today();
        await RequireCatalogClassAsync(actorId, yearId, classId, date, ct);

        var directory = db.GiaoLyViens.AsNoTracking().Where(x => x.Status == UserStatus.Active);
        var grants = await permissions.GetPermissionAsync(actorId, ct);
        var prefix = FunctionIds.PhanCongGiaoLyVien + ":";
        if (!grants.Contains(prefix + ActionIds.Create) && !grants.Contains(prefix + ActionIds.Update))
        {
            if (!grants.Contains(prefix + ActionIds.View))
                return [];
            directory = directory.Where(person => db.CatechistAssignments.Any(x =>
                x.YearId == yearId && x.ClassId == classId && x.CatechistId == person.Id));
        }

        return await directory.OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem)
            .Select(x => new OpsCatalogPerson(x.Id, x.HoTenDem + " " + x.Ten, x.TenThanh)).ToListAsync(ct);
    }

    private async Task RequireCatalogClassAsync(Guid actorId, Guid yearId, Guid classId, DateOnly date, CancellationToken ct)
    {
        if (yearId == Guid.Empty || classId == Guid.Empty)
            throw AndroidFailure.Validation("Cần chọn năm học hợp lệ cho lớp.");

        var cls = await scope.GetClassAsync(yearId, classId, ct);
        await scope.RequireAsync(actorId, cls.YearId, cls.ClassId, date, date, ct);
    }

    private DateOnly Today() => AttendanceTime.LocalDate(clock.GetUtcNow());
}
