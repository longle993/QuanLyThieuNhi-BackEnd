using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Xml.Linq;
using ClosedXML.Excel;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Application.Exceptions;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Infrastructure.Excel;
using Xunit;

namespace QuanLyThieuNhi.Tests;

public sealed class ExcelTemplateDefinitionTests
{
    [Fact]
    public void LoadsTwoFieldSetsForSameResource()
    {
        var original = Packaged(".Export.001.xml");
        var alternate = Change(original, root =>
        {
            root.SetAttributeValue("id", "test-alternate");
            var fields = root.Element("fields")!;
            var first = fields.Elements("field").First();
            first.Remove();
            first.SetAttributeValue("header", "Nhận diện ở cuối");
            fields.Add(first);
        });

        var loaded = Load(Packaged(".BaseTemplate.xml"), ("Export", "GiaoLyVien", "001", original),
            ("Export", "GiaoLyVien", "test-alternate", alternate));

        var standardNames = Fields(loaded.Get("Export", "GiaoLyVien", "001")).Select(field => Prop<string>(field, "ColumnName")).ToArray();
        var alternateFields = Fields(loaded.Get("Export", "GiaoLyVien", "test-alternate")).ToArray();
        Assert.True(standardNames.Length >= 2);
        Assert.Equal(standardNames.Skip(1).Append(standardNames[0]),
            alternateFields.Select(field => Prop<string>(field, "ColumnName")));
        Assert.Equal("Nhận diện ở cuối", Prop<string>(alternateFields[^1], "Header"));
    }

    [Fact]
    public void ResolvesSameNamedFieldsBySourceOrdinal()
    {
        var xml = Change(Packaged(".Export.002.xml"), root => root.Element("fields")!.ReplaceNodes(
            new XElement("field", new XAttribute("columnName", "PersonId"), new XAttribute("header", "Mã thiếu nhi"),
                new XAttribute("type", "Guid"), new XAttribute("reference", "1.Id")),
            new XElement("field", new XAttribute("columnName", "ClassId"), new XAttribute("header", "Mã lớp"),
                new XAttribute("type", "Guid"), new XAttribute("reference", "2.Id"))));

        var definition = Load(Packaged(".BaseTemplate.xml"), ("Export", "ThieuNhi", "002", xml))
            .Get("Export", "ThieuNhi", "002");
        Assert.Collection(Fields(definition),
            field => Assert.Equal(1, Prop<int>(field, "SourceOrdinal")),
            field => Assert.Equal(2, Prop<int>(field, "SourceOrdinal")));
    }

    [Theory]
    [InlineData("reference", "9.Id")]
    [InlineData("reference", "1.Missing")]
    [InlineData("check", "Id = ''")]
    [InlineData("type", "UnknownType")]
    public void RejectsUnknownReferenceOrRule(string attribute, string value)
    {
        var invalid = Change(Packaged(".Export.001.xml"),
            root => root.Element("fields")!.Elements("field").First().SetAttributeValue(attribute, value));
        Assert.Throws<InvalidDataException>(() => Load(Packaged(".BaseTemplate.xml"),
            ("Export", "GiaoLyVien", "001", invalid)));
    }

    [Fact]
    public void RejectsDocumentTypeDeclarations()
    {
        var xml = Packaged(".Import.001.xml");
        var dangerousDeclaration = "<!DOCTYPE template [<!ENTITY sample 'unexpected'>]>";
        var start = xml.IndexOf("<template", StringComparison.Ordinal);
        Assert.True(start >= 0);
        Assert.Throws<InvalidDataException>(() => Load(Packaged(".BaseTemplate.xml"),
            ("Import", "GiaoLyVien", "001", xml.Insert(start, dangerousDeclaration))));
    }

    [Fact]
    public void BaseChangeChangesEffectiveHash()
    {
        var baseline = Packaged(".BaseTemplate.xml");
        var derived = ("Export", "Lop", "003", Packaged(".Export.003.xml"));
        var changedBase = Change(baseline, root => root.SetAttributeValue("fontSize", 17));
        var original = Load(baseline, derived).Get("Export", "Lop", "003");
        var lineEndingVariant = Load(baseline.ReplaceLineEndings("\r\n"), derived).Get("Export", "Lop", "003");
        var changed = Load(changedBase, derived).Get("Export", "Lop", "003");
        Assert.Matches("^[0-9A-F]{64}$", Hash(original));
        Assert.Equal(Hash(original), Hash(lineEndingVariant));
        Assert.NotEqual(Hash(original), Hash(changed));
    }

