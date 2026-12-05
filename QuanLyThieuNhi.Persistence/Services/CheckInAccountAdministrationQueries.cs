using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Queries.CheckInOps;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Persistence.Services;

internal sealed class CheckInAccountAdministrationQueries(AppDbContext db, UserManager<ApplicationUser> users,
    RoleManager<Role> roles) : ICheckInAccountAdministrationQueries
{
    public async Task<AdminAccountList> ListAccountsAsync(CancellationToken ct)
    {
        var items = await users.Users.AsNoTracking().OrderBy(x => x.UserName).ThenBy(x => x.Id)
            .Select(x => new AdminAccountRow(x.Id, x.UserName, x.Email, x.PhoneNumber, x.GiaoLyVienId,
                x.EmailConfirmed, x.ConcurrencyStamp,
                (from membership in db.UserRoles
                 join role in db.Roles on membership.RoleId equals role.Id
                 where membership.UserId == x.Id
                 orderby role.Name
                 select new AdminAccountRole(role.Id, role.Name)).ToList()))
            .ToListAsync(ct);

        var catechists = await db.GiaoLyViens.AsNoTracking().Where(x => x.Status == UserStatus.Active)
            .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem).ThenBy(x => x.Id)
            .Select(x => new AdminCatechistOption(x.Id, x.HoTenDem + " " + x.Ten)).ToListAsync(ct);

        return new AdminAccountList(items, catechists);
    }

    public async Task<AdminRoleList> ListRolesAsync(CancellationToken ct)
    {
        var items = await roles.Roles.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new AdminRoleRow(x.Id, x.Name, x.Description, x.IsActive, x.ConcurrencyStamp,
                x.Permissions.OrderBy(grant => grant.FunctionId).ThenBy(grant => grant.ActionId)
                    .Select(grant => grant.FunctionId + ":" + grant.ActionId).ToList()))
            .ToListAsync(ct);

        var available = await db.ActionInFunctions.AsNoTracking()
            .Where(x => x.Action.IsActive && x.Function.IsActive)
            .OrderBy(x => x.Function.SortOrder).ThenBy(x => x.Action.SortOrder)
            .ThenBy(x => x.FunctionId).ThenBy(x => x.ActionId)
            .Select(x => new AdminGrantOption(x.FunctionId + ":" + x.ActionId, x.FunctionId, x.ActionId,
                x.Function.Name, x.Action.Name)).ToListAsync(ct);

        return new AdminRoleList(items, available);
    }
}
