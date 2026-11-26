using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Persistence.Services;

public sealed class PermissionService(AppDbContext context) : IPermissionService
{
    public async Task<IReadOnlyCollection<string>> GetPermissionAsync(Guid userId, CancellationToken ct)
    {
        var grants = await GetActivePermissions(userId)
            .Select(permission => new { permission.FunctionId, permission.ActionId })
            .Distinct()
            .ToListAsync(ct);

        return grants.Select(grant => $"{grant.FunctionId}:{grant.ActionId}").ToArray();
    }

    public Task<bool> HasPermissionAsync(Guid userId, string functionId, string actionId, CancellationToken ct)
    {
        return GetActivePermissions(userId).AnyAsync(
            permission => permission.FunctionId == functionId && permission.ActionId == actionId, ct);
    }

    private IQueryable<Permission> GetActivePermissions(Guid userId)
    {
        var roleIds = context.UserRoles
            .Where(membership => membership.UserId == userId)
            .Select(membership => membership.RoleId);

        return context.Permissions.Where(permission =>
            roleIds.Contains(permission.RoleId) &&
            permission.Role.IsActive &&
            permission.ActionInFunction.Function.IsActive &&
            permission.ActionInFunction.Action.IsActive);
    }
}
