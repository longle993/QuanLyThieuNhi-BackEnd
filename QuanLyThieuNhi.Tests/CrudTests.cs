using FluentValidation;
using MediatR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuanLyThieuNhi.Application;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AddGiaoLyVien;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.DeleteGiaoLyVien;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.UpdateGiaoLyVien;
using QuanLyThieuNhi.Application.Commands.LopCommand.CreateLop;
using QuanLyThieuNhi.Application.Commands.LopCommand.DeleteLop;
using QuanLyThieuNhi.Application.Commands.LopCommand.UpdateLop;
using QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Application.Commands.NamHocCommand;
using QuanLyThieuNhi.Application.Commands.QrCommand;
using QuanLyThieuNhi.Application.Queries.GhiDanh;
using QuanLyThieuNhi.Application.Queries.NamHoc;
using QuanLyThieuNhi.Application.Queries.Qr;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GiaoLyVien;
using QuanLyThieuNhi.Application.Queries.Lop;
using QuanLyThieuNhi.Application.Queries.ThieuNhi;
using QuanLyThieuNhi.Domain.Entities;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;
using QuanLyThieuNhi.Persistence;
using QuanLyThieuNhi.Persistence.Identity;
using QuanLyThieuNhi.Persistence.Repositories;
using QuanLyThieuNhi.Persistence.Services;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed partial class CrudTests : IAsyncLifetime
{
    private static readonly DateTime Created = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime LastUpdated = Created.AddDays(1);
    private static readonly DateOnly Birthday = new(2016, 10, 1);
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());
        services.AddScoped<ILopService, LopService>();
        services.AddScoped<IGiaoLyVienService, GiaoLyVienService>();
        services.AddScoped<IThieuNhiService, ThieuNhiService>();
        services.AddScoped<INamHocService, NamHocService>();
        services.AddScoped<IGhiDanhService, GhiDanhService>();
        services.AddScoped<ILichDiemDanhService, LichDiemDanhService>();
        services.AddScoped<IPersonQrCodeService, PersonQrCodeService>();
        _services = services.BuildServiceProvider();
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
    }

    [Theory]
    [InlineData(PhanNganh.ThieuNhi, " ")]
    [InlineData((PhanNganh)0, "Lớp 1")]
    public async Task CreateLop_InvalidInput_DoesNotSave(PhanNganh phanNganh, string tenLop)
    {
        var namHocId = await CreateYear(2025);
        await Assert.ThrowsAsync<ValidationException>(() => Send(new CreateLopCommand(phanNganh, tenLop, namHocId)));
        Assert.Equal(0, await Read(db => db.Lops.CountAsync()));
    }

    [Fact]
    public async Task GiaoLyVien_UpdateRefreshesTimestampAndDeleteRejectsLinkedAccount()
    {
        var id = await Send(new CreateGiaoLyVienCommand("Maria", "Nguyễn Thị", "An", Birthday, Gender.Female));
        Assert.Equal(id, Assert.Single(await Send(new GetGiaoLyVienListQuery())).Id);
        await Write(async db =>
        {
            var entity = await db.GiaoLyViens.SingleAsync();
            SetOldTimestamps(entity);
            entity.Email = "example@example.test";
        });

        var request = new UpdateGiaoLyVienCommand(id, "Maria", "Nguyễn Thị", "An", Birthday, Gender.Female);
        await Send(request with { Ten = "Anh" });
        var updated = await Read(db => db.GiaoLyViens.SingleAsync());
        Assert.Equal("Anh", updated.Ten);
        Assert.Equal("example@example.test", updated.Email);
        AssertNewTimestamp(updated);

        await Write(async db => SetOldTimestamps(await db.GiaoLyViens.SingleAsync()));
        await Send(request with { Ten = "Anh" });
        var repeated = await Read(db => db.GiaoLyViens.SingleAsync());
        AssertNewTimestamp(repeated);
        await Assert.ThrowsAsync<ValidationException>(() => Send(request with { Ten = "" }));
        Assert.Equal(repeated.UpdatedAt, (await Read(db => db.GiaoLyViens.SingleAsync())).UpdatedAt);

        var account = new ApplicationUser { Id = Guid.NewGuid(), GiaoLyVienId = id };
        await Write(db =>
        {
            db.Users.Add(account);
            return Task.CompletedTask;
        });
        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(new DeleteGiaoLyVienCommand(id)));
        Assert.Equal(id, (await Read(db => db.Users.SingleAsync())).GiaoLyVienId);
        Assert.Equal("Anh", (await Send(new GetGiaoLyVienByIdQuery(id)))!.Ten);

        await Write(async db => (await db.Users.SingleAsync()).GiaoLyVienId = null);
        await Send(new DeleteGiaoLyVienCommand(id));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new GetGiaoLyVienByIdQuery(id)));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new DeleteGiaoLyVienCommand(id)));
    }

    [Fact]
    public async Task Lop_UpdatePersistsAndDuplicateLeavesTimestampUnchanged()
    {
        var namHocId = await CreateYear(2025);
        var nextNamHocId = await CreateYear(2026);
        var id = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp 1", namHocId));
        var duplicateId = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp 2", namHocId));
        var otherYearLopId = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp 1", nextNamHocId));
        Assert.Equal(new[] { id, duplicateId }, (await Send(new GetLopListQuery(namHocId))).Select(item => item.Id));
        Assert.Equal(nextNamHocId, (await Send(new GetLopByIdQuery(otherYearLopId)))!.NamHocId);
        await Write(async db => SetOldTimestamps(await db.Lops.SingleAsync(x => x.Id == id)));

        await Assert.ThrowsAsync<AlreadyExistsException>(() =>
            Send(new UpdateLopCommand(id, PhanNganh.ThieuNhi, "Lớp 2")));
        var rejected = await Read(db => db.Lops.SingleAsync(x => x.Id == id));
        Assert.Equal(LastUpdated, rejected.UpdatedAt);
        Assert.Equal("Lớp 1", rejected.TenLop);

        var update = new UpdateLopCommand(id, PhanNganh.NghiaSi, "Lớp 3");
        await Send(update);
        Assert.Equal("Lớp 3", (await Send(new GetLopByIdQuery(id)))!.TenLop);
        AssertNewTimestamp(await Read(db => db.Lops.SingleAsync(x => x.Id == id)));
        await Write(async db => SetOldTimestamps(await db.Lops.SingleAsync(x => x.Id == id)));
        await Send(update);
        AssertNewTimestamp(await Read(db => db.Lops.SingleAsync(x => x.Id == id)));
        await Send(new DeleteLopCommand(id));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new GetLopByIdQuery(id)));
    }

    [Fact]
    public async Task ThieuNhi_ClassIsRequiredAndLinkedLopCannotBeDeleted()
    {
        var namHocId = await CreateYear(2025);
        var lopId = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp 1", namHocId));
        var nextLopId = await Send(new CreateLopCommand(PhanNganh.NghiaSi, "Lớp 2", namHocId));
        var create = new CreateThieuNhiCommand("Maria", "Nguyễn Thị", "An", Birthday, Gender.Female, lopId, "0900000000");
        await Assert.ThrowsAsync<NotFoundException>(() => Send(create with { LopId = Guid.NewGuid() }));
        var id = await Send(create);
        Assert.Equal(lopId, (await Send(new GetThieuNhiByIdQuery(id))).LopId);
        Assert.Equal(id, Assert.Single(await Send(new GetThieuNhiListQuery())).Id);
        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(new DeleteLopCommand(lopId)));
        Assert.NotNull(await Send(new GetLopByIdQuery(lopId)));
        await Write(async db => SetOldTimestamps(await db.ThieuNhis.SingleAsync()));

        var update = new UpdateThieuNhiCommand(id, "Maria", "Nguyễn Thị", "Anh", Birthday, Gender.Female, nextLopId, "0911111111");
        await Assert.ThrowsAsync<NotFoundException>(() => Send(update with { LopId = Guid.NewGuid() }));
        var rejected = await Read(db => db.ThieuNhis.SingleAsync());
        Assert.Equal(LastUpdated, rejected.UpdatedAt);
        Assert.Equal(lopId, (await Send(new GetThieuNhiByIdQuery(id))).LopId);

        await Send(update);
        var changed = await Send(new GetThieuNhiByIdQuery(id));
        Assert.Equal(nextLopId, changed.LopId);
        Assert.Equal("Anh", changed.Ten);
        Assert.Equal("0911111111", changed.SoDienThoaiPhuHuynh);
        AssertNewTimestamp(await Read(db => db.ThieuNhis.SingleAsync()));
        await Write(async db => SetOldTimestamps(await db.ThieuNhis.SingleAsync()));
        await Send(update);
        AssertNewTimestamp(await Read(db => db.ThieuNhis.SingleAsync()));

        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(new DeleteThieuNhiCommand(id)));
        var ghiDanh = Assert.Single(await Send(new GetGhiDanhListQuery(ThieuNhiId: id)));
        await Send(new DeleteGhiDanhCommand(ghiDanh.Id));
        Assert.Null((await Send(new GetThieuNhiByIdQuery(id))).LopId);
        await Send(new DeleteThieuNhiCommand(id));
        await Send(new DeleteLopCommand(nextLopId));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new GetThieuNhiByIdQuery(id)));
        Assert.Empty(await Send(new GetThieuNhiListQuery()));
    }

    [Fact]
    public async Task GhiDanh_SwitchesClassInSameRowAndKeepsOtherSchoolYears()
    {
        var oldYear = await CreateYear(2025);
        var newYear = await CreateYear(2026);
        var oldClass = await Send(new CreateLopCommand(PhanNganh.AuNhi, "Lớp A", oldYear));
        var newClass = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp A", newYear));
        var alternateClass = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp B", newYear));
        var child = await Send(new CreateThieuNhiCommand("Maria", "Nguyễn Thị", "An", Birthday, Gender.Female, oldClass, ""));
        var enrollment = await Send(new CreateGhiDanhCommand(child, newClass, newYear));
        await Write(async db => SetOldTimestamps(await db.GhiDanhs.SingleAsync(x => x.Id == enrollment)));

        await Assert.ThrowsAsync<AlreadyExistsException>(() => Send(new CreateGhiDanhCommand(child, alternateClass, newYear)));
        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(new UpdateGhiDanhCommand(enrollment, oldClass)));
        Assert.Equal(LastUpdated, (await Read(db => db.GhiDanhs.SingleAsync(x => x.Id == enrollment))).UpdatedAt);
        var update = new UpdateGhiDanhCommand(enrollment, alternateClass);
        await Send(update);
        AssertNewTimestamp(await Read(db => db.GhiDanhs.SingleAsync(x => x.Id == enrollment)));
        await Write(async db => SetOldTimestamps(await db.GhiDanhs.SingleAsync(x => x.Id == enrollment)));
        await Send(update);
        AssertNewTimestamp(await Read(db => db.GhiDanhs.SingleAsync(x => x.Id == enrollment)));

        var newEnrollment = Assert.Single(await Send(new GetGhiDanhListQuery(newYear, alternateClass, child)));
        Assert.Equal(enrollment, newEnrollment.Id);
        Assert.Equal(alternateClass, (await Send(new GetThieuNhiByIdQuery(child))).LopId);
        Assert.Equal(oldClass, Assert.Single(await Send(new GetGhiDanhListQuery(oldYear, ThieuNhiId: child))).LopId);
    }

    [Fact]
    public async Task NamHoc_UpdateRefreshesTimestampAndDeleteRejectsLinkedLop()
    {
        var id = await CreateYear(2025);
        await Write(async db => SetOldTimestamps(await db.NamHocs.SingleAsync()));
        var update = new UpdateNamHocCommand(id, "2025–2026", new DateOnly(2025, 9, 1), new DateOnly(2026, 6, 1));
        await Assert.ThrowsAsync<ValidationException>(() => Send(update with { DenNgay = update.TuNgay.AddDays(-1) }));
        Assert.Equal(LastUpdated, (await Read(db => db.NamHocs.SingleAsync())).UpdatedAt);
        await Send(update);
        AssertNewTimestamp(await Read(db => db.NamHocs.SingleAsync()));
        await Write(async db => SetOldTimestamps(await db.NamHocs.SingleAsync()));
        await Send(update);
        AssertNewTimestamp(await Read(db => db.NamHocs.SingleAsync()));
        Assert.Equal(update.DenNgay, (await Send(new GetNamHocByIdQuery(id))).DenNgay);
        Assert.Equal(id, Assert.Single(await Send(new GetNamHocListQuery())).Id);
        var lop = await Send(new CreateLopCommand(PhanNganh.AuNhi, "Lớp A", id));
        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(new DeleteNamHocCommand(id)));
        await Send(new DeleteLopCommand(lop));
        await Send(new DeleteNamHocCommand(id));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new GetNamHocByIdQuery(id)));
    }

    [Fact]
    public async Task Database_RejectsDuplicateClassDuplicateEnrollmentAndCrossYearClass()
    {
        var year = await CreateYear(2025);
        var nextYear = await CreateYear(2026);
        var lopId = await Send(new CreateLopCommand(PhanNganh.AuNhi, "Lớp A", year));
        var child = await Send(new CreateThieuNhiCommand("Maria", "Nguyễn Thị", "An", Birthday, Gender.Female, lopId, ""));

        var duplicateClass = await Assert.ThrowsAsync<DbUpdateException>(() => Write(db =>
        {
            db.Lops.Add(new Lop { NamHocId = year, PhanNganh = PhanNganh.AuNhi, TenLop = "Lớp A" });
            return Task.CompletedTask;
        }));
        Assert.Equal(2067, Assert.IsType<SqliteException>(duplicateClass.InnerException).SqliteExtendedErrorCode);

        var duplicateEnrollment = await Assert.ThrowsAsync<DbUpdateException>(() => Write(db =>
        {
            db.GhiDanhs.Add(new GhiDanh { ThieuNhiId = child, LopId = lopId, NamHocId = year });
            return Task.CompletedTask;
        }));
        Assert.Equal(2067, Assert.IsType<SqliteException>(duplicateEnrollment.InnerException).SqliteExtendedErrorCode);

        var mismatchedClass = await Assert.ThrowsAsync<DbUpdateException>(() => Write(db =>
        {
            db.GhiDanhs.Add(new GhiDanh { ThieuNhiId = child, LopId = lopId, NamHocId = nextYear });
            return Task.CompletedTask;
        }));
        Assert.Equal(787, Assert.IsType<SqliteException>(mismatchedClass.InnerException).SqliteExtendedErrorCode);
        Assert.Equal(year, (await Read(db => db.GhiDanhs.SingleAsync())).NamHocId);
    }

    [Theory]
    [InlineData(QrPersonKind.GiaoLyVien)]
    [InlineData(QrPersonKind.ThieuNhi)]
    public async Task PersonQr_ExplicitIssueReadRotateAndPersonDelete(QrPersonKind kind)
    {
        Guid personId;
        if (kind == QrPersonKind.GiaoLyVien)
        {
            personId = await Send(new CreateGiaoLyVienCommand("Maria", "Nguyễn Thị", "An", Birthday, Gender.Female));
        }
        else
        {
            var year = await CreateYear(2025);
            var lop = await Send(new CreateLopCommand(PhanNganh.AuNhi, "Lớp A", year));
            personId = await Send(new CreateThieuNhiCommand("Maria", "Nguyễn Thị", "An", Birthday, Gender.Female, lop, ""));
            var ghiDanh = Assert.Single(await Send(new GetGhiDanhListQuery(ThieuNhiId: personId)));
            await Send(new DeleteGhiDanhCommand(ghiDanh.Id));
        }

        var read = new GetPersonQrCodeQuery(kind, personId);
        await Assert.ThrowsAsync<NotFoundException>(() => Send(read));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new RotatePersonQrCodeCommand(kind, personId)));
        Assert.Equal(0, await Read(db => db.PersonQrCodes.CountAsync()));

        var issue = new IssuePersonQrCodeCommand(kind, personId);
        await Send(issue);
        var code = await Send(read);
        Assert.Matches("^[0-9A-F]{64}$", code);
        Assert.Equal(new QrOwner(kind, personId), await Send(new ResolvePersonQrQuery(code, null)));
        await Assert.ThrowsAsync<ValidationException>(() => Send(new ResolvePersonQrQuery("Maria", null)));
        await Write(async db => SetOldTimestamps(await db.PersonQrCodes.SingleAsync()));

        await Send(issue);
        Assert.Equal(code, await Send(read));
        Assert.Equal(LastUpdated, (await Read(db => db.PersonQrCodes.SingleAsync())).UpdatedAt);
        await Send(new RotatePersonQrCodeCommand(kind, personId));
        var replacement = await Send(read);
        Assert.NotEqual(code, replacement);
        AssertNewTimestamp(await Read(db => db.PersonQrCodes.SingleAsync()));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new ResolvePersonQrQuery(code, null)));
        Assert.Equal(new QrOwner(kind, personId), await Send(new ResolvePersonQrQuery(replacement, null)));

        if (kind == QrPersonKind.GiaoLyVien)
        {
            await Send(new DeleteGiaoLyVienCommand(personId));
        }
        else
        {
            await Send(new DeleteThieuNhiCommand(personId));
        }
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new ResolvePersonQrQuery(replacement, null)));
        Assert.Equal(0, await Read(db => db.PersonQrCodes.CountAsync()));
    }

    [Fact]
    public async Task PersonQr_ChildScanShowsRequestedYearOrLatestEnrollment()
    {
        var firstYear = await CreateYear(2025);
        var secondYear = await CreateYear(2026);
        var firstClass = await Send(new CreateLopCommand(PhanNganh.AuNhi, "Lớp A", firstYear));
        var secondClass = await Send(new CreateLopCommand(PhanNganh.ThieuNhi, "Lớp B", secondYear));
        var child = await Send(new CreateThieuNhiCommand(
            "Maria", "Nguyễn Thị", "An", Birthday, Gender.Female, firstClass, "0900000000"));
        await Send(new CreateGhiDanhCommand(child, secondClass, secondYear));
        await Send(new IssuePersonQrCodeCommand(QrPersonKind.ThieuNhi, child));
        var code = await Send(new GetPersonQrCodeQuery(QrPersonKind.ThieuNhi, child));
        var owner = await Send(new ResolvePersonQrQuery(code, firstYear));

        var requested = await Send(new GetQrScanDetailsQuery(owner, firstYear));
        Assert.Equal("thieuNhi", requested.Loai);
        Assert.Equal(child, requested.Id);
        Assert.Equal("An", requested.Ten);
        Assert.Equal(new QrClassDto(firstYear, firstClass, "Lớp A", PhanNganh.AuNhi), requested.Lop);
        Assert.Equal(new QrClassDto(secondYear, secondClass, "Lớp B", PhanNganh.ThieuNhi),
            (await Send(new GetQrScanDetailsQuery(owner, null))).Lop);
        Assert.Null((await Send(new GetQrScanDetailsQuery(owner, Guid.NewGuid()))).Lop);
        Assert.Equal(2, await Read(db => db.GhiDanhs.CountAsync()));
    }

    private Task<Guid> CreateYear(int year) =>
        Send(new CreateNamHocCommand($"{year}–{year + 1}", new DateOnly(year, 9, 1), new DateOnly(year + 1, 7, 1)));

    private static void SetOldTimestamps(BaseEntity entity)
    {
        entity.CreatedAt = Created;
        entity.UpdatedAt = LastUpdated;
    }

    private static void AssertNewTimestamp(BaseEntity entity)
    {
        Assert.Equal(Created, entity.CreatedAt);
        Assert.InRange(entity.UpdatedAt, LastUpdated.AddTicks(1), DateTime.UtcNow);
    }

    private async Task Send(IRequest request)
    {
        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private async Task Write(Func<AppDbContext, Task> update)
    {
        await using var scope = _services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await update(db);
        await db.SaveChangesAsync();
    }

    private async Task<T> Send<T>(IRequest<T> request)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    private async Task<T> Read<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = _services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
