using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Android;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Constants.Authorization;

namespace QuanLyThieuNhi.Persistence.Identity;

public interface IAndroidTokenIssuer
{
    string Issue(Guid userId, Guid sessionId, DateTimeOffset now, DateTimeOffset expires);
}

public sealed class AndroidAuthService(AppDbContext db, UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn, IPermissionService permissions, IAndroidTokenIssuer tokens) : IAndroidAuth
{
    public async Task<AndroidTokens> LoginAsync(string email, string password, CancellationToken ct)
    {
        var normalized = users.NormalizeEmail(email.Trim());
        var ids = await db.Users.Where(x => x.NormalizedEmail == normalized)
            .Select(x => x.Id).Take(2).ToListAsync(ct);
        if (ids.Count != 1)
            throw AndroidFailure.Unauthorized();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockAccountAsync(ids[0], ct);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == ids[0] && x.NormalizedEmail == normalized, ct);
        if (user is null || !user.EmailConfirmed)
            throw AndroidFailure.Unauthorized();
        if (!(await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded)
        {
            // Identity records failed attempts within the transaction.
            await transaction.CommitAsync(ct);
            throw AndroidFailure.Unauthorized();
        }
        var now = TimeProvider.System.GetUtcNow();
        var refresh = NewRefresh();
        var session = new AndroidAuthSession
        {
            UserId = user.Id,
            RefreshHash = Hash(refresh),
            ExpiresAtUtc = now.AddDays(30),
            SecurityStamp = user.SecurityStamp ?? ""
        };
        var response = await BuildAsync(user, session, refresh, now, ct);
        db.AndroidAuthSessions.Add(session);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return response;
    }

    public async Task<AndroidTokens> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var now = TimeProvider.System.GetUtcNow();
        var hash = Hash(refreshToken);
        var current = await db.AndroidAuthSessions.AsNoTracking().SingleOrDefaultAsync(x =>
            x.RefreshHash == hash && x.RevokedAtUtc == null && x.ExpiresAtUtc > now, ct);
        if (current is null || await EligibleUserAsync(current, ct) is not { } user)
            throw AndroidFailure.Unauthorized();

        var replacement = NewRefresh();
        var replacementHash = Hash(replacement);
        var response = await BuildAsync(user, current, replacement, now, ct);
        var changed = await db.AndroidAuthSessions
            .Where(x => x.Id == current.Id && x.RefreshHash == hash && x.RevokedAtUtc == null && x.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RefreshHash, replacementHash), ct);
        return changed == 1 ? response : throw AndroidFailure.Unauthorized();
    }

    public async Task LogoutAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var now = TimeProvider.System.GetUtcNow();
        await db.AndroidAuthSessions.Where(x => x.Id == sessionId && x.UserId == userId && x.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAtUtc, (DateTimeOffset?)now), ct);
    }

    public async Task SetActivationAsync(Guid userId, bool enabled, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockAccountAsync(userId, ct);
        if (await db.Users.SingleOrDefaultAsync(x => x.Id == userId, ct) is not { } user)
            throw new AndroidFailure(404, "USER_NOT_FOUND", "Không tìm thấy tài khoản.");
        if (enabled && string.IsNullOrWhiteSpace(user.Email))
            throw new AndroidFailure(400, "EMAIL_REQUIRED", "Tài khoản cần có email trước khi kích hoạt Android.");

        user.EmailConfirmed = enabled;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new AndroidFailure(409, "ACCOUNT_CONFLICT", "Tài khoản vừa được thay đổi.");
        if (!enabled)
        {
            var now = TimeProvider.System.GetUtcNow();
            await db.AndroidAuthSessions.Where(x => x.UserId == userId && x.RevokedAtUtc == null)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.RevokedAtUtc, (DateTimeOffset?)now), ct);
        }
        await transaction.CommitAsync(ct);
    }

    public async Task<bool> IsValidSessionAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        var now = TimeProvider.System.GetUtcNow();
        var session = await db.AndroidAuthSessions.AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == sessionId && x.UserId == userId && x.RevokedAtUtc == null && x.ExpiresAtUtc > now, ct);
        return session is not null && await EligibleUserAsync(session, ct) is not null;
    }

    private async Task LockAccountAsync(Guid userId, CancellationToken ct)
    {
        var resource = $"android-account:{userId:D}";
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 5000;
            SELECT @result AS [Value];
            """).ToListAsync(ct);
        if (result.Single() < 0)
            throw new AndroidFailure(409, "ACCOUNT_CONFLICT", "Tài khoản vừa được thay đổi.");
    }

    private async Task<ApplicationUser?> EligibleUserAsync(AndroidAuthSession session, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == session.UserId, ct);
        return user is not null && user.EmailConfirmed && session.SecurityStamp == (user.SecurityStamp ?? "") &&
            await signIn.CanSignInAsync(user) && !await users.IsLockedOutAsync(user) ? user : null;
    }

    private async Task<AndroidTokens> BuildAsync(ApplicationUser user, AndroidAuthSession session, string refresh,
        DateTimeOffset now, CancellationToken ct)
    {
        var grants = await permissions.GetPermissionAsync(user.Id, ct);
        var permissionMask = grants.Contains($"{FunctionIds.BuoiDiemDanh}:{ActionIds.CheckIn}") ? 1L << 11 : 0;
        var teacher = user.GiaoLyVienId is { } id
            ? await db.GiaoLyViens.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
            : null;
        var label = teacher is null ? user.UserName ?? user.Email! : $"{teacher.HoTenDem} {teacher.Ten}".Trim();
        var profile = new AndroidUser(user.Id, user.Email!, label, teacher?.TenThanh ?? "",
            permissionMask.ToString(CultureInfo.InvariantCulture));
        var expires = now.AddMinutes(15);
        if (session.ExpiresAtUtc < expires)
            expires = session.ExpiresAtUtc;
        return new(tokens.Issue(user.Id, session.Id, now, expires), refresh, expires, profile);
    }

    private static string NewRefresh() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
