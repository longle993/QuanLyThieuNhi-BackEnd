using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using QuanLyThieuNhi.Persistence.Identity;

namespace QuanLyThieuNhi.Authorization;

internal sealed class AndroidBearer(IConfiguration configuration) : IAndroidTokenIssuer
{
    public const string Scheme = "AndroidBearer";
    public const string SessionClaim = "android_sid";

    private string Issuer => configuration["AndroidAuth:Issuer"] ?? "QuanLyThieuNhi";
    private string Audience => configuration["AndroidAuth:Audience"] ?? "CheckInApp";

    private SymmetricSecurityKey? SigningKey
    {
        get
        {
            var secret = configuration["AndroidAuth:SigningKey"];
            return secret is not null && Encoding.UTF8.GetByteCount(secret) >= 32
                ? new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)) : null;
        }
    }

    public string Issue(Guid userId, Guid sessionId, DateTimeOffset now, DateTimeOffset expires)
    {
        var key = SigningKey ?? throw new InvalidOperationException("Thiếu AndroidAuth:SigningKey dài tối thiểu 32 byte.");
        var token = new JwtSecurityToken(Issuer, Audience,
            [new Claim(ClaimTypes.NameIdentifier, userId.ToString("D")), new Claim(SessionClaim, sessionId.ToString("D"))],
            now.UtcDateTime, expires.UtcDateTime, new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static void Register(IServiceCollection services)
    {
        services.AddSingleton<IAndroidTokenIssuer, AndroidBearer>();
        services.AddAuthentication().AddJwtBearer(Scheme, _ => { });
        services.AddOptions<JwtBearerOptions>(Scheme).Configure<IConfiguration>((options, configuration) =>
        {
            var settings = new AndroidBearer(configuration);
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new()
            {
                ValidIssuer = settings.Issuer,
                ValidAudience = settings.Audience,
                IssuerSigningKey = settings.SigningKey,
                ValidateIssuerSigningKey = true,
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
            options.Events = new()
            {
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal!;
                    var service = context.HttpContext.RequestServices.GetRequiredService<AndroidAuthService>();
                    if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
                        !Guid.TryParse(principal.FindFirstValue(SessionClaim), out var sessionId) ||
                        !await service.IsValidSessionAsync(userId, sessionId, context.HttpContext.RequestAborted))
                        context.Fail("Invalid Android session.");
                },
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.Headers.WWWAuthenticate = "Bearer";
                    await context.Response.WriteAsJsonAsync(new { title = "Chưa xác thực", code = "UNAUTHORIZED",
                        message = "Phiên đăng nhập không hợp lệ." }, context.HttpContext.RequestAborted);
                },
                OnForbidden = context => context.Response.WriteAsJsonAsync(new { title = "Thiếu quyền", code = "FORBIDDEN",
                    message = "Bạn không có quyền thực hiện thao tác này." }, context.HttpContext.RequestAborted)
            };
        });
    }
}