    [Fact]
    public void WritesConfiguredLayoutAndVersionMetadata()
    {
        var layout = Change(Packaged(".BaseTemplate.xml"), root =>
        {
            root.SetAttributeValue("fontName", "Arial");
            root.SetAttributeValue("fontSize", 17);
            root.SetAttributeValue("titleRow", 2);
            root.SetAttributeValue("subtitleRow", 3);
            root.SetAttributeValue("headerRow", 5);
            root.SetAttributeValue("dataRow", 6);
        });
        var xml = Change(Packaged(".Import.003.xml"), root =>
        {
            root.Element("title")!.Value = "Mẫu A";
            root.Element("subtitle")!.Value = "Phụ đề B";
        });
        var definition = Load(layout, ("Import", "Lop", "003", xml)).Get("Import", "Lop", "003");
        var template = Write(definition);
        using var book = Open(template);
        var sheet = book.Worksheet(1);
        Assert.Equal("Mẫu A", sheet.Cell(2, 1).GetString());
        Assert.Equal("Phụ đề B", sheet.Cell(3, 1).GetString());
        Assert.Equal(Prop<string>(Fields(definition).First(), "Header"), sheet.Cell(5, 1).GetString());
        Assert.Equal("Arial", sheet.Cell(5, 1).Style.Font.FontName);
        Assert.Equal(17d, sheet.Cell(5, 1).Style.Font.FontSize);

        var expected = new Dictionary<string, string>
        {
            ["ExcelDirection"] = "Import", ["ExcelResource"] = "Lop", ["ExcelTemplateId"] = "003",
            ["ExcelTemplateVersion"] = "1", ["ExcelTemplateHash"] = Hash(definition)
        };
        using var zip = new ZipArchive(new MemoryStream(template));
        using var properties = zip.GetEntry("docProps/custom.xml")!.Open();
        var actual = XDocument.Load(properties).Root!.Elements().ToDictionary(
            property => (string)property.Attribute("name")!, property => property.Value);
        foreach (var (name, value) in expected)
            Assert.Equal(value, actual[name]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ExcelTemplateVersion")]
    [InlineData("ExcelTemplateHash")]
    [InlineData("ExcelTemplateId")]
    [InlineData("ExcelDirection")]
    [InlineData("ExcelResource")]
    public void RejectsMissingStaleOrForeignMetadata(string? property)
    {
        var definition = Load(Packaged(".BaseTemplate.xml"), ("Import", "Lop", "003", Packaged(".Import.003.xml")))
            .Get("Import", "Lop", "003");
        var template = Write(definition);
        using var book = property is null ? new XLWorkbook() : Open(template);
        if (property is null)
            book.AddWorksheet().Cell(1, 1).SetValue("Bảng mẫu cũ");
        var file = property is null ? Save(book) : ExcelWorkbookEdits.Save(book, template, property, "unexpected");

        var error = Assert.Throws<ResourceConflictException>(() => Read(definition, file));
        Assert.Contains("tải", error.Message.ToLowerInvariant());
    }

    [Fact]
    public void ReadsByConfiguredColumnsAndRunsImportCheck()
    {
        var xml = Change(Packaged(".Import.003.xml"), root =>
        {
            var fields = root.Element("fields")!;
            var name = fields.Elements("field").Single(field => (string?)field.Attribute("reference") == "1.TenLop");
            name.Remove();
            name.SetAttributeValue("check", "TenLop <> 'Mẫu cấm'");
            fields.AddFirst(name);
        });
        var definition = Load(Packaged(".BaseTemplate.xml"), ("Import", "Lop", "003", xml)).Get("Import", "Lop", "003");
        var template = Write(definition);
        using var book = Open(template);
        var sheet = book.Worksheet(1);
        sheet.Cell(5, 1).SetValue("Mẫu cấm");
        sheet.Cell(5, 2).SetValue("Ấu Nhi");
        var badFile = ExcelWorkbookEdits.Save(book, template);
        var row = Assert.Single(Read(definition, badFile));
        Assert.Equal(5, Prop<int>(row, "Number"));
        Assert.Contains("Tên lớp", Prop<string>(row, "Error"));
        using var corrected = Open(badFile);
        corrected.Worksheet(1).Cell(5, 1).SetValue("Lớp hợp lệ");
        var goodRow = Assert.Single(Read(definition, ExcelWorkbookEdits.Save(corrected, badFile)));
        Assert.Equal("Lớp hợp lệ", Prop<string>(Prop<object>(goodRow, "Entity"), "TenLop"));
    }

    [Fact]
    public void BlankColumnRemainsDeclaredButOmittedColumnDoesNot()
    {
        var xml = Change(Packaged(".Import.001.xml"), root => root.Element("fields")!.Elements("field")
            .Single(field => (string?)field.Attribute("reference") == "1.Email").Remove());
        var definition = Load(Packaged(".BaseTemplate.xml"), ("Import", "GiaoLyVien", "001", xml))
            .Get("Import", "GiaoLyVien", "001");
        var template = Write(definition);
        using var book = Open(template);
        var sheet = book.Worksheet(1);
        var columns = sheet.Row(4).CellsUsed().ToDictionary(cell => cell.GetString(), cell => cell.Address.ColumnNumber);
        sheet.Cell(5, columns["Tên thánh"]).SetValue("Maria");
        sheet.Cell(5, columns["Họ tên đệm"]).SetValue("Nguyễn");
        sheet.Cell(5, columns["Tên"]).SetValue("An");
        sheet.Cell(5, columns["Ngày sinh"]).SetValue(new DateTime(1995, 7, 3));
        sheet.Cell(5, columns["Giới tính"]).SetValue("Nữ");

        var row = Assert.Single(Read(definition, ExcelWorkbookEdits.Save(book, template)));
        var presentFields = ((IEnumerable)Prop<object>(row, "PresentFields")).Cast<object>()
            .Select(field => field.ToString()).ToArray();
        Assert.DoesNotContain(presentFields, name => name?.EndsWith("Email", StringComparison.Ordinal) == true);
        Assert.Contains(presentFields, name => name?.EndsWith("SoDienThoai", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void WritesActualValuesFromTwoSameNamedSources()
    {
        var xml = Change(Packaged(".Export.002.xml"), root => root.Element("fields")!.ReplaceNodes(
            new XElement("field", new XAttribute("columnName", "FirstId"), new XAttribute("header", "Hồ sơ"),
                new XAttribute("type", "Guid"), new XAttribute("reference", "1.Id")),
            new XElement("field", new XAttribute("columnName", "SecondId"), new XAttribute("header", "Lớp"),
                new XAttribute("type", "Guid"), new XAttribute("reference", "2.Id"))));
        var definition = (ExcelTemplateDefinition)Load(Packaged(".BaseTemplate.xml"), ("Export", "ThieuNhi", "002", xml))
            .Get("Export", "ThieuNhi", "002");
        var child = new ThieuNhi();
        var lop = new Lop();
        var file = new ClosedXmlWorkbook().Write(definition, [new ExcelRow(5, child, Class: lop)], CancellationToken.None);
        using var book = Open(file);
        Assert.Equal(child.Id.ToString("D"), book.Worksheet(1).Cell(5, 1).GetString());
        Assert.Equal(lop.Id.ToString("D"), book.Worksheet(1).Cell(5, 2).GetString());
    }

    internal static object GetPackagedDefinition(string direction, string resource, string id) =>
        Load(Packaged(".BaseTemplate.xml"), (direction, resource, id, Packaged($".{direction}.{id}.xml")))
            .Get(direction, resource, id);

    private static Type Infrastructure(string name) => typeof(ClosedXmlWorkbook).Assembly
        .GetType($"QuanLyThieuNhi.Infrastructure.Excel.{name}") ?? throw new Xunit.Sdk.XunitException($"Thiếu lớp {name}.");

    private static Type Contracts(string name) => typeof(Application.Exceptions.ResourceConflictException).Assembly
        .GetType($"QuanLyThieuNhi.Application.Commands.Excel.{name}") ?? throw new Xunit.Sdk.XunitException($"Thiếu kiểu {name}.");

    private static object Key(string direction, string resource, string id) =>
        Activator.CreateInstance(Contracts("ExcelTemplateKey"), Enum.Parse(Contracts("ExcelDirection"), direction),
            Enum.Parse(Contracts("ExcelResource"), resource), id)!;

    private static Fixture Load(string baseline, params (string Direction, string Resource, string Id, string Xml)[] documents)
    {
        var loader = Infrastructure("XmlExcelTemplateDefinitions");
        var document = Infrastructure("ExcelTemplateDocument");
        var inputs = Array.CreateInstance(document, documents.Length);
        var streams = documents.Select(item => Stream(item.Xml)).ToArray();
        using var schema = Stream(Packaged(".ExcelTemplate.xsd"));
        using var baseTemplate = Stream(baseline);
        try
        {
            for (var i = 0; i < documents.Length; i++)
            {
                var item = documents[i];
                inputs.SetValue(Activator.CreateInstance(document, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                    null, [Key(item.Direction, item.Resource, item.Id), streams[i]], null), i);
            }
            return new(Invoke(loader, null, "Load", schema, baseTemplate, inputs));
        }
        finally
        {
            foreach (var stream in streams) stream.Dispose();
        }
    }

    private sealed record Fixture(object Loader)
    {
        public object Get(string direction, string resource, string key) =>
            Invoke(Loader.GetType(), Loader, "Get", Key(direction, resource, key));
    }

    private static object Invoke(Type type, object? instance, string name, params object[] arguments)
    {
        var method = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
            .Single(candidate => (candidate.Name == name || candidate.Name.EndsWith("." + name, StringComparison.Ordinal))
                && candidate.GetParameters().Select(parameter => parameter.ParameterType).Zip(arguments, (parameter, arg) => parameter.IsInstanceOfType(arg)).All(matches => matches)
                && candidate.GetParameters().Length == arguments.Length);
        try { return method.Invoke(instance, arguments)!; }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    private static string Packaged(string suffix)
    {
        var assembly = typeof(ClosedXmlWorkbook).Assembly;
        var name = Assert.Single(assembly.GetManifestResourceNames(), name => name.EndsWith(suffix, StringComparison.Ordinal));
        using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }

    private static string Change(string xml, Action<XElement> update)
    {
        var document = XDocument.Parse(xml);
        update(document.Root!);
        return document.ToString(System.Xml.Linq.SaveOptions.DisableFormatting);
    }

    private static MemoryStream Stream(string value) => new(Encoding.UTF8.GetBytes(value));
    private static XLWorkbook Open(byte[] bytes) => new(new MemoryStream(bytes));
    private static byte[] Save(XLWorkbook book)
    {
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
    private static T Prop<T>(object value, string property) =>
        (T)(value.GetType().GetProperty(property)?.GetValue(value) ?? throw new Xunit.Sdk.XunitException($"Thiếu giá trị {property}."));
    private static string Hash(object definition) => Prop<string>(Prop<object>(definition, "Revision"), "Hash");
    private static IEnumerable<object> Fields(object definition) => ((IEnumerable)Prop<object>(definition, "Fields")).Cast<object>();
    private static byte[] Write(object definition)
    {
        var row = definition.GetType().Assembly.GetType("QuanLyThieuNhi.Application.Commands.Excel.ExcelRow", throwOnError: true)!;
        var workbook = new ClosedXmlWorkbook();
        return (byte[])Invoke(workbook.GetType(), workbook, "Write", definition, Array.CreateInstance(row, 0), CancellationToken.None);
    }
    private static IEnumerable<object> Read(object definition, byte[] bytes)
    {
        var workbook = new ClosedXmlWorkbook();
        return ((IEnumerable)Invoke(workbook.GetType(), workbook, "Read", definition, bytes, CancellationToken.None)).Cast<object>();
    }
}
