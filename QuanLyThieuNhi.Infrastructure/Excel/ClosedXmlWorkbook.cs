using System.Globalization;
using System.IO.Compression;
using System.Net.Mail;
using System.Xml;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using FluentValidation;
using QuanLyThieuNhi.Application.Excel;
using QuanLyThieuNhi.Application.Extensions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Infrastructure.Excel;

public sealed class ClosedXmlWorkbook : IExcelWorkbook
{
    private const int MaxRows = 2000;
    private static readonly string[] PersonHeaders = ["ID", "Tên thánh", "Họ tên đệm", "Tên", "Ngày sinh", "Giới tính"];
    private static readonly string[] DateFormats = ["d/M/yyyy", "yyyy-MM-dd"];

    private static string[] Headers(ExcelResource resource) => resource switch
    {
        ExcelResource.Lop => ["Phân ngành", "Tên lớp"],
        ExcelResource.GiaoLyVien => [.. PersonHeaders, "Email", "Số điện thoại"],
        ExcelResource.ThieuNhi => [.. PersonHeaders, "Số điện thoại phụ huynh", "Phân ngành", "Tên lớp"],
        _ => throw new ArgumentOutOfRangeException(nameof(resource))
    };

    public IReadOnlyList<ExcelRow> Read(ExcelResource resource, byte[] content, CancellationToken ct)
    {
        try
        {
            using var source = new MemoryStream(content);
            using (var zip = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true))
            {
                if (zip.Entries.Count > 128 || zip.Entries.Sum(e => e.Length) > 32L * 1024 * 1024 ||
                    zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase) ||
                                         e.FullName.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase)))
                    throw new ValidationException("Tệp Excel quá lớn hoặc có nội dung không được hỗ trợ.");
                foreach (var entry in zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/", StringComparison.OrdinalIgnoreCase)
                    && e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
                {
                    using var xml = XmlReader.Create(entry.Open(), new XmlReaderSettings { CloseInput = true });
                    var rowCount = 0;
                    var cellCount = 0;
                    var maxCells = (MaxRows + 1) * Headers(resource).Length;
                    while (xml.Read())
                    {
                        if (xml.NodeType != XmlNodeType.Element)
                            continue;
                        if ((xml.LocalName == "row" && ++rowCount > MaxRows + 1) ||
                            (xml.LocalName == "c" && ++cellCount > maxCells))
                            throw new ValidationException("Tệp Excel vượt quá giới hạn dòng hoặc cột.");
                    }
                }
            }

            source.Position = 0;
            using var book = new XLWorkbook(source);
            if (book.Worksheets.Count != 1)
                throw new ValidationException("Tệp Excel phải có đúng một trang tính.");
            var sheet = book.Worksheet(1);
            var headers = Headers(resource);
            var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            if (lastColumn != headers.Length || sheet.MergedRanges.Any() ||
                headers.Where((name, i) =>
                {
                    var cell = sheet.Cell(1, i + 1);
                    return cell.HasFormula || cell.DataType != XLDataType.Text ||
                           !string.Equals(cell.GetString().Trim().Normalize(), name, StringComparison.OrdinalIgnoreCase);
                }).Any())
                throw new ValidationException("Tiêu đề hoặc cấu trúc cột không đúng mẫu Excel.");
            if (lastRow > MaxRows + 1)
                throw new ValidationException("Tệp Excel chỉ được chứa tối đa 2.000 dòng dữ liệu.");

            var rows = new List<ExcelRow>();
            for (var index = 2; index <= lastRow; index++)
            {
                ct.ThrowIfCancellationRequested();
                var cells = Enumerable.Range(1, headers.Length).Select(col => sheet.Cell(index, col)).ToArray();
                if (cells.All(cell => cell.IsEmpty()))
                    continue;
                try
                {
                    if (cells.Any(cell => cell.HasFormula || cell.DataType == XLDataType.Error))
                        throw new ValidationException("Dòng chứa công thức hoặc giá trị lỗi Excel.");
                    rows.Add(Parse(resource, index, cells, headers));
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

    private static ExcelRow Parse(ExcelResource resource, int index, IXLCell[] cells, string[] headers)
    {
        string Text(int i, int limit, bool required = true)
        {
            var cell = cells[i];
            var value = cell.IsEmpty() ? "" : cell.DataType == XLDataType.Text ? cell.GetString().Trim() :
                throw new ValidationException($"Cột {headers[i]} phải là văn bản.");
            if ((required && value.Length == 0) || value.Length > limit || value.Any(char.IsControl))
                throw new ValidationException($"Cột {headers[i]} không hợp lệ (tối đa {limit} ký tự).");
            return value;
        }

        string Phone(int i)
        {
            var value = Text(i, 20, false);
            if (value.Length > 0 && (!value.Any(char.IsAsciiDigit) ||
                value.Skip(value[0] == '+' ? 1 : 0).Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '.' or '-' or '(' or ')'))))
                throw new ValidationException($"Cột {headers[i]} phải là số điện thoại ở dạng văn bản.");
            return value;
        }

        Lop Class(int branch, int name) => new()
        {
            PhanNganh = ReadEnum<PhanNganh>(cells[branch], headers[branch], value => value.ToDisplayName()),
            TenLop = Text(name, 50)
        };

        if (resource == ExcelResource.Lop)
            return new(index, Class(0, 1));

        var rawId = Text(0, 36, false);
        Guid? id = null;
        if (rawId.Length > 0)
        {
            if (!Guid.TryParseExact(rawId, "D", out var parsed) || parsed == Guid.Empty)
                throw new ValidationException("ID không hợp lệ.");
            id = parsed;
        }

        Domain.Entities.BaseUserEntity person;
        Lop? lop = null;
        if (resource == ExcelResource.GiaoLyVien)
        {
            var email = Text(6, 254, false);
            if (email.Length > 0 && (!MailAddress.TryCreate(email, out var address) || address.Address != email))
                throw new ValidationException("Email không hợp lệ.");
            person = new GiaoLyVien { Email = email, SoDienThoai = Phone(7) };
        }
        else
        {
            person = new ThieuNhi { SoDienThoaiPhuHuynh = Phone(6) };
            lop = Class(7, 8);
        }

        person.TenThanh = Text(1, 50);
        person.HoTenDem = Text(2, 50);
        person.Ten = Text(3, 50);
        person.NgaySinh = Date(cells[4]);
        person.GioiTinh = ReadEnum<Gender>(cells[5], headers[5], value => value == Gender.Male ? "Nam" : "Nữ");
        return new(index, person, Id: id, Class: lop);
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

    private static DateOnly Date(IXLCell cell)
    {
        DateOnly date = default;
        if (cell.DataType == XLDataType.DateTime && cell.GetDateTime().TimeOfDay == TimeSpan.Zero)
            date = DateOnly.FromDateTime(cell.GetDateTime());
        else if (cell.DataType == XLDataType.Text)
            DateOnly.TryParseExact(cell.GetString().Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

        if (date == default || date > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new ValidationException("Ngày sinh không hợp lệ. Dùng ngày Excel, dd/MM/yyyy hoặc yyyy-MM-dd.");
        return date;
    }

    public byte[] Write(ExcelResource resource, IReadOnlyList<ExcelRow> rows, CancellationToken ct)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Dữ liệu");
        var headers = Headers(resource);
        for (var i = 0; i < headers.Length; i++)
        {
            sheet.Cell(1, i + 1).SetValue(headers[i]);
            sheet.Column(i + 1).Width = i == 0 && resource != ExcelResource.Lop ? 39 : 25;
            if (headers[i] is "ID" or "Số điện thoại" or "Số điện thoại phụ huynh")
                sheet.Column(i + 1).Style.NumberFormat.Format = "@";
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.SheetView.FreezeRows(1);
        for (var i = 0; i < rows.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var row = rows[i];
            var output = sheet.Row(i + 2);
            if (row.Entity is Lop lop)
            {
                output.Cell(1).SetValue(lop.PhanNganh.ToDisplayName());
                output.Cell(2).SetValue(lop.TenLop);
                continue;
            }

            var person = (Domain.Entities.BaseUserEntity)row.Entity;
            output.Cell(1).SetValue(person.Id.ToString("D"));
            output.Cell(2).SetValue(person.TenThanh);
            output.Cell(3).SetValue(person.HoTenDem);
            output.Cell(4).SetValue(person.Ten);
            output.Cell(5).SetValue(person.NgaySinh.ToDateTime(TimeOnly.MinValue));
            output.Cell(5).Style.DateFormat.Format = "dd/MM/yyyy";
            output.Cell(6).SetValue(person.GioiTinh == Gender.Male ? "Nam" : "Nữ");
            if (person is GiaoLyVien glv)
            {
                output.Cell(7).SetValue(glv.Email);
                output.Cell(8).SetValue(glv.SoDienThoai);
            }
            else
            {
                output.Cell(7).SetValue(((ThieuNhi)person).SoDienThoaiPhuHuynh);
                output.Cell(8).SetValue(row.Class!.PhanNganh.ToDisplayName());
                output.Cell(9).SetValue(row.Class.TenLop);
            }
        }

        using var target = new MemoryStream();
        book.SaveAs(target);
        return target.ToArray();
    }
}
