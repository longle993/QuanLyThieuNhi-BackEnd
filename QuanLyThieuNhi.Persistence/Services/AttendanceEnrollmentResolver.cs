using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal static class AttendanceEnrollmentResolver
{
    internal static IQueryable<ThieuNhi> StudentsForClass(AppDbContext db, Guid yearId, Guid classId, DateOnly date)
    {
        var historical = db.AttendanceEnrollmentPeriods.AsNoTracking().Where(x => x.YearId == yearId);
        var current = db.GhiDanhs.AsNoTracking().Where(x => x.NamHocId == yearId && x.LopId == classId &&
            x.Status == UserStatus.Active);
        return db.ThieuNhis.AsNoTracking().Where(person => person.Status == UserStatus.Active &&
            (historical.Any(x => x.StudentId == person.Id && x.ClassId == classId && x.FromDate <= date &&
                (x.UntilDate == null || date < x.UntilDate)) ||
             (!historical.Any(x => x.StudentId == person.Id) && current.Any(x => x.ThieuNhiId == person.Id))));
    }
}
