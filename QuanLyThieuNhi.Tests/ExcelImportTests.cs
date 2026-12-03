using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Commands.Excel.Import;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class ExcelImportTests
{
    private static readonly Guid Year = Guid.NewGuid();

    [Fact]
    public void Skip_PicksFirstValidOccurrence_AndSkipsDatabaseMatch()
    {
        var existing = new Lop { NamHocId = Year, PhanNganh = PhanNganh.AuNhi, TenLop = "Ấu Nhi A" };
        var rows = new[]
        {
            new ExcelRow(2, new Lop { TenLop = "B" }, "Sai phân ngành"),
            new ExcelRow(3, new Lop { TenLop = "B", PhanNganh = PhanNganh.AuNhi }),
            new ExcelRow(4, new Lop { TenLop = "b", PhanNganh = PhanNganh.AuNhi }),
            new ExcelRow(5, new Lop { TenLop = "ấu nhi a", PhanNganh = PhanNganh.AuNhi }),
        };

        var result = ImportPlanner.Plan(ExcelResource.Lop, ExcelMode.Skip, rows, [existing], []);
        Assert.Equal(new[] { "error", "create", "skip", "skip" }, result.Select(row => row.Action));
        Assert.Equal(existing.Id, result[3].ExistingId);
    }

    [Fact]
    public void Replace_RejectsDuplicateIds_AndRequiresIdForCandidates()
    {
        var person = new GiaoLyVien { HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new DateOnly(2000, 1, 1) };
        GiaoLyVien Input() => new() { HoTenDem = person.HoTenDem, Ten = person.Ten, NgaySinh = person.NgaySinh };

        var rows = new[] { new ExcelRow(2, Input()), new ExcelRow(3, Input(), Id: person.Id),
            new ExcelRow(4, Input(), Id: person.Id) };
        var result = ImportPlanner.Plan(ExcelResource.GiaoLyVien, ExcelMode.Replace, rows, [], [person]);

        Assert.Equal(new[] { "error", "replace", "error" }, result.Select(row => row.Action));
        Assert.Equal(person.Id, result[1].ExistingId);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Skip_ReportsUnconfirmedPeopleAsCandidates(int count)
    {
        var people = Enumerable.Range(0, count).Select(_ => new GiaoLyVien
        {
            HoTenDem = "Nguyễn", Ten = "An", NgaySinh = new DateOnly(2000, 1, 1)
        }).ToArray();
        var result = ImportPlanner.Plan(ExcelResource.GiaoLyVien, ExcelMode.Skip,
            [new ExcelRow(2, new GiaoLyVien { HoTenDem = "Nguyễn", Ten = "An", NgaySinh = people[0].NgaySinh })],
            [], people);

        var row = Assert.Single(result);
        Assert.Equal("skip", row.Action);
        Assert.Null(row.ExistingId);
        Assert.Equal(people.Select(person => person.Id).Order(), row.CandidateIds);
    }
}
