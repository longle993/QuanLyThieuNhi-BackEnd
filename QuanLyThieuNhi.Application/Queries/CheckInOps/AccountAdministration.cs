using MediatR;

namespace QuanLyThieuNhi.Application.Queries.CheckInOps;

public sealed record ListAdminAccounts : IRequest<AdminAccountList>;
public sealed record ListAdminRoles : IRequest<AdminRoleList>;

public sealed record AdminAccountList(IReadOnlyList<AdminAccountRow> Items, IReadOnlyList<AdminCatechistOption> Catechists);
public sealed record AdminAccountRow(Guid Id, string? UserName, string? Email, string? PhoneNumber,
    Guid? GiaoLyVienId, bool Enabled, string? Version, IReadOnlyList<AdminAccountRole> Roles);
public sealed record AdminAccountRole(Guid Id, string? Name);
public sealed record AdminCatechistOption(Guid Id, string Name);

public sealed record AdminRoleList(IReadOnlyList<AdminRoleRow> Items, IReadOnlyList<AdminGrantOption> Available);
public sealed record AdminRoleRow(Guid Id, string? Name, string? Description, bool IsActive,
    string? Version, IReadOnlyList<string> Grants);
public sealed record AdminGrantOption(string Key, string FunctionId, string ActionId, string Function, string Action);

public interface ICheckInAccountAdministrationQueries
{
    Task<AdminAccountList> ListAccountsAsync(CancellationToken ct);
    Task<AdminRoleList> ListRolesAsync(CancellationToken ct);
}

internal sealed class AccountAdministrationHandler(ICheckInAccountAdministrationQueries queries) :
    IRequestHandler<ListAdminAccounts, AdminAccountList>, IRequestHandler<ListAdminRoles, AdminRoleList>
{
    public Task<AdminAccountList> Handle(ListAdminAccounts request, CancellationToken ct) =>
        queries.ListAccountsAsync(ct);

    public Task<AdminRoleList> Handle(ListAdminRoles request, CancellationToken ct) =>
        queries.ListRolesAsync(ct);
}
