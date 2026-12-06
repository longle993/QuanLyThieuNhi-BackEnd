using QuanLyThieuNhi.Application.Queries.CheckInOps;
using MediatR;
using QuanLyThieuNhi.Application.Commands.AccountCommand.CreateAccount;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Account;
using QuanLyThieuNhi.Models.Interfaces;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace QuanLyThieuNhi.Models.Requests;

public record RequestCreateAccountDto(
    string UserName,
    string Password,
    string ConfirmPassword,
    string? Email,
    string? PhoneNumber) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateAccountCommand(UserName, Password, ConfirmPassword, Email, PhoneNumber);
}

public sealed class UpdateAccountProfileRequest
{
    [FromRoute(Name = "id")] public Guid Id { get; init; }
    [FromBody] public required AccountProfileBody Body { get; init; }
}

public sealed class UpdateAccountRoleRequest
{
    [FromRoute(Name = "id")] public Guid Id { get; init; }
    [FromBody] public required AccountRoleBody Body { get; init; }
}

public sealed class LinkAccountCatechistRequest
{
    [FromRoute(Name = "id")] public Guid Id { get; init; }
    [FromBody] public required AccountCatechistBody Body { get; init; }
}

public sealed class UpdateRoleRequest
{
    [FromRoute(Name = "id")] public Guid Id { get; init; }
    [FromBody] public required SaveRoleRequest Body { get; init; }
}

public sealed record AccountProfileBody([Required, MaxLength(256)] string UserName,
    [Required, EmailAddress, MaxLength(254)] string Email, [MaxLength(20)] string? PhoneNumber, [Required] string Version);
public sealed record AccountRoleBody(Guid RoleId);
public sealed record AccountCatechistBody(Guid CatechistId);
public sealed record SaveRoleRequest([Required, MaxLength(256)] string Name, [MaxLength(256)] string? Description,
    [Required] bool? IsActive, [Required] string[] Grants, string? Version);

public sealed class GetAccountRequest : IRawApiRequest<AccountDto?>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    public IRequest<AccountDto?> ToRequest() =>
        new GetAccountByIdQuery(Id);
}

public sealed class ActivateAccountRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required ActivateAccountBody Body { get; init; }

    public IRequest ToRequest() =>
        new AndroidActivation(Id, Body.Enabled!.Value);
}

public sealed record ActivateAccountBody([Required] bool? Enabled);

public sealed record CreateWebAccountRequest([Required, MaxLength(256)] string UserName,
    [Required, EmailAddress, MaxLength(254)] string Email, [Required, MaxLength(1024)] string Password, Guid? RoleId);

public sealed class ListAdminAccountsRequest : IRawApiRequest<AdminAccountList>
{
    public IRequest<AdminAccountList> ToRequest() =>
        new ListAdminAccounts();
}

public sealed class ListAdminRolesRequest : IRawApiRequest<AdminRoleList>
{
    public IRequest<AdminRoleList> ToRequest() =>
        new ListAdminRoles();
}
