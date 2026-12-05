using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Commands.CheckInOps;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Attendance;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Services;

internal sealed class CheckInScheduleTick(AppDbContext db, UserManager<ApplicationUser> users,
    IPermissionService permissions, IServiceScopeFactory scopes, TimeProvider clock, ILogger<CheckInScheduleTick> logger)
{
    public async Task RunOnceAsync(Guid actorId, int days, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, 31);
        var actor = await users.FindByIdAsync(actorId.ToString("D"));
        if (actor is null || !actor.EmailConfirmed || await users.IsLockedOutAsync(actor))
            throw AndroidFailure.Unauthorized();

        var activeAdmin = await (from member in db.UserRoles
                                 join role in db.Roles on member.RoleId equals role.Id
                                 where member.UserId == actorId && role.Name == AppRoles.Admin && role.IsActive
                                 select role.Id).AnyAsync(ct);
        var grants = await permissions.GetPermissionAsync(actorId, ct);
        if (!activeAdmin || !grants.Contains($"{FunctionIds.BuoiDiemDanh}:{ActionIds.ManageView}") ||
            !grants.Contains($"{FunctionIds.BuoiDiemDanh}:{ActionIds.Create}"))
            throw AndroidFailure.Forbidden();

        var today = AttendanceTime.LocalDate(clock.GetUtcNow());
        var end = today.AddDays(days - 1);
        var classes = await (from cls in db.Lops.AsNoTracking()
                             join year in db.NamHocs on cls.NamHocId equals year.Id
                             where year.TuNgay <= end && year.DenNgay >= today
                                 && db.WeeklyAttendanceSlots.Any(slot => slot.YearId == year.Id && slot.ClassId == cls.Id)
                             orderby cls.Id
                             select new { cls.Id, YearId = year.Id, year.TuNgay, year.DenNgay }).ToListAsync(ct);
        foreach (var cls in classes)
        {
            var period = new OpsPeriod(cls.YearId, cls.Id,
                cls.TuNgay > today ? cls.TuNgay : today, cls.DenNgay < end ? cls.DenNgay : end);
            await using var scope = scopes.CreateAsyncScope();
            try
            {
                await scope.ServiceProvider.GetRequiredService<ISender>().Send(new GenerateOpsSessions(actorId, period), ct);
            }
            catch (AndroidFailure error) when (error.Status == 409)
            {
                logger.LogWarning("Automatic generation deferred for class {ClassId}: {Code}", cls.Id, error.Code);
            }
        }
    }
}

internal sealed class CheckInScheduleWorker(IServiceScopeFactory scopes, IConfiguration configuration,
    TimeProvider clock, ILogger<CheckInScheduleWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var actor = configuration.GetValue<Guid>("CheckInSchedule:ActorId");
        var days = configuration.GetValue("CheckInSchedule:DaysAhead", 14);
        if (actor == Guid.Empty || days is < 1 or > 31)
            throw new InvalidOperationException("Set CheckInSchedule:ActorId and a DaysAhead from 1 to 31.");
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(10), clock);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<CheckInScheduleTick>().RunOnceAsync(actor, days, stoppingToken);
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Automatic attendance generation failed. A later tick will retry.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
