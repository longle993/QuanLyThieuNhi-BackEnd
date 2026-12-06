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
using Microsoft.AspNetCore.Http;
using QuanLyThieuNhi.Application.Commands.AccountCommand;
using QuanLyThieuNhi.Application.Models;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Models.Requests;

namespace QuanLyThieuNhi.Controllers;

public class AccountController(AppDbContext db, UserManager<ApplicationUser> users,
    RoleManager<Role> roles, IAccountService accounts) : BaseController
{
    [Authorize(Roles = AppRoles.Admin)]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResult<object>>> GetById([Bind(Prefix = "")] GetAccountRequest request, CancellationToken ct)
    {
        var account = await Handler(request, ct);

        if (account is null)
        {
            return NotFound(ApiResult<AccountDto>.Failure([new ApiResultError(
                ApiResultErrorCodes.NotFound, "Không tìm thấy tài khoản"
                )]));

        }

        return Ok(ApiResult<AccountDto>.Success(account));
    }

    [Authorize(Roles = AppRoles.Admin)]
    [HttpPost]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status201Created)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiResult<object>>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<ApiResult<object>>> CreateAccount([FromBody] RequestCreateAccountDto request, CancellationToken ct)
        => Handler(request, ct, nameof(GetById));

    private const string WebAdminRoute = "~/api/checkin-ops/admin/";

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("access")]
    [HttpGet(WebAdminRoute + "access")]
    public IActionResult Access() => Ok(new { allowed = true });

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("accounts")]
    [HttpGet(WebAdminRoute + "accounts")]
    public async Task<IActionResult> ListAccounts(CancellationToken ct) => Ok(await Handler(new ListAdminAccountsRequest(), ct));

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("accounts")]
    [HttpPost(WebAdminRoute + "accounts")]
    public async Task<IActionResult> Create([FromBody] CreateWebAccountRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim();
        var normalizedEmail = users.NormalizeEmail(email);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await users.Users.AnyAsync(x => x.NormalizedEmail == normalizedEmail, ct))
            throw Conflict("Email đã được sử dụng.");

        var account = new ApplicationUser { UserName = request.UserName.Trim(), Email = email };
        Ensure(await users.CreateAsync(account, request.Password));
        if (request.RoleId is { } roleId)
        {
            var role = await FindAssignableRoleAsync(roleId, ct);
            Ensure(await users.AddToRoleAsync(account, role.Name!));
        }
        await transaction.CommitAsync(ct);
        return Ok(new { account.Id });
    }

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("accounts/{id:guid}/activation")]
    [HttpPost(WebAdminRoute + "accounts/{id:guid}/activation")]
    public async Task<IActionResult> Activate([Bind(Prefix = "")] ActivateAccountRequest request, CancellationToken ct)
    {
        var target = await FindUserAsync(request.Id);
        if (!request.Body.Enabled!.Value)
            await ProtectAsync(target);

        await Handler(request.ToRequest(), ct);
        return Ok(new { id = request.Id, enabled = request.Body.Enabled.Value });
    }

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPut("accounts/{id:guid}/profile")]
    [HttpPut(WebAdminRoute + "accounts/{id:guid}/profile")]
    public async Task<IActionResult> UpdateProfile(UpdateAccountProfileRequest request, CancellationToken ct)
    {
        var id = request.Id;
        var body = request.Body;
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

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPut("accounts/{id:guid}/role")]
    [HttpPut(WebAdminRoute + "accounts/{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(UpdateAccountRoleRequest request, CancellationToken ct)
    {
        var id = request.Id;
        var body = request.Body;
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

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPut("accounts/{id:guid}/catechist")]
    [HttpPut(WebAdminRoute + "accounts/{id:guid}/catechist")]
    public async Task<IActionResult> LinkCatechist(LinkAccountCatechistRequest request, CancellationToken ct)
    {
        var id = request.Id;
        var body = request.Body;
        if (body.CatechistId == Guid.Empty)
            throw AndroidFailure.Validation("Chọn giáo lý viên hợp lệ.");
        var result = await accounts.AssignGiaoLyVienAsync(id, body.CatechistId, ct);
        return result switch
        {
            AssignGiaoLyVienResult.Assigned => Ok(new { id, body.CatechistId }),
            AssignGiaoLyVienResult.AccountNotFound => throw Missing("Không tìm thấy tài khoản."),
            AssignGiaoLyVienResult.GiaoLyVienNotFound => throw Missing("Không tìm thấy giáo lý viên."),
            _ => throw Conflict("Tài khoản hoặc giáo lý viên đã có liên kết.")
        };
    }

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpGet("roles")]
    [HttpGet(WebAdminRoute + "roles")]
    public async Task<IActionResult> ListRoles(CancellationToken ct) => Ok(await Handler(new ListAdminRolesRequest(), ct));

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPost("roles")]
    [HttpPost(WebAdminRoute + "roles")]
    public Task<IActionResult> CreateRole([FromBody] SaveRoleRequest request, CancellationToken ct) => SaveRoleAsync(null, request, ct);

    [Authorize(Policy = CheckInOpsAccess.CookiePolicy)]
    [Authorize(Policy = GiaoLyVienAuthorization.AdminPolicy)]
    [ServiceFilter(typeof(CheckInOpsAccess))]
    [ServiceFilter(typeof(CheckInOpsAntiforgery))]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [HttpPut("roles/{id:guid}")]
    [HttpPut(WebAdminRoute + "roles/{id:guid}")]
    public Task<IActionResult> UpdateRole(UpdateRoleRequest request, CancellationToken ct)
        => SaveRoleAsync(request.Id, request.Body, ct);

    private async Task<IActionResult> SaveRoleAsync(Guid? id, SaveRoleRequest body, CancellationToken ct)
    {
        var name = body.Name.Trim();
        if (name.Equals(AppRoles.Admin, StringComparison.OrdinalIgnoreCase) || body.Grants.Length > 256 ||
            body.Grants.Any(grant => string.IsNullOrWhiteSpace(grant)))
            throw AndroidFailure.Validation("Tên vai trò hoặc danh sách quyền không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var allowed = await db.ActionInFunctions.AsNoTracking().Where(x => x.Action.IsActive && x.Function.IsActive)
            .Select(x => new { x.FunctionId, x.ActionId }).ToListAsync(ct);
        var requested = body.Grants.ToHashSet(StringComparer.Ordinal);
        var selected = allowed.Where(x => requested.Contains(x.FunctionId + ":" + x.ActionId)).ToArray();
        if (selected.Length != requested.Count)
            throw AndroidFailure.Validation("Danh sách có quyền không được đăng ký hoặc đã bất hoạt.");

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
        ?? throw AndroidFailure.Validation("Chọn vai trò đang hoạt động và được phép gán.");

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
        throw AndroidFailure.Validation(message);
    }

    private static AndroidFailure Conflict(string message) => new(409, "ACCOUNT_CONFLICT", message);
    private static AndroidFailure Missing(string message) => new(404, "NOT_FOUND", message);
}
