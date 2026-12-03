using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.Excel.Import;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Persistence.Services;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class LocalDbExcelFactAttribute : FactAttribute
{
    public LocalDbExcelFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("QUANLY_EXCEL_SQL_TESTS") != "1")
            Skip = "Bật QUANLY_EXCEL_SQL_TESTS=1 để kiểm tra bằng SQL Server LocalDB.";
    }
}

public sealed class ExcelStoreTests
{
    [LocalDbExcelFact]
    public async Task ReplacePreservesLinks_AndRollsBackOnFailure()
    {
        var database = $"ExcelImportTests_{Guid.NewGuid():N}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer($@"Server=(localdb)\MSSQLLocalDB;Database={database};Integrated Security=true;TrustServerCertificate=true")
            .Options;
        await using var db = new AppDbContext(options);
        var past = new DateTime(2022, 1, 1);
        var year = new NamHoc { TenNamHoc = "2026", TuNgay = new(2026, 1, 1), DenNgay = new(2026, 12, 31) };
        var previousYear = new NamHoc { TenNamHoc = "2025", TuNgay = new(2025, 1, 1), DenNgay = new(2025, 12, 31) };
        var lop = new Lop { NamHocId = year.Id, TenLop = "A", PhanNganh = PhanNganh.AuNhi, CreatedAt = past, SoLuong = 12 };
        var destination = new Lop { NamHocId = year.Id, TenLop = "B", PhanNganh = PhanNganh.AuNhi };
        var previousClass = new Lop { NamHocId = previousYear.Id, TenLop = "H", PhanNganh = PhanNganh.ChienCon };
        var child = new ThieuNhi { Ten = "An", CreatedAt = past };
        var teacher = new GiaoLyVien { Ten = "Bình", CreatedAt = past, Status = UserStatus.Inactive };
        var account = new ApplicationUser { UserName = "test-teacher", GiaoLyVienId = teacher.Id };
        var teacherQr = new PersonQrCode { Code = new('a', 64), GiaoLyVienId = teacher.Id };
        var childQr = new PersonQrCode { Code = new('b', 64), ThieuNhiId = child.Id };
        var current = GhiDanh.Create(child.Id, lop, past);
        var historical = GhiDanh.Create(child.Id, previousClass, past);
        var userId = Guid.NewGuid();

        async Task<ExcelReport> Import(ExcelResource resource, string key, string fingerprint, Guid? selectedYear, params ExcelRow[] rows)
        {
            await using var scope = new AppDbContext(options);
            var store = new ExcelStore(scope, scope);
            var templateId = resource switch { ExcelResource.GiaoLyVien => "001", ExcelResource.ThieuNhi => "002", _ => "003" };
            var definition = (ExcelTemplateDefinition)ExcelTemplateDefinitionTests.GetPackagedDefinition("Import", resource.ToString(), templateId);
            return await store.ImportAsync(new(resource, templateId, selectedYear, ExcelMode.Replace, [], true, userId, key),
                definition, fingerprint, () => rows, CancellationToken.None);
        }

        try
        {
            await db.Database.MigrateAsync();
            db.AddRange(year, previousYear, lop, destination, previousClass, child, teacher, account,
                teacherQr, childQr, current, historical);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var classes = await Import(ExcelResource.Lop, "classes", "1", year.Id,
                new ExcelRow(2, new Lop { TenLop = "a", PhanNganh = PhanNganh.AuNhi }));
            Assert.True(classes.Committed);
            Assert.Equal(lop.Id, Assert.Single(classes.Rows).Id);
            Assert.Equal(lop.Id, (await db.GhiDanhs.AsNoTracking().SingleAsync(x => x.Id == current.Id)).LopId);
            var replacedClass = await db.Lops.AsNoTracking().SingleAsync(x => x.Id == lop.Id);
            Assert.Equal(past, replacedClass.CreatedAt);
            Assert.Equal(12, replacedClass.SoLuong);

            var teachers = await Import(ExcelResource.GiaoLyVien, "teachers", "2", null,
                new ExcelRow(2, new GiaoLyVien { Ten = "Bảo" }, Id: teacher.Id));
            Assert.Equal(teacher.Id, Assert.Single(teachers.Rows).Id);
            var replacedTeacher = await db.GiaoLyViens.AsNoTracking().SingleAsync();
            Assert.Equal("Bảo", replacedTeacher.Ten);
            Assert.Equal(UserStatus.Inactive, replacedTeacher.Status);
            Assert.Equal(past, replacedTeacher.CreatedAt);
            Assert.True(replacedTeacher.UpdatedAt > past);
            Assert.Equal(teacher.Id, (await db.Users.AsNoTracking().SingleAsync()).GiaoLyVienId);
            Assert.Equal(teacherQr.Code, (await db.PersonQrCodes.AsNoTracking().SingleAsync(x => x.Id == teacherQr.Id)).Code);

            var children = await Import(ExcelResource.ThieuNhi, "children", "3", year.Id,
                new ExcelRow(2, new ThieuNhi { Ten = "Anh" }, Id: child.Id, Class: destination));
            Assert.Equal(child.Id, Assert.Single(children.Rows).Id);
            Assert.Equal(destination.Id, (await db.GhiDanhs.AsNoTracking().SingleAsync(x => x.Id == current.Id)).LopId);
            var history = await db.GhiDanhs.AsNoTracking().SingleAsync(x => x.Id == historical.Id);
            Assert.Equal(previousClass.Id, history.LopId);
            Assert.Equal(past, history.UpdatedAt);
            Assert.Equal(childQr.Code, (await db.PersonQrCodes.AsNoTracking().SingleAsync(x => x.Id == childQr.Id)).Code);

            var replay = await Import(ExcelResource.ThieuNhi, "children", "3", year.Id);
            Assert.Equal(children.Rows, replay.Rows);
            await Assert.ThrowsAsync<ResourceConflictException>(() => Import(ExcelResource.ThieuNhi, "children", "changed", year.Id));

            await db.Database.ExecuteSqlRawAsync("""
                CREATE TRIGGER FailExcelEnrollment ON GhiDanhs AFTER INSERT AS
                BEGIN
                  THROW 51000, 'forced failure restoring enrollment', 1;
                END
                """);
            await Assert.ThrowsAsync<DbUpdateException>(() => Import(ExcelResource.ThieuNhi, "rollback", "4", year.Id,
                new ExcelRow(2, new ThieuNhi { Ten = "Should roll back" }, Id: child.Id, Class: lop),
                new ExcelRow(3, new ThieuNhi { Ten = "New child should roll back" }, Class: lop)));
            Assert.Equal("Anh", (await db.ThieuNhis.AsNoTracking().SingleAsync()).Ten);
            Assert.Equal(destination.Id, (await db.GhiDanhs.AsNoTracking().SingleAsync(x => x.Id == current.Id)).LopId);
            Assert.Equal(2, await db.GhiDanhs.CountAsync());
            Assert.Equal(2, await db.PersonQrCodes.CountAsync());
            Assert.Equal(3, await db.ExcelImportReceipts.CountAsync());

            Task<ExcelReport> ConcurrentImport() => Import(ExcelResource.GiaoLyVien, "concurrent", "5", null,
                new ExcelRow(2, new GiaoLyVien { HoTenDem = "Nguyễn", Ten = "Hà" }));
            var concurrent = await Task.WhenAll(ConcurrentImport(), ConcurrentImport());
            Assert.All(concurrent, report => Assert.True(report.Committed));
            Assert.Equal(Assert.Single(concurrent[0].Rows).Id, Assert.Single(concurrent[1].Rows).Id);
            Assert.Equal(1, await db.GiaoLyViens.CountAsync(x => x.Ten == "Hà"));
            Assert.Equal(4, await db.ExcelImportReceipts.CountAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
