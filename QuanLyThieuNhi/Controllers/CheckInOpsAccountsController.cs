using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Authorization;
using QuanLyThieuNhi.Domain.Constants.Authorization;
using QuanLyThieuNhi.Domain.Entities.Authorization;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Controllers;

[Route("api/checkin-ops/admin")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckInOpsAccountsController(AppDbContext db, UserManager<ApplicationUser> users,
    RoleManager<Role> roles, IAccountService accounts) : BaseController
{
    [HttpGet("access")]
    public IActionResult Access() => Ok(new { allowed = true });

    [HttpGet("accounts")]
    public async Task<IActionResult> ListAccounts(CancellationToken ct)
    {
        var items = await users.Users.AsNoTracking().OrderBy(x => x.UserName).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.UserName, x.Email, x.PhoneNumber, x.GiaoLyVienId, Enabled = x.EmailConfirmed,
                Version = x.ConcurrencyStamp,
                Roles = (from membership in db.UserRoles
                         join role in db.Roles on membership.RoleId equals role.Id
                         where membership.UserId == x.Id
                         orderby role.Name
                         select new { role.Id, role.Name }).ToList()
            }).ToListAsync(ct);
        var catechists = await db.GiaoLyViens.AsNoTracking().Where(x => x.Status == UserStatus.Active)
            .OrderBy(x => x.Ten).ThenBy(x => x.HoTenDem).ThenBy(x => x.Id)
            .Select(x => new { x.Id, Name = x.HoTenDem + " " + x.Ten }).ToListAsync(ct);
        return Ok(new { items, catechists });
    }

    [HttpPost("accounts")]
    public async Task<IActionResult> Create(CreateAccountBody body, CancellationToken ct)
    {
        var email = body.Email.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await users.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, ct))
            throw Conflict("Email đã được sử dụng.");

        var account = new ApplicationUser { UserName = body.UserName.Trim(), Email = email };
        Ensure(await users.CreateAsync(account, body.Password));
        if (body.RoleId is { } roleId)
        {
            var role = await FindAssignableRoleAsync(roleId, ct);
            Ensure(await users.AddToRoleAsync(account, role.Name!));
        }
        await transaction.CommitAsync(ct);
        return Ok(new { account.Id });
    }

    [HttpPost("accounts/{id:guid}/activation")]
    public async Task<IActionResult> Activate(Guid id, ActivateAccountBody body, CancellationToken ct)
    {
        var target = await FindUserAsync(id);
        if (!body.Enabled!.Value)
            await ProtectAsync(target);

        await SendAsync(new AndroidActivation(id, body.Enabled.Value), ct);
        return Ok(new { id, enabled = body.Enabled.Value });
    }

    [HttpPut("accounts/{id:guid}/profile")]
    public async Task<IActionResult> UpdateProfile(Guid id, AccountProfileBody body, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var target = await FindUserAsync(id);
        await ProtectAsync(target);
        if (target.ConcurrencyStamp != body.Version)
            throw Conflict("Hồ sơ tài khoản vừa được cập nhật.");

        var email = body.Email.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        if (await users.Users.AnyAsync(x => x.Id != id && x.NormalizedEmail == normalizedEmail, ct))
            throw Conflict("Email đã được sử dụng.");

        target.UserName = body.UserName.Trim();
        target.PhoneNumber = string.IsNullOrWhiteSpace(body.PhoneNumber) ? null : body.PhoneNumber.Trim();
        if (!string.Equals(target.NormalizedEmail, normalizedEmail, StringComparison.Ordinal))
            Ensure(await users.SetEmailAsync(target, email));
        else
        {
            target.Email = email;
            Ensure(await users.UpdateAsync(target));
        }
        await transaction.CommitAsync(ct);
        return Ok(new { id, enabled = target.EmailConfirmed });
    }

    [HttpPut("accounts/{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, AccountRoleBody body, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var target = await FindUserAsync(id);
        await ProtectAsync(target);
        var role = await FindAssignableRoleAsync(body.RoleId, ct);
        var prior = await users.GetRolesAsync(target);
        var remove = prior.Where(name => !name.Equals(role.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (remove.Length != 0)
            Ensure(await users.RemoveFromRolesAsync(target, remove));
        if (!prior.Contains(role.Name!, StringComparer.OrdinalIgnoreCase))
            Ensure(await users.AddToRoleAsync(target, role.Name!));
        Ensure(await users.UpdateSecurityStampAsync(target));
        await transaction.CommitAsync(ct);
        return Ok(new { id, roleId = role.Id });
    }

    [HttpPut("accounts/{id:guid}/catechist")]
    public async Task<IActionResult> LinkCatechist(Guid id, AccountCatechistBody body, CancellationToken ct)
    {
        if (body.CatechistId == Guid.Empty)
            throw Invalid("Chọn giáo lý viên hợp lệ.");
        var result = await accounts.AssignGiaoLyVienAsync(id, body.CatechistId, ct);
        return result switch
        {
            AssignGiaoLyVienResult.Assigned => Ok(new { id, body.CatechistId }),
            AssignGiaoLyVienResult.AccountNotFound => throw Missing("Không tìm thấy tài khoản."),
            AssignGiaoLyVienResult.GiaoLyVienNotFound => throw Missing("Không tìm thấy giáo lý viên."),
            _ => throw Conflict("Tài khoản hoặc giáo lý viên đã có liên kết.")
        };
    }

    [HttpGet("roles")]
    public async Task<IActionResult> ListRoles(CancellationToken ct)
    {
        var items = await roles.Roles.AsNoTracking().OrderBy(x => x.Name).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.Id, x.Name, x.Description, x.IsActive, version = x.ConcurrencyStamp,
                Grants = x.Permissions.OrderBy(grant => grant.FunctionId).ThenBy(grant => grant.ActionId)
                    .Select(grant => grant.FunctionId + ":" + grant.ActionId).ToList()
            }).ToListAsync(ct);
        var available = await db.ActionInFunctions.AsNoTracking()
            .Where(x => x.Action.IsActive && x.Function.IsActive)
            .OrderBy(x => x.Function.SortOrder).ThenBy(x => x.Action.SortOrder)
            .ThenBy(x => x.FunctionId).ThenBy(x => x.ActionId)
            .Select(x => new { Key = x.FunctionId + ":" + x.ActionId, x.FunctionId, x.ActionId, Function = x.Function.Name, Action = x.Action.Name })
            .ToListAsync(ct);
        return Ok(new { items, available });
    }

    [HttpPost("roles")]
    public Task<IActionResult> CreateRole(RoleBody body, CancellationToken ct) => SaveRoleAsync(null, body, ct);

    [HttpPut("roles/{id:guid}")]
    public Task<IActionResult> UpdateRole(Guid id, RoleBody body, CancellationToken ct) => SaveRoleAsync(id, body, ct);

    private async Task<IActionResult> SaveRoleAsync(Guid? id, RoleBody body, CancellationToken ct)
    {
        var name = body.Name.Trim();
        if (name.Equals(AppRoles.Admin, StringComparison.OrdinalIgnoreCase) || body.Grants.Length > 256 ||
            body.Grants.Any(grant => string.IsNullOrWhiteSpace(grant)))
            throw Invalid("Tên vai trò hoặc danh sách quyền không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var allowed = await db.ActionInFunctions.AsNoTracking().Where(x => x.Action.IsActive && x.Function.IsActive)
            .Select(x => new { x.FunctionId, x.ActionId }).ToListAsync(ct);
        var requested = body.Grants.ToHashSet(StringComparer.Ordinal);
        var selected = allowed.Where(x => requested.Contains(x.FunctionId + ":" + x.ActionId)).ToArray();
        if (selected.Length != requested.Count)
            throw Invalid("Danh sách có quyền không được đăng ký hoặc đã bất hoạt.");

        var role = id.HasValue
            ? await roles.FindByIdAsync(id.Value.ToString("D")) ?? throw Missing("Không tìm thấy vai trò.")
            : new Role();
        if (id.HasValue && (role.Name!.Equals(AppRoles.Admin, StringComparison.OrdinalIgnoreCase) ||
            role.ConcurrencyStamp != body.Version))
            throw Conflict("Vai trò quản trị được bảo vệ hoặc phiên bản đã thay đổi.");

        role.Name = name;
        role.Description = body.Description?.Trim();
        role.IsActive = body.IsActive!.Value;
        Ensure(id.HasValue ? await roles.UpdateAsync(role) : await roles.CreateAsync(role));

        var grants = await db.Permissions.Where(x => x.RoleId == role.Id).ToListAsync(ct);
        var selectedKeys = selected.Select(x => (x.FunctionId, x.ActionId)).ToHashSet();
        var existingKeys = grants.Select(x => (x.FunctionId, x.ActionId)).ToHashSet();
        db.Permissions.RemoveRange(grants.Where(x => !selectedKeys.Contains((x.FunctionId, x.ActionId))));
        db.Permissions.AddRange(selected.Where(x => !existingKeys.Contains((x.FunctionId, x.ActionId))).Select(x => new Permission
        {
            RoleId = role.Id, FunctionId = x.FunctionId, ActionId = x.ActionId
        }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Ok(new { role.Id, version = role.ConcurrencyStamp });
    }

    private async Task<ApplicationUser> FindUserAsync(Guid id) =>
        await users.FindByIdAsync(id.ToString("D")) ?? throw Missing("Không tìm thấy tài khoản.");

    private async Task<Role> FindAssignableRoleAsync(Guid id, CancellationToken ct) =>
        await roles.Roles.SingleOrDefaultAsync(x => x.Id == id && x.IsActive && x.Name != AppRoles.Admin, ct)
        ?? throw Invalid("Chọn vai trò đang hoạt động và được phép gán.");

    private async Task ProtectAsync(ApplicationUser target)
    {
        if (users.GetUserId(User) == target.Id.ToString("D") || await users.IsInRoleAsync(target, AppRoles.Admin))
            throw Conflict("Không thể thực hiện thao tác với tài khoản quản trị hoặc tài khoản đang dùng.");
    }

    internal static void Ensure(IdentityResult result)
    {
        if (result.Succeeded)
            return;
        var message = string.Join(" ", result.Errors.Select(x => x.Description));
        if (result.Errors.Any(x => x.Code is nameof(IdentityErrorDescriber.ConcurrencyFailure)
            or nameof(IdentityErrorDescriber.DuplicateUserName) or nameof(IdentityErrorDescriber.DuplicateRoleName)))
            throw Conflict(message);
        throw Invalid(message);
    }

    internal static AndroidFailure Invalid(string message) => new(400, "VALIDATION_ERROR", message);
    private static AndroidFailure Conflict(string message) => new(409, "ACCOUNT_CONFLICT", message);
    private static AndroidFailure Missing(string message) => new(404, "NOT_FOUND", message);

    public sealed record CreateAccountBody([Required, MaxLength(256)] string UserName,
        [Required, EmailAddress, MaxLength(254)] string Email, [Required, MaxLength(1024)] string Password, Guid? RoleId);
    public sealed record ActivateAccountBody([Required] bool? Enabled);
    public sealed record AccountProfileBody([Required, MaxLength(256)] string UserName,
        [Required, EmailAddress, MaxLength(254)] string Email, [MaxLength(20)] string? PhoneNumber, [Required] string Version);
    public sealed record AccountRoleBody(Guid RoleId);
    public sealed record AccountCatechistBody(Guid CatechistId);
    public sealed record RoleBody([Required, MaxLength(256)] string Name, [MaxLength(256)] string? Description,
        [Required] bool? IsActive, [Required] string[] Grants, string? Version);
}

[Route("api/checkin-ops/auth/change-password")]
[Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
[ServiceFilter(typeof(CheckInOpsAccess))]
[ServiceFilter(typeof(CheckInOpsAntiforgery))]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckInOpsPasswordController(UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : BaseController
{
    [HttpPost]
    public async Task<IActionResult> Change(PasswordBody body)
    {
        if (body.NewPassword != body.ConfirmPassword)
            throw CheckInOpsAccountsController.Invalid("Xác nhận mật khẩu mới không khớp.");
        if (body.NewPassword == body.CurrentPassword)
            throw CheckInOpsAccountsController.Invalid("Mật khẩu mới phải khác mật khẩu hiện tại.");

        var user = await users.GetUserAsync(User) ?? throw AndroidFailure.Unauthorized();
        CheckInOpsAccountsController.Ensure(await users.ChangePasswordAsync(user, body.CurrentPassword, body.NewPassword));
        await signIn.RefreshSignInAsync(user);
        return Ok(new { changed = true });
    }

    public sealed record PasswordBody([Required, MaxLength(1024)] string CurrentPassword,
        [Required, MaxLength(1024)] string NewPassword, [Required, MaxLength(1024)] string ConfirmPassword);
}
