using ClosedXML.Excel;
using FluentValidation;
using QuanLyThieuNhi.Application.Excel;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Infrastructure.Excel;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class ExcelWorkbookTests
{
    private readonly ClosedXmlWorkbook _workbook = new();

    [Fact]
    public void ExportRoundTripsTextAndDates_WithoutWritingFormulas()
    {
        var teacher = new GiaoLyVien
        {
            TenThanh = "Maria", HoTenDem = "Nguyễn Văn", Ten = "=1+1",
            NgaySinh = new(1999, 12, 31), GioiTinh = Gender.Female,
            Email = "test@example.org", SoDienThoai = "090 123 4567"
        };

        var file = _workbook.Write(ExcelResource.GiaoLyVien, [new ExcelRow(2, teacher)], CancellationToken.None);
        using var book = new XLWorkbook(new MemoryStream(file));
        Assert.False(book.Worksheet(1).Cell("D2").HasFormula);
        Assert.Equal(XLDataType.Text, book.Worksheet(1).Cell("H2").DataType);

        var row = Assert.Single(_workbook.Read(ExcelResource.GiaoLyVien, file, CancellationToken.None));
        Assert.Null(row.Error);
        Assert.Equal(teacher.Id, row.Id);
        var imported = Assert.IsType<GiaoLyVien>(row.Entity);
        Assert.Equal(teacher.Ten, imported.Ten);
        Assert.Equal(teacher.NgaySinh, imported.NgaySinh);
        Assert.Equal(teacher.SoDienThoai, imported.SoDienThoai);
    }

    [Fact]
    public void IncorrectCellTypesAndFormulasAreReportedByRow()
    {
        var teacher = new GiaoLyVien
        {
            TenThanh = "Maria", HoTenDem = "Nguyễn", Ten = "An",
            NgaySinh = new(1999, 12, 31), GioiTinh = Gender.Female
        };
        var sample = _workbook.Write(ExcelResource.GiaoLyVien,
            [new ExcelRow(2, teacher), new ExcelRow(3, teacher), new ExcelRow(4, teacher)], CancellationToken.None);
        using var book = new XLWorkbook(new MemoryStream(sample));
        book.Worksheet(1).Cell("H2").SetValue(901234567);
        book.Worksheet(1).Cell("E3").SetValue("31/02/2002");
        book.Worksheet(1).Cell("D4").FormulaA1 = "1+1";
        using var stream = new MemoryStream();
        book.SaveAs(stream);

        var rows = _workbook.Read(ExcelResource.GiaoLyVien, stream.ToArray(), CancellationToken.None);
        Assert.Collection(rows,
            row => Assert.Contains("văn bản", row.Error),
            row => Assert.Contains("Ngày sinh", row.Error),
            row => Assert.Contains("công thức", row.Error));
        Assert.Equal(new[] { 2, 3, 4 }, rows.Select(row => row.Number));
    }

    [Fact]
    public void RejectsMalformedWorkbooksAndExcessRows()
    {
        Assert.Throws<ValidationException>(() =>
            _workbook.Read(ExcelResource.Lop, [1, 2, 3, 4], CancellationToken.None));
        var template = _workbook.Write(ExcelResource.Lop, [], CancellationToken.None);
        using var book = new XLWorkbook(new MemoryStream(template));
        book.Worksheet(1).Cell(2002, 1).SetValue("Ấu Nhi");
        using var stream = new MemoryStream();
        book.SaveAs(stream);

        var ex = Assert.Throws<ValidationException>(() =>
            _workbook.Read(ExcelResource.Lop, stream.ToArray(), CancellationToken.None));
        Assert.Contains("2.000", ex.Message);
    }
}
