using FluentValidation;
using Microsoft.EntityFrameworkCore;
using QuanLyThieuNhi.Application.Commands.LichDiemDanhCommand;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Application.Queries.LichDiemDanh;
using QuanLyThieuNhi.Domain.Exceptions;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed partial class CrudTests
{
    private static readonly DateOnly Monday = new(2026, 11, 30);
    private static readonly CreateLichDiemDanhCommand Schedule = new(Monday, new(8, 0), new(9, 0), true, false);

    [Fact]
    public async Task LichDiemDanh_OverlapAcrossAudiencesIsRejectedAndAdjacentWindowIsAllowed()
    {
        var first = await Send(Schedule);
        var conflict = await Assert.ThrowsAsync<ResourceConflictException>(() =>
            Send(Schedule with { GioTu = new(8, 30), GioDen = new(9, 30), IsGiaoLyVien = false, IsThieuNhi = true }));
        Assert.Contains("2026-11-30", conflict.Message);
        Assert.Contains("08:00", conflict.Message);
        Assert.Contains("09:00", conflict.Message);

        var second = await Send(Schedule with { GioTu = new(9, 0), GioDen = new(10, 0), IsThieuNhi = true });
        Assert.Equal(new[] { first, second }, (await Send(new GetLichDiemDanhListQuery())).Select(x => x.Id));
        var item = Assert.Single(await Send(new GetLichDiemDanhListQuery("thieuNhi", Monday, Monday)));
        Assert.Equal(second, item.Id);
        Assert.Equal(DayOfWeek.Monday, item.Thu);
    }

    [Fact]
    public async Task LichDiemDanh_BulkConflictLeavesAllDatesUnchanged()
    {
        var friday = Monday.AddDays(4);
        var existing = await Send(Schedule with { Ngay = friday });
        var bulk = new CreateLichDiemDanhBulkCommand(Monday, friday, [DayOfWeek.Monday, DayOfWeek.Friday],
            Schedule.GioTu, Schedule.GioDen, false, true);

        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(bulk));
        Assert.Equal(existing, Assert.Single(await Send(new GetLichDiemDanhListQuery())).Id);

        await Send(new DeleteLichDiemDanhCommand(existing));
        var ids = await Send(bulk);
        Assert.Equal(2, ids.Count);
        Assert.Equal(new[] { Monday, friday }, (await Send(new GetLichDiemDanhListQuery())).Select(x => x.Ngay));
    }

    [Fact]
    public async Task LichDiemDanh_UpdateRefreshesTimestampAndPreservesItOnConflict()
    {
        var id = await Send(Schedule);
        await Send(Schedule with { GioTu = new(9, 0), GioDen = new(10, 0) });
        await Write(async db =>
        {
            var entry = db.Entry(await db.LichDiemDanhs.SingleAsync(x => x.Id == id));
            entry.Property(x => x.CreatedAt).CurrentValue = Created;
            entry.Property(x => x.UpdatedAt).CurrentValue = LastUpdated;
        });
        var unchanged = new UpdateLichDiemDanhCommand(id, Monday, Schedule.GioTu, Schedule.GioDen, true, false);
        await Send(unchanged);
        var updated = await Read(db => db.LichDiemDanhs.SingleAsync(x => x.Id == id));
        Assert.Equal(Created, updated.CreatedAt);
        Assert.InRange(updated.UpdatedAt, LastUpdated.AddTicks(1), DateTime.UtcNow);
        Assert.Equal(DateTimeKind.Utc, updated.UpdatedAt.Kind);

        await Assert.ThrowsAsync<ResourceConflictException>(() => Send(unchanged with { GioDen = new(9, 30) }));
        var rejected = await Read(db => db.LichDiemDanhs.SingleAsync(x => x.Id == id));
        Assert.Equal(updated.UpdatedAt, rejected.UpdatedAt);
        Assert.Equal(new TimeOnly(9, 0), rejected.GioDen);

        await Send(new DeleteLichDiemDanhCommand(id));
        await Assert.ThrowsAsync<NotFoundException>(() => Send(new GetLichDiemDanhByIdQuery(id)));
    }

    [Fact]
    public async Task LichDiemDanh_InvalidTimeAudienceOrBulkSelectionLeavesNoRows()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Send(Schedule with { GioTu = Schedule.GioDen }));
        await Assert.ThrowsAsync<ValidationException>(() => Send(Schedule with { IsGiaoLyVien = false }));
        await Assert.ThrowsAsync<ValidationException>(() => Send(new CreateLichDiemDanhBulkCommand(
            Monday, Monday, [DayOfWeek.Tuesday], Schedule.GioTu, Schedule.GioDen, false, true)));
        await Assert.ThrowsAsync<ValidationException>(() => Send(new GetLichDiemDanhListQuery("all")));
        Assert.Empty(await Send(new GetLichDiemDanhListQuery()));
    }
}
