using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInOpsMigrationTests
{
    [LocalDbExcelFact]
    public async Task UpgradesPhaseOneDatabaseAndPreservesExistingCatalogAndTemplates()
    {
        const string server = @"(localdb)\MSSQLLocalDB";
        var database = $"CheckInOpsMigrationTests_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($@"Server={server};Database={database};Integrated Security=true;TrustServerCertificate=true")
            .Options;
        await using var db = new AppDbContext(options);
        var connection = db.Database.GetDbConnection();
        if (!string.Equals(connection.Database, database, StringComparison.Ordinal) ||
            !string.Equals(connection.DataSource, server, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Check-in migration test requires its own LocalDB catalog.");

        try
        {
            var phaseOne = Assert.Single(db.Database.GetMigrations(),
                name => name.EndsWith("_AddAndroidAttendance", StringComparison.Ordinal));
            await db.GetService<IMigrator>().MigrateAsync(phaseOne);
            var year = new NamHoc { TenNamHoc = "Dữ liệu có từ giai đoạn 1", TuNgay = new(2030, 1, 1), DenNgay = new(2030, 12, 31) };
            db.NamHocs.Add(year);
            await db.SaveChangesAsync();
            var templates = await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM ExcelTemplates").SingleAsync();
            Assert.Equal(6, templates);

            await db.Database.MigrateAsync();
            Assert.Contains(await db.Database.GetAppliedMigrationsAsync(),
                migration => migration.EndsWith("_AddCheckInOperations", StringComparison.Ordinal));
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.Equal(year.TenNamHoc, (await db.NamHocs.AsNoTracking().SingleAsync(item => item.Id == year.Id)).TenNamHoc);
            Assert.Equal(templates, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM ExcelTemplates").SingleAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
