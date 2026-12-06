using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsBrandingTests
{
    [LocalDbExcelFact]
    public async Task LoginBrandingIsPublicButWritingRequiresAuthentication()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        const string route = "api/checkin-ops/branding";
        using var response = await fixture.Client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await CheckInApiFixture.ReadJson(response);
        Assert.Equal("Vận hành điểm danh", body.RootElement.GetProperty("name").GetString());
        Assert.Null(body.RootElement.GetProperty("logoUrl").GetString());
        Assert.Equal("default", body.RootElement.GetProperty("version").GetString());
        using var controllerRoute = await fixture.Client.GetAsync("api/Branding");
        Assert.Equal(HttpStatusCode.OK, controllerRoute.StatusCode);
        Assert.Equal(await response.Content.ReadAsStringAsync(), await controllerRoute.Content.ReadAsStringAsync());
        using var put = await fixture.Client.PutAsJsonAsync(route, new { name = "Thay thế", version = "default" });
        Assert.Equal(HttpStatusCode.Unauthorized, put.StatusCode);
    }

    [LocalDbExcelFact]
    public async Task BrandingSaveRequiresCsrfAndOnlyServesBoundedPng()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        const string route = "api/checkin-ops/branding";
        var stateFile = Path.Combine(Path.GetTempPath(), $"CheckInBrandingTests_{Guid.NewGuid():N}.json");
        await fixture.RunInScopeAsync(services =>
        {
            services.GetRequiredService<IConfiguration>()["CheckInBranding:StateFile"] = stateFile;
            return Task.CompletedTask;
        });
        try
        {
            using var login = await WriteAsync(HttpMethod.Post, "api/checkin-ops/auth/login",
                new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            using var rejected = await fixture.Client.PutAsJsonAsync(route, new { name = "Khác", version = "default" });
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            using var invalid = await WriteAsync(HttpMethod.Put, route, new { name = "Điểm danh", version = "default", logoBase64 = "PHN2Zz4=" });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.False(File.Exists(stateFile));

            const string png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVQIHWP4z8DwHwAFgAI/ScLbtAAAAABJRU5ErkJggg==";
            using var saved = await WriteAsync(HttpMethod.Put, route, new { name = "Điểm danh", version = "default", logoBase64 = png });
            Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
            using var body = await CheckInApiFixture.ReadJson(saved);
            var logoPath = body.RootElement.GetProperty("logoUrl").GetString();
            Assert.NotNull(logoPath);
            using var logo = await fixture.Client.GetAsync(logoPath);
            Assert.Equal("image/png", logo.Content.Headers.ContentType?.MediaType);
            Assert.Equal("nosniff", Assert.Single(logo.Headers.GetValues("X-Content-Type-Options")));
            Assert.Equal(Convert.FromBase64String(png), await logo.Content.ReadAsByteArrayAsync());
            using var stale = await WriteAsync(HttpMethod.Put, route, new { name = "Ghi đè", version = "default" });
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
            using var current = await fixture.Client.GetAsync(route);
            using var currentBody = await CheckInApiFixture.ReadJson(current);
            Assert.Equal("Điểm danh", currentBody.RootElement.GetProperty("name").GetString());
        }
        finally
        {
            File.Delete(stateFile);
        }

        async Task<HttpResponseMessage> WriteAsync(HttpMethod method, string path, object data)
        {
            using var csrf = await fixture.Client.GetAsync("api/checkin-ops/auth/csrf");
            csrf.EnsureSuccessStatusCode();
            using var token = await CheckInApiFixture.ReadJson(csrf);
            using var request = new HttpRequestMessage(method, path) { Content = JsonContent.Create(data) };
            request.Headers.Add("X-CSRF-TOKEN", token.RootElement.GetProperty("requestToken").GetString());
            return await fixture.Client.SendAsync(request);
        }
    }
}
