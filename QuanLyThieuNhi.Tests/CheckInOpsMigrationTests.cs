using Microsoft.Data.SqlClient;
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
    public async Task CatechistNameMigrationRejectsOversizedDataAndPreservesCompatibleRows()
    {
        const string server = @"(localdb)\MSSQLLocalDB";
        var database = $"CatechistMigrationTests_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($@"Server={server};Database={database};Integrated Security=true;TrustServerCertificate=true")
            .Options;
        await using var db = new AppDbContext(options);
        var connection = db.Database.GetDbConnection();
        if (!string.Equals(connection.Database, database, StringComparison.Ordinal) ||
            !string.Equals(connection.DataSource, server, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Catechist migration test requires its own LocalDB catalog.");

        try
        {
            var previous = Assert.Single(db.Database.GetMigrations(),
                name => name.EndsWith("_AddCheckInDashboardLayouts", StringComparison.Ordinal));
            await db.GetService<IMigrator>().MigrateAsync(previous);

            var oversized = new string('a', 50) + " ";
            var teacher = new GiaoLyVien
            {
                TenThanh = oversized, HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new(1990, 1, 1),
                CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            };
            db.GiaoLyViens.Add(teacher);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.MigrateAsync());
            Assert.Equal(51001, error.Number);
            Assert.Equal(oversized, (await db.GiaoLyViens.AsNoTracking().SingleAsync()).TenThanh);
            Assert.Contains(await db.Database.GetPendingMigrationsAsync(),
                migration => migration.EndsWith("_LimitCatechistNames", StringComparison.Ordinal));

            var compatible = new string('a', 50);
            await db.Database.ExecuteSqlAsync($"UPDATE [GiaoLyViens] SET [TenThanh] = {compatible} WHERE [Id] = {teacher.Id}");
            await db.Database.MigrateAsync();

            var saved = await db.GiaoLyViens.AsNoTracking().SingleAsync();
            Assert.Equal(teacher.Id, saved.Id);
            Assert.Equal(compatible, saved.TenThanh);
            Assert.Equal(teacher.HoTenDem, saved.HoTenDem);
            Assert.Equal(teacher.Ten, saved.Ten);
            Assert.Equal(teacher.CreatedAt, saved.CreatedAt);
            Assert.Equal(teacher.UpdatedAt, saved.UpdatedAt);
            var lengths = await db.Database.SqlQueryRaw<int>("""
                SELECT CAST(max_length AS int) AS [Value]
                FROM sys.columns
                WHERE object_id = OBJECT_ID(N'[GiaoLyViens]') AND name IN (N'TenThanh', N'HoTenDem', N'Ten')
                """).ToListAsync();
            Assert.Equal(new[] { 100, 100, 100 }, lengths);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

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
