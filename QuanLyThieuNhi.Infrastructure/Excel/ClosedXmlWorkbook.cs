using System.Globalization;
using System.IO.Compression;
using System.Net.Mail;
using System.Xml;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.CustomProperties;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.VariantTypes;
using FluentValidation;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Extensions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Infrastructure.Excel;

public sealed class ClosedXmlWorkbook : IExcelWorkbook
{
    private const int MaxRows = 2000;
    private static readonly string[] DateFormats = ["d/M/yyyy", "yyyy-MM-dd"];

    public IReadOnlyList<ExcelRow> Read(ExcelTemplateDefinition definition, byte[] content, CancellationToken ct)
    {
        try
        {
            using var source = new MemoryStream(content);
            using (var zip = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true))
                ValidatePackage(zip, ct);

            source.Position = 0;
            var metadata = ReadMetadata(source);
            source.Position = 0;
            using var book = new XLWorkbook(source);
            if (metadata is null || Properties(definition.Revision).Any(item =>
                !metadata.TryGetValue(item.Key, out var actual) || actual != item.Value))
                throw ExcelTemplateSelection.StaleWorkbook();

            if (book.Worksheets.Count != 1)
                throw new ValidationException("Tệp Excel phải có đúng một trang tính.");
            var sheet = book.Worksheet(1);
            var layout = definition.Layout;
            var fields = definition.Fields;
            var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            if (lastColumn != fields.Count || sheet.MergedRanges.Any() ||
                fields.Where((field, index) => !MatchesHeader(sheet.Cell(layout.HeaderRow, index + 1), field.Header)).Any())
                throw new ValidationException("Tiêu đề hoặc cấu trúc cột không đúng mẫu Excel.");
            if (lastRow - layout.DataRow + 1 > MaxRows)
                throw new ValidationException("Tệp Excel chỉ được chứa tối đa 2.000 dòng dữ liệu.");
            if (sheet.CellsUsed().Any(cell => cell.Address.RowNumber < layout.DataRow &&
                (cell.HasFormula || (cell.Address.RowNumber != layout.HeaderRow &&
                !(cell.Address.ColumnNumber == 1 &&
                    (cell.Address.RowNumber == layout.TitleRow || cell.Address.RowNumber == layout.SubtitleRow))))))
                throw new ValidationException("Có dữ liệu ngoài vị trí được cấu hình trong mẫu Excel.");

            var rows = new List<ExcelRow>();
            for (var index = layout.DataRow; index <= lastRow; index++)
            {
                ct.ThrowIfCancellationRequested();
                var cells = Enumerable.Range(1, fields.Count).Select(column => sheet.Cell(index, column)).ToArray();
                if (cells.All(cell => cell.IsEmpty()))
                    continue;

                try
                {
                    rows.Add(ParseRow(definition, index, cells));
                }
                catch (ValidationException ex)
                {
                    rows.Add(new(index, new Lop(), ex.Message));
                }
            }

            if (rows.Count == 0)
                throw new ValidationException("Tệp Excel không có dòng dữ liệu.");
            return rows;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or XmlException or OpenXmlPackageException
            or FormatException or ArgumentException or InvalidOperationException or KeyNotFoundException or NotSupportedException
            or IndexOutOfRangeException or OverflowException)
        {
            throw new ValidationException("Không đọc được tệp .xlsx. Hãy dùng mẫu Excel của hệ thống.");
        }
    }

    private static void ValidatePackage(ZipArchive zip, CancellationToken ct)
    {
        if (zip.Entries.Count > 128 || zip.Entries.Sum(entry => entry.Length) > 32L * 1024 * 1024 ||
            zip.Entries.Any(entry => entry.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase) ||
                entry.FullName.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase)))
            throw new ValidationException("Tệp Excel quá lớn hoặc có nội dung không được hỗ trợ.");

        foreach (var entry in zip.Entries.Where(entry => entry.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase)
            && entry.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
        {
            using var xml = CreateReader(entry);
            var rowCount = 0;
            var cellCount = 0;
            while (xml.Read())
            {
                ct.ThrowIfCancellationRequested();
                if (xml.NodeType != XmlNodeType.Element)
                    continue;
                if ((xml.LocalName == "row" && ++rowCount > 10_000) ||
                    (xml.LocalName == "c" && ++cellCount > 240_000))
                    throw new ValidationException("Tệp Excel vượt quá giới hạn dòng hoặc cột.");
            }
        }
    }

    private static Dictionary<string, string>? ReadMetadata(Stream workbook)
    {
        using var document = SpreadsheetDocument.Open(workbook, false);
        var entries = document.CustomFilePropertiesPart?.Properties?.Elements<CustomDocumentProperty>();
        if (entries is null)
            return null;

        var properties = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (entry.Name?.Value is not { } key || entry.GetFirstChild<VTLPWSTR>()?.Text is not { } value)
                continue;
            if (!properties.TryAdd(key, value))
                return null;
        }
        return properties;
    }

    private static XmlReader CreateReader(ZipArchiveEntry entry) =>
        XmlReader.Create(entry.Open(), new XmlReaderSettings { CloseInput = true, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });

    private static Dictionary<string, string> Properties(ExcelTemplateRevision revision) => new(StringComparer.Ordinal)
    {
        ["ExcelDirection"] = revision.Key.Direction.ToString(),
        ["ExcelResource"] = revision.Key.Resource.ToString(),
        ["ExcelTemplateId"] = revision.Key.TemplateId,
        ["ExcelTemplateVersion"] = revision.Version.ToString(CultureInfo.InvariantCulture),
        ["ExcelTemplateHash"] = revision.Hash
    };

    private static bool MatchesHeader(IXLCell cell, string header) => !cell.HasFormula &&
        cell.DataType == XLDataType.Text &&
        string.Equals(cell.GetString().Trim().Normalize(), header.Trim().Normalize(), StringComparison.OrdinalIgnoreCase);

    private static ExcelRow ParseRow(ExcelTemplateDefinition definition, int number, IXLCell[] cells)
    {
        var values = new Dictionary<(int, string), object?>();
        var columns = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        var fields = definition.Fields;
        for (var i = 0; i < cells.Length; i++)
        {
            var field = fields[i];
            var spec = ExcelFieldRegistry.Get(definition.Sources[field.SourceOrdinal - 1], field.FieldName);
            var value = ReadCell(cells[i], field, spec);
            columns.Add(field.ColumnName, value);
            values.Add((field.SourceOrdinal, field.FieldName), value);
        }

        foreach (var field in fields)
            if (field.Check is { } check && !check(columns))
                throw new ValidationException($"Cột {field.Header} không đạt điều kiện kiểm tra của mẫu Excel.");

        return ExcelFieldRegistry.CreateRow(definition.Revision.Key.Resource, number, values);
    }

    private static object? ReadCell(IXLCell cell, ExcelTemplateField field, ExcelFieldRegistry.Field spec)
    {
        if (cell.HasFormula || cell.DataType == XLDataType.Error)
            throw new ValidationException($"Cột {field.Header} chứa công thức hoặc giá trị lỗi Excel.");
        if (cell.IsEmpty())
        {
            if (spec.Required)
                throw new ValidationException($"Cột {field.Header} không được để trống.");
            return null;
        }

        return field.Type switch
        {
            ExcelFieldType.Guid => ReadGuid(),
            ExcelFieldType.Date => ReadDate(cell, field.Header),
            ExcelFieldType.Gender => ReadEnum<Gender>(cell, field.Header, value => value == Gender.Male ? "Nam" : "Nữ"),
            ExcelFieldType.PhanNganh => ReadEnum<PhanNganh>(cell, field.Header, value => value.ToDisplayName()),
            ExcelFieldType.Number when cell.DataType == XLDataType.Number &&
                decimal.TryParse(cell.GetDouble().ToString("G", CultureInfo.InvariantCulture), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var number) => number,
            _ => ReadText()
        };

        Guid? ReadGuid()
        {
            var value = ReadText();
            if (value.Length == 0)
                return null;
            return Guid.TryParseExact(value, "D", out var id) && id != Guid.Empty
                ? id : throw new ValidationException($"Cột {field.Header} không có ID hợp lệ.");
        }

        string ReadText()
        {
            if (cell.DataType != XLDataType.Text)
                throw new ValidationException($"Cột {field.Header} phải là văn bản.");
            var value = cell.GetString().Trim();
            if ((spec.Required && value.Length == 0) || value.Length > spec.MaxLength || value.Any(char.IsControl))
                throw new ValidationException($"Cột {field.Header} không hợp lệ (tối đa {spec.MaxLength} ký tự).");
            if (field.Type == ExcelFieldType.Phone && value.Length > 0 &&
                (!value.Any(char.IsAsciiDigit) ||
                    value.Skip(value[0] == '+' ? 1 : 0).Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '.' or '-' or '(' or ')'))))
                throw new ValidationException($"Cột {field.Header} phải là số điện thoại ở dạng văn bản.");
            if (field.Type == ExcelFieldType.Email && value.Length > 0 &&
                (!MailAddress.TryCreate(value, out var address) || address.Address != value))
                throw new ValidationException($"Cột {field.Header} không có email hợp lệ.");
            return value;
        }
    }

    private static T ReadEnum<T>(IXLCell cell, string header, Func<T, string> display) where T : struct, Enum
    {
        var text = cell.DataType switch
        {
            XLDataType.Text => cell.GetString().Trim().Normalize(),
            XLDataType.Number => cell.GetDouble().ToString(CultureInfo.InvariantCulture),
            _ => ""
        };
        if (Enum.TryParse<T>(text, true, out var value) && Enum.IsDefined(value) && !text.Contains(','))
            return value;
        foreach (var item in Enum.GetValues<T>())
            if (text.Equals(display(item), StringComparison.OrdinalIgnoreCase))
                return item;
        throw new ValidationException($"Cột {header} không hợp lệ.");
    }

    private static DateOnly ReadDate(IXLCell cell, string header)
    {
        DateOnly date = default;
        if (cell.DataType == XLDataType.DateTime && cell.GetDateTime().TimeOfDay == TimeSpan.Zero)
            date = DateOnly.FromDateTime(cell.GetDateTime());
        else if (cell.DataType == XLDataType.Text)
            DateOnly.TryParseExact(cell.GetString().Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
        if (date == default || date > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new ValidationException($"Cột {header} không có ngày hợp lệ. Dùng ngày Excel, dd/MM/yyyy hoặc yyyy-MM-dd.");
        return date;
    }

    public byte[] Write(ExcelTemplateDefinition definition, IReadOnlyList<ExcelRow> rows, CancellationToken ct)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Dữ liệu");
        var layout = definition.Layout;
        sheet.Style.Font.FontName = layout.FontName;
        sheet.Style.Font.FontSize = layout.FontSize;
        sheet.Cell(layout.TitleRow, 1).SetValue(definition.Title).Style.Font.Bold = true;
        sheet.Cell(layout.SubtitleRow, 1).SetValue(definition.Subtitle);
        var fields = definition.Fields;
        for (var i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            sheet.Cell(layout.HeaderRow, i + 1).SetValue(field.Header);
            var column = sheet.Column(i + 1);
            column.Width = field.Type == ExcelFieldType.Guid ? 39 : 25;
            if (field.Type is ExcelFieldType.Guid or ExcelFieldType.Phone)
                column.Style.NumberFormat.Format = "@";
        }
        sheet.Range(layout.HeaderRow, 1, layout.HeaderRow, fields.Count).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(layout.HeaderRow);

        for (var i = 0; i < rows.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var row = rows[i];
            for (var col = 0; col < fields.Count; col++)
            {
                var field = fields[col];
                var spec = ExcelFieldRegistry.Get(definition.Sources[field.SourceOrdinal - 1], field.FieldName);
                var entity = field.SourceOrdinal == 1 ? row.Entity : row.Class!;
                var output = sheet.Cell(i + layout.DataRow, col + 1);
                switch (spec.Read(entity))
                {
                    case Guid id:
                        output.SetValue(id.ToString("D"));
                        break;
                    case DateOnly date:
                        output.SetValue(date.ToDateTime(TimeOnly.MinValue)).Style.DateFormat.Format = "dd/MM/yyyy";
                        break;
                    case Gender gender:
                        output.SetValue(gender == Gender.Male ? "Nam" : "Nữ");
                        break;
                    case PhanNganh branch:
                        output.SetValue(branch.ToDisplayName());
                        break;
                    case decimal number:
                        output.SetValue((double)number);
                        break;
                    case string value:
                        output.SetValue(value);
                        break;
                }
            }
        }

        using var target = new MemoryStream();
        book.SaveAs(target);
        target.Position = 0;
        WriteMetadata(target, definition.Revision);
        return target.ToArray();
    }

    private static void WriteMetadata(Stream workbook, ExcelTemplateRevision revision)
    {
        using var document = SpreadsheetDocument.Open(workbook, true);
        var part = document.AddCustomFilePropertiesPart();
        var properties = new Properties();
        var id = 2;
        foreach (var (key, value) in Properties(revision))
        {
            // Keep numeric-looking identifiers such as 001 as strings in the package.
            properties.AppendChild(new CustomDocumentProperty(new VTLPWSTR(value))
            {
                FormatId = "{D5CDD505-2E9C-101B-9397-08002B2CF9AE}",
                PropertyId = id++,
                Name = key
            });
        }
        part.Properties = properties;
        properties.Save();
    }
}
