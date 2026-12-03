using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class AttendanceScope(AppDbContext db)
{
    internal Task<bool> IsAdminAsync(Guid actorId, CancellationToken ct) =>
        (from membership in db.UserRoles
         join role in db.Roles on membership.RoleId equals role.Id
         where membership.UserId == actorId && role.Name == AppRoles.Admin && role.IsActive
         select role.Id).AnyAsync(ct);

    internal IQueryable<CatechistAssignment> Assignments(Guid actorId) =>
        from assignment in db.CatechistAssignments
        join account in db.Users on (Guid?)assignment.CatechistId equals account.GiaoLyVienId
        join lop in db.Lops on new { Id = assignment.ClassId, NamHocId = assignment.YearId } equals new { lop.Id, lop.NamHocId }
        join teacher in db.GiaoLyViens on assignment.CatechistId equals teacher.Id
        where account.Id == actorId && teacher.Status == UserStatus.Active
        select assignment;

    internal async Task<bool> IncludesAsync(Guid actorId, AttendanceSession session, CancellationToken ct) =>
        await IsAdminAsync(actorId, ct) ||
        await Assignments(actorId).AnyAsync(x => x.YearId == session.YearId && x.ClassId == session.ClassId &&
            x.FromDate <= session.Date && (x.UntilDate == null || session.Date < x.UntilDate), ct);
}
