using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Persistence;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class CheckInAndroidMigrationTests
{
    [LocalDbExcelFact]
    public async Task MigratesExistingExcelAndAttendanceScheduleDatabaseWithoutLosingSchoolYears()
    {
        var database = $"CheckInUpgradeTests_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($@"Server=(localdb)\MSSQLLocalDB;Database={database};Integrated Security=true;TrustServerCertificate=true")
            .Options;
        await using var db = new AppDbContext(options);
        try
        {
            var migrations = db.Database.GetMigrations().ToArray();
            var existingMigration = Assert.Single(migrations, name => name.EndsWith("_AddExcelTemplates", StringComparison.Ordinal));
            await db.GetService<IMigrator>().MigrateAsync(existingMigration);
            var existingYear = new NamHoc { TenNamHoc = "Năm học có sẵn", TuNgay = new(2027, 1, 1), DenNgay = new(2027, 12, 31) };
            db.NamHocs.Add(existingYear);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var excelTemplatesBefore = await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM ExcelTemplates").SingleAsync();
            Assert.Equal(6, excelTemplatesBefore);
            await db.Database.MigrateAsync();

            Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), name => name.Contains("AndroidAuth", StringComparison.Ordinal));
            Assert.Empty(await db.Database.GetPendingMigrationsAsync());
            Assert.False(db.Database.HasPendingModelChanges());
            Assert.Equal(existingYear.TenNamHoc, (await db.NamHocs.AsNoTracking().SingleAsync(year => year.Id == existingYear.Id)).TenNamHoc);
            Assert.Equal(excelTemplatesBefore, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM ExcelTemplates").SingleAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
