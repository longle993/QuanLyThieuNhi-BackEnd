using System.ComponentModel.DataAnnotations;
using MediatR;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests.Android;

public sealed record AndroidLoginBody([Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MaxLength(1024)] string Password, [Required, RegularExpression("mobile")] string Client)
    : IApiRequest<AndroidTokens>
{
    public IRequest<AndroidTokens> ToRequest() => new AndroidLogin(Email, Password);
}

public sealed record AndroidRefreshBody([Required, StringLength(64, MinimumLength = 64)] string RefreshToken,
    [Required, RegularExpression("mobile")] string Client) : IApiRequest<AndroidTokens>
{
    public IRequest<AndroidTokens> ToRequest() => new AndroidRefresh(RefreshToken);
}

public sealed record AndroidActivationBody([Required] bool? Enabled);
