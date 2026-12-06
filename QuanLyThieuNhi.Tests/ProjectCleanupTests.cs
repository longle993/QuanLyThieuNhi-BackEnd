using System.Net;
using System.Reflection;
using QuanLyThieuNhi.Controllers;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class ProjectCleanupTests
{
    [LocalDbExcelFact]
    public async Task WeatherForecastDemoIsNotExposed()
    {
        await using var fixture = await CheckInApiFixture.StartAsync();
        using var weather = await fixture.Client.GetAsync("/WeatherForecast");
        Assert.Equal(HttpStatusCode.NotFound, weather.StatusCode);

        using var response = await fixture.Client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await CheckInApiFixture.ReadJson(response);
        Assert.DoesNotContain(document.RootElement.GetProperty("paths").EnumerateObject(),
            path => string.Equals(path.Name, "/WeatherForecast", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DomainAssemblyDoesNotContainEmptyTemplateClass()
    {
        Assert.Null(typeof(NamHoc).Assembly.GetType("QuanLyThieuNhi.Domain.Class1"));
    }

    [Fact]
    public void CatalogControllerOperationsHaveSharedImplementations()
    {
        Assert.NotNull(typeof(BaseController).GetMethod("PreviewCatalogDelete", BindingFlags.NonPublic | BindingFlags.Instance));
        Assert.NotNull(typeof(BaseController).GetMethod("DeleteCatalogRecords", BindingFlags.NonPublic | BindingFlags.Instance));

        var avatar = typeof(BaseController).Assembly.GetType("QuanLyThieuNhi.Controllers.CatalogAvatarProfile", throwOnError: true)!;
        foreach (var operation in new[] { "ReadAsync", "SaveAsync", "DeleteAsync" })
            Assert.NotNull(avatar.GetMethod(operation, BindingFlags.NonPublic | BindingFlags.Static));
    }

    [Theory]
    [InlineData("Identity.AndroidAuthService", "Hash")]
    [InlineData("Services.AndroidCheckInService", "Hash")]
    [InlineData("Services.CheckInOpsCalendar", "LockClassAsync")]
    [InlineData("Services.CatechistAssignments", "Validation")]
    public void PersistenceUsesSharedImplementation(string typeName, string method)
    {
        var type = typeof(AppDbContext).Assembly.GetType("QuanLyThieuNhi.Persistence." + typeName, throwOnError: true)!;
        Assert.Null(type.GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance));
    }
}
