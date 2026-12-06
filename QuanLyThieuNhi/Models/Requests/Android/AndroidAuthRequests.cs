using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests.Android;

public sealed record AndroidLoginRequest([Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MaxLength(1024)] string Password, [Required, RegularExpression("mobile")] string Client)
    : IRawApiRequest<AndroidTokens>
{
    public IRequest<AndroidTokens> ToRequest() => new AndroidLogin(Email, Password);
}

public sealed record AndroidRefreshRequest([Required, StringLength(64, MinimumLength = 64)] string RefreshToken,
    [Required, RegularExpression("mobile")] string Client) : IRawApiRequest<AndroidTokens>
{
    public IRequest<AndroidTokens> ToRequest() => new AndroidRefresh(RefreshToken);
}

public sealed record AndroidActivationBody([Required] bool? Enabled);

public sealed class UpdateAndroidActivationRequest : IApiRequest
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; }

    [FromBody]
    public required AndroidActivationBody Body { get; init; }

    public IRequest ToRequest() => new AndroidActivation(Id, Body.Enabled!.Value);
}

public sealed record LogoutAndroidRequest(Guid ActorId, Guid SessionId) : IApiRequest
{
    public IRequest ToRequest() => new AndroidLogout(ActorId, SessionId);
}
