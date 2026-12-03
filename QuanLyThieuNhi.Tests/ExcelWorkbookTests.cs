using ClosedXML.Excel;
using FluentValidation;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Infrastructure.Excel;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class ExcelWorkbookTests
{
    private readonly ClosedXmlWorkbook _workbook = new();

    private static ExcelTemplateDefinition Definition(string direction, string resource, string id) =>
        (ExcelTemplateDefinition)ExcelTemplateDefinitionTests.GetPackagedDefinition(direction, resource, id);

    [Fact]
    public void ExportRoundTripsTextAndDates_WithoutWritingFormulas()
    {
        var teacher = new GiaoLyVien
        {
            TenThanh = "Maria", HoTenDem = "Nguyễn Văn", Ten = "=1+1",
            NgaySinh = new(1999, 12, 31), GioiTinh = Gender.Female,
            Email = "test@example.org", SoDienThoai = "090 123 4567"
        };

        var exported = Definition("Export", "GiaoLyVien", "001");
        var importedDefinition = Definition("Import", "GiaoLyVien", "001");
        var file = _workbook.Write(exported, [new ExcelRow(5, teacher)], CancellationToken.None);
        using var book = new XLWorkbook(new MemoryStream(file));
        Assert.False(book.Worksheet(1).Cell("D5").HasFormula);
        Assert.Equal(XLDataType.Text, book.Worksheet(1).Cell("H5").DataType);

        var authorizedImport = _workbook.Write(importedDefinition, [new ExcelRow(5, teacher)], CancellationToken.None);
        var row = Assert.Single(_workbook.Read(importedDefinition, authorizedImport, CancellationToken.None));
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
        var definition = Definition("Import", "GiaoLyVien", "001");
        var sample = _workbook.Write(definition,
            [new ExcelRow(5, teacher), new ExcelRow(6, teacher), new ExcelRow(7, teacher)], CancellationToken.None);
        using var book = new XLWorkbook(new MemoryStream(sample));
        book.Worksheet(1).Cell("H5").SetValue(901234567);
        book.Worksheet(1).Cell("E6").SetValue("31/02/2002");
        book.Worksheet(1).Cell("D7").FormulaA1 = "1+1";
        var rows = _workbook.Read(definition, ExcelWorkbookEdits.Save(book, sample), CancellationToken.None);
        Assert.Collection(rows,
            row => Assert.Contains("văn bản", row.Error),
            row => Assert.Contains("Ngày sinh", row.Error),
            row => Assert.Contains("công thức", row.Error));
        Assert.Equal(new[] { 5, 6, 7 }, rows.Select(row => row.Number));
    }

    [Fact]
    public void RejectsMalformedWorkbooksAndExcessRows()
    {
        var definition = Definition("Import", "Lop", "003");
        Assert.Throws<ValidationException>(() =>
            _workbook.Read(definition, [1, 2, 3, 4], CancellationToken.None));
        var template = _workbook.Write(definition, [], CancellationToken.None);
        using var book = new XLWorkbook(new MemoryStream(template));
        book.Worksheet(1).Cell(2005, 1).SetValue("Ấu Nhi");
        var ex = Assert.Throws<ValidationException>(() =>
            _workbook.Read(definition, ExcelWorkbookEdits.Save(book, template), CancellationToken.None));
        Assert.Contains("2.000", ex.Message);
    }
}
