using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsAccountsTests
{
    [LocalDbExcelFact]
    public async Task ActiveAdminCanCreateAndActivateAccountButCannotDeactivateSelf()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        var client = fixture.Client;
        using var anonymous = await client.GetAsync("api/checkin-ops/admin/accounts");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        using var login = await PostAsync("auth/login", new { email = CheckInApiFixture.Email, password = CheckInApiFixture.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var currentUser = await client.GetAsync("api/Auth/me");
        Assert.Equal(HttpStatusCode.OK, currentUser.StatusCode);
        using var accountsOnControllerRoute = await client.GetAsync("api/Account/accounts");
        Assert.Equal(HttpStatusCode.OK, accountsOnControllerRoute.StatusCode);
        using var withoutCsrf = await client.PostAsJsonAsync("api/checkin-ops/admin/accounts", new { });
        Assert.Equal(HttpStatusCode.BadRequest, withoutCsrf.StatusCode);

        using var created = await PostAsync("admin/accounts", new
        {
            userName = "new.ops.user", email = "new-ops-user@example.test",
            password = CheckInApiFixture.Password
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        using var body = await CheckInApiFixture.ReadJson(created);
        var id = body.RootElement.GetProperty("id").GetGuid();
        using var activation = await PostAsync($"admin/accounts/{id}/activation", new { enabled = true });
        Assert.Equal(HttpStatusCode.OK, activation.StatusCode);
        using var listed = await client.GetAsync("api/checkin-ops/admin/accounts");
        using var list = await CheckInApiFixture.ReadJson(listed);
        Assert.Contains(list.RootElement.GetProperty("items").EnumerateArray(), row =>
            row.GetProperty("id").GetGuid() == id && row.GetProperty("enabled").GetBoolean());
        const string grant = "BUOI_DIEM_DANH:MANAGE_VIEW";
        using var roleCreated = await PostAsync("admin/roles", new
        {
            name = "Ops Clerk", isActive = true, grants = new[] { grant }
        });
        Assert.Equal(HttpStatusCode.OK, roleCreated.StatusCode);
        using var roleBody = await CheckInApiFixture.ReadJson(roleCreated);
        var roleId = roleBody.RootElement.GetProperty("id").GetGuid();
        var version = roleBody.RootElement.GetProperty("version").GetString();
        using var membership = await PostAsync($"admin/accounts/{id}/role", new { roleId }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, membership.StatusCode);
        using var roleUpdated = await PostAsync($"admin/roles/{roleId}", new
        {
            name = "Ops Clerk", isActive = true, grants = new[] { grant }, version
        }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, roleUpdated.StatusCode);
        using var roleConflict = await PostAsync($"admin/roles/{roleId}", new
        {
            name = "Ops Clerk", isActive = false, grants = new[] { grant }, version
        }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.Conflict, roleConflict.StatusCode);
        using var listedRoles = await client.GetAsync("api/checkin-ops/admin/roles");
        Assert.Equal(HttpStatusCode.OK, listedRoles.StatusCode);
        using var roleList = await CheckInApiFixture.ReadJson(listedRoles);
        var listedRole = Assert.Single(roleList.RootElement.GetProperty("items").EnumerateArray(),
            row => row.GetProperty("id").GetGuid() == roleId);
        Assert.Equal("Ops Clerk", listedRole.GetProperty("name").GetString());
        Assert.True(listedRole.GetProperty("isActive").GetBoolean());
        Assert.Equal(grant, Assert.Single(listedRole.GetProperty("grants").EnumerateArray()).GetString());
        Assert.Contains(roleList.RootElement.GetProperty("available").EnumerateArray(),
            option => option.GetProperty("key").GetString() == grant
                && option.GetProperty("functionId").GetString() == "BUOI_DIEM_DANH"
                && option.GetProperty("actionId").GetString() == "MANAGE_VIEW");
        using var beforeProfile = await client.GetAsync("api/checkin-ops/admin/accounts");
        Assert.Equal(HttpStatusCode.OK, beforeProfile.StatusCode);
        using var beforeProfileBody = await CheckInApiFixture.ReadJson(beforeProfile);
        var account = Assert.Single(beforeProfileBody.RootElement.GetProperty("items").EnumerateArray(),
            row => row.GetProperty("id").GetGuid() == id);
        Assert.Equal(roleId, Assert.Single(account.GetProperty("roles").EnumerateArray()).GetProperty("id").GetGuid());
        using var profile = await PostAsync($"admin/accounts/{id}/profile", new
        {
            userName = "updated.ops.user", email = "updated-ops-user@example.test",
            phoneNumber = "0901234567", version = account.GetProperty("version").GetString()
        }, HttpMethod.Put);
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        using var profileBody = await CheckInApiFixture.ReadJson(profile);
        Assert.False(profileBody.RootElement.GetProperty("enabled").GetBoolean());
        using var self = await PostAsync($"admin/accounts/{fixture.AdminId}/activation", new { enabled = false });
        Assert.Equal(HttpStatusCode.Conflict, self.StatusCode);

        const string changedPassword = "Changed-Ops-Password-456!";
        using var changed = await PostAsync("auth/change-password", new
        {
            currentPassword = CheckInApiFixture.Password, newPassword = changedPassword, confirmPassword = changedPassword
        });
        Assert.Equal(HttpStatusCode.OK, changed.StatusCode);
        using var oldLogin = await fixture.LoginAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        using var newLogin = await fixture.LoginAsync(password: changedPassword);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);

        async Task<HttpResponseMessage> PostAsync(string path, object data, HttpMethod? method = null)
        {
            using var tokenResponse = await client.GetAsync("api/checkin-ops/auth/csrf");
            tokenResponse.EnsureSuccessStatusCode();
            using var tokenBody = await CheckInApiFixture.ReadJson(tokenResponse);
            using var message = new HttpRequestMessage(method ?? HttpMethod.Post, "api/checkin-ops/" + path) { Content = JsonContent.Create(data) };
            message.Headers.Add("X-CSRF-TOKEN", tokenBody.RootElement.GetProperty("requestToken").GetString());
            return await client.SendAsync(message);
        }
    }
}
