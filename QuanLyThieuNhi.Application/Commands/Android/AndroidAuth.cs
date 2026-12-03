using MediatR;

namespace QuanLyThieuNhi.Application.Commands.Android;

public sealed record AndroidUser(Guid Id, string Email, string FullName, string SaintName, string Permissions);
public sealed record AndroidTokens(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAtUtc, AndroidUser User);
public sealed record AndroidLogin(string Email, string Password) : IRequest<AndroidTokens>;
public sealed record AndroidRefresh(string RefreshToken) : IRequest<AndroidTokens>;
public sealed record AndroidLogout(Guid UserId, Guid SessionId) : IRequest;
public sealed record AndroidActivation(Guid UserId, bool Enabled) : IRequest;

public interface IAndroidAuth
{
    Task<AndroidTokens> LoginAsync(string email, string password, CancellationToken ct);
    Task<AndroidTokens> RefreshAsync(string refreshToken, CancellationToken ct);
    Task LogoutAsync(Guid userId, Guid sessionId, CancellationToken ct);
    Task SetActivationAsync(Guid userId, bool enabled, CancellationToken ct);
}

internal sealed class AndroidAuthHandler(IAndroidAuth auth) : IRequestHandler<AndroidLogin, AndroidTokens>,
    IRequestHandler<AndroidRefresh, AndroidTokens>, IRequestHandler<AndroidLogout>, IRequestHandler<AndroidActivation>
{
    public Task<AndroidTokens> Handle(AndroidLogin request, CancellationToken ct) =>
        auth.LoginAsync(request.Email, request.Password, ct);

    public Task<AndroidTokens> Handle(AndroidRefresh request, CancellationToken ct) =>
        auth.RefreshAsync(request.RefreshToken, ct);

    public Task Handle(AndroidLogout request, CancellationToken ct) =>
        auth.LogoutAsync(request.UserId, request.SessionId, ct);

    public Task Handle(AndroidActivation request, CancellationToken ct) =>
        auth.SetActivationAsync(request.UserId, request.Enabled, ct);
}
