using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CatalogEndpointContractTests
{
    [LocalDbExcelFact]
    public async Task OpenApiDescribesTheCatalogAndAttendanceResponseStatuses()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        using var response = await fixture.Client.GetAsync("openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await CheckInApiFixture.ReadJson(response);
        var paths = document.RootElement.GetProperty("paths");
        AssertStatuses("/api/Lop", "post", "201", "400", "401", "403", "404", "409");
        AssertStatuses("/api/GiaoLyVien/{id}", "get", "200", "401", "403", "404");
        AssertStatuses("/api/v1/admin/attendance-sessions/{id}/sync-roster", "post", "204", "401", "403", "404", "409");
        AssertStatuses("/api/checkin-ops/reports/attendance", "get", "200", "400", "401", "403", "404");

        var import = paths.GetProperty("/api/GiaoLyVien/import").GetProperty("post");
        Assert.True(import.GetProperty("requestBody").GetProperty("content").TryGetProperty("multipart/form-data", out _));
        var template = Assert.Single(import.GetProperty("parameters").EnumerateArray(),
            parameter => parameter.GetProperty("name").GetString() == "templateId");
        Assert.True(template.GetProperty("required").GetBoolean());

        var avatar = paths.GetProperty("/api/GiaoLyVien/{id}/avatar");
        foreach (var method in new[] { "get", "delete" })
            Assert.DoesNotContain(avatar.GetProperty(method).GetProperty("parameters").EnumerateArray(),
                parameter => parameter.GetProperty("name").GetString() == "personType");

        void AssertStatuses(string path, string method, params string[] expected)
        {
            var statuses = paths.GetProperty(path).GetProperty(method).GetProperty("responses");
            foreach (var status in expected)
                Assert.True(statuses.TryGetProperty(status, out _), $"{method} {path} is missing response {status}.");
        }
    }

    [LocalDbExcelFact]
    public async Task ClassAndCatechistEndpointsEnforceGrantsAndKeepCreatedLocationUsable()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        const string ordinaryUser = "catalog.user";
        var year = new NamHoc { TenNamHoc = "Năm kiểm tra API", TuNgay = new(2030, 1, 1), DenNgay = new(2030, 12, 31) };
        var teacher = new GiaoLyVien { TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(1990, 1, 1) };
        await fixture.RunInScopeAsync(async services =>
        {
            var db = services.GetRequiredService<AppDbContext>();
            db.AddRange(year, teacher);
            await db.SaveChangesAsync();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var result = await users.CreateAsync(new ApplicationUser
            {
                UserName = ordinaryUser, Email = "catalog-user@example.test", EmailConfirmed = true
            }, CheckInApiFixture.Password);
            Assert.True(result.Succeeded);
        });
        var body = new { namHocId = year.Id, tenLop = "Lớp kiểm tra", phanNganh = PhanNganh.AuNhi };
        using var anonymousList = await client.GetAsync("api/Lop");
        using var anonymousCreate = await client.PostAsJsonAsync("api/Lop", body);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousList.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousCreate.StatusCode);

        using var userLogin = await LoginAsync(ordinaryUser);
        Assert.Equal(HttpStatusCode.OK, userLogin.StatusCode);
        using var forbiddenList = await client.GetAsync("api/Lop");
        using var forbiddenClass = await client.GetAsync($"api/Lop/{Guid.NewGuid()}");
        using var forbiddenCreate = await client.PostAsJsonAsync("api/Lop", body);
        using var forbiddenTeacher = await client.GetAsync($"api/GiaoLyVien/{teacher.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenList.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenClass.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenTeacher.StatusCode);

        using var adminLogin = await LoginAsync(CheckInApiFixture.UserName);
        Assert.Equal(HttpStatusCode.OK, adminLogin.StatusCode);
        using var tokenResponse = await client.GetAsync("api/checkin-ops/auth/csrf");
        tokenResponse.EnsureSuccessStatusCode();
        using var tokenJson = await CheckInApiFixture.ReadJson(tokenResponse);
        var csrf = tokenJson.RootElement.GetProperty("requestToken").GetString();
        using var created = await CreateClassAsync();
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        using var newClass = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, newClass.StatusCode);
        using var classJson = await CheckInApiFixture.ReadJson(newClass);
        Assert.Equal(body.tenLop, classJson.RootElement.GetProperty("data").GetProperty("tenLop").GetString());
        using var duplicate = await CreateClassAsync();
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        using var duplicateJson = await CheckInApiFixture.ReadJson(duplicate);
        Assert.Equal("Conflict", Assert.Single(duplicateJson.RootElement.GetProperty("errors").EnumerateArray())
            .GetProperty("code").GetString());

        using var missingClass = await client.GetAsync($"api/Lop/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingClass.StatusCode);
        using var missingClassJson = await CheckInApiFixture.ReadJson(missingClass);
        Assert.Equal("NotFound", Assert.Single(missingClassJson.RootElement.GetProperty("errors").EnumerateArray())
            .GetProperty("code").GetString());
        using var found = await client.GetAsync($"api/GiaoLyVien/{teacher.Id}");
        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        using var missing = await client.GetAsync($"api/GiaoLyVien/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var missingJson = await CheckInApiFixture.ReadJson(missing);
        Assert.Equal("NotFound", Assert.Single(missingJson.RootElement.GetProperty("errors").EnumerateArray())
            .GetProperty("code").GetString());

        Task<HttpResponseMessage> LoginAsync(string userName) =>
            client.PostAsJsonAsync("api/Auth/login", new { userName, password = CheckInApiFixture.Password });

        async Task<HttpResponseMessage> CreateClassAsync()
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/Lop") { Content = JsonContent.Create(body) };
            request.Headers.Add("X-CSRF-TOKEN", csrf);
            return await client.SendAsync(request);
        }
    }
}
