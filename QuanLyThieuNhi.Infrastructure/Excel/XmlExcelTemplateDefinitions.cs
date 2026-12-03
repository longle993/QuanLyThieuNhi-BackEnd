using System.Buffers.Binary;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using QuanLyThieuNhi.Application.Commands.Excel;

namespace QuanLyThieuNhi.Infrastructure.Excel;

internal sealed record ExcelTemplateDocument(ExcelTemplateKey Key, Stream Xml);

internal sealed class XmlExcelTemplateDefinitions(IReadOnlyDictionary<ExcelTemplateKey, ExcelTemplateDefinition> templates)
    : IExcelTemplateDefinitions
{
    private const string Prefix = "QuanLyThieuNhi.Infrastructure.Excel.Templates.";

    public ExcelTemplateDefinition Get(ExcelTemplateKey key) => templates.TryGetValue(key, out var definition)
        ? definition
        : throw new InvalidOperationException($"Thiếu cấu hình mẫu Excel trong bản triển khai ({key}).");

    internal static XmlExcelTemplateDefinitions LoadPackaged()
    {
        var assembly = typeof(XmlExcelTemplateDefinitions).Assembly;
        using var schema = Open(assembly, Prefix + "ExcelTemplate.xsd");
        using var baseline = Open(assembly, Prefix + "BaseTemplate.xml");
        var documents = new List<ExcelTemplateDocument>();
        try
        {
            foreach (var name in assembly.GetManifestResourceNames().Where(name =>
                name.StartsWith(Prefix, StringComparison.Ordinal) && name.EndsWith(".xml", StringComparison.Ordinal) &&
                name != Prefix + "BaseTemplate.xml"))
            {
                using var resource = Open(assembly, name);
                var xml = ReadText(resource);
                var root = Parse(xml);
                var parts = name[Prefix.Length..].Split('.');
                if (parts.Length != 3)
                    throw Invalid("Tên tài nguyên mẫu Excel không hợp lệ.");

                var key = new ExcelTemplateKey(ParseEnum<ExcelDirection>(parts[0]),
                    ParseEnum<ExcelResource>(Attribute(root, "resource")), parts[1]);
                documents.Add(new(key, new MemoryStream(Encoding.UTF8.GetBytes(xml))));
            }

            return Load(schema, baseline, documents);
        }
        finally
        {
            foreach (var document in documents)
                document.Xml.Dispose();
        }
    }

    internal static XmlExcelTemplateDefinitions Load(Stream schema, Stream baseTemplate,
        IEnumerable<ExcelTemplateDocument> documents)
    {
        using var schemaReader = XmlReader.Create(schema, ReaderSettings());
        var schemas = new XmlSchemaSet { XmlResolver = null };
        schemas.Add(null, schemaReader);
        schemas.Compile();

        var baseXml = ReadText(baseTemplate);
        var baseline = Parse(baseXml, schemas);
        if (baseline.Name != "baseTemplate")
            throw Invalid("Mẫu cha Excel không hợp lệ.");

        var layout = new ExcelLayout(Attribute(baseline, "fontName"),
            double.Parse(Attribute(baseline, "fontSize"), CultureInfo.InvariantCulture),
            Number(baseline, "titleRow"), Number(baseline, "subtitleRow"), Number(baseline, "headerRow"), Number(baseline, "dataRow"));
        if (string.IsNullOrWhiteSpace(layout.FontName) || layout.FontSize is < 1 or > 409 ||
            layout.TitleRow >= layout.SubtitleRow || layout.SubtitleRow >= layout.HeaderRow ||
            layout.HeaderRow >= layout.DataRow || layout.DataRow > 1_048_576 - 1_999)
            throw Invalid("Bố cục của BaseTemplate không hợp lệ.");

        var definitions = new Dictionary<ExcelTemplateKey, ExcelTemplateDefinition>();
        foreach (var document in documents)
        {
            var xml = ReadText(document.Xml);
            var template = Parse(xml, schemas);
            var definition = ReadDefinition(document.Key, layout, template, Hash(baseXml, xml));
            if (!definitions.TryAdd(document.Key, definition))
                throw Invalid("Khóa mẫu Excel bị trùng.");
        }
        return new(definitions);
    }

    private static ExcelTemplateDefinition ReadDefinition(ExcelTemplateKey key, ExcelLayout layout, XElement root, string hash)
    {
        if (root.Name != "template" || Attribute(root, "id") != key.TemplateId ||
            key.TemplateId.Length is < 1 or > 64 ||
            key.TemplateId.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_')) ||
            Attribute(root, "resource") != key.Resource.ToString())
            throw Invalid("Khóa mẫu Excel không khớp với nội dung đăng ký.");

        var sources = root.Element("tables")!.Elements("table").Select((table, index) =>
        {
            if (Number(table, "index") != index + 1)
                throw Invalid("Chỉ số nguồn Excel phải liên tục từ 1 và đúng thứ tự khai báo.");
            return ParseEnum<ExcelResource>(Attribute(table, "name"));
        }).ToArray();
        if (!ExcelFieldRegistry.SupportsSources(key.Resource, sources))
            throw Invalid("Tổ hợp nguồn Excel chưa có truy vấn hoặc ánh xạ đăng ký.");

        var columns = root.Element("fields")!.Elements("field").ToArray();
        if (columns.Length > 16_384)
            throw Invalid("Mẫu Excel có quá nhiều cột.");
        var fields = columns.Select(column => ReadField(key.Direction, sources, column)).ToArray();
        var byName = new Dictionary<string, ExcelTemplateField>(StringComparer.OrdinalIgnoreCase);
        var headers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var references = new HashSet<(int, string)>();
        foreach (var field in fields)
        {
            if (!byName.TryAdd(field.ColumnName, field) || !headers.Add(field.Header.Trim().Normalize()))
                throw Invalid("Tên cột hoặc tiêu đề Excel bị trùng.");
            if (!references.Add((field.SourceOrdinal, field.FieldName)) && key.Direction == ExcelDirection.Import)
                throw Invalid("Hai cột nhập cùng tham chiếu một trường.");
        }

        if (key.Direction == ExcelDirection.Import)
        {
            for (var source = 0; source < sources.Length; source++)
                foreach (var field in ExcelFieldRegistry.Required(sources[source]))
                    if (!references.Contains((source + 1, field)))
                        throw Invalid($"Mẫu nhập thiếu trường bắt buộc: {sources[source]}.{field}.");

            for (var i = 0; i < fields.Length; i++)
                if ((string?)columns[i].Attribute("check") is { } check)
                    fields[i] = fields[i] with { Check = ExcelImportCheck.Parse(check, byName) };
        }

        return new(new(key, Number(root, "version"), hash), layout, Text(root, "title"), Text(root, "subtitle"), sources, fields);
    }

    private static ExcelTemplateField ReadField(ExcelDirection direction, ExcelResource[] sources, XElement column)
    {
        var reference = Attribute(column, "reference").Split('.');
        if (reference.Length != 2 || !int.TryParse(reference[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ordinal)
            || ordinal <= 0 || ordinal > sources.Length)
            throw Invalid("Tham chiếu trường Excel không hợp lệ.");

        var field = ExcelFieldRegistry.Get(sources[ordinal - 1], reference[1]);
        var type = ParseEnum<ExcelFieldType>(Attribute(column, "type"));
        if (type != field.Type || (direction == ExcelDirection.Import && !field.Writable))
            throw Invalid("Kiểu hoặc quyền ghi trường Excel không hợp lệ.");
        if (direction == ExcelDirection.Export && column.Attribute("check") is not null)
            throw Invalid("Mẫu xuất Excel không hỗ trợ điều kiện kiểm tra.");

        var header = Attribute(column, "header");
        if (string.IsNullOrWhiteSpace(header) || header.Length > 32_767)
            throw Invalid("Tiêu đề cột Excel không hợp lệ.");
        return new(Attribute(column, "columnName"), header, type, ordinal, reference[1]);
    }

    private static Stream Open(Assembly assembly, string name) =>
        assembly.GetManifestResourceStream(name) ?? throw Invalid($"Thiếu tài nguyên {name}.");

    private static string ReadText(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return reader.ReadToEnd().Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
    }

    private static XmlReaderSettings ReaderSettings() => new() { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };

    private static XElement Parse(string value, XmlSchemaSet? schemas = null)
    {
        try
        {
            var settings = ReaderSettings();
            if (schemas is not null)
            {
                settings.Schemas = schemas;
                settings.ValidationType = ValidationType.Schema;
            }
            using var reader = XmlReader.Create(new StringReader(value), settings);
            return XDocument.Load(reader).Root ?? throw Invalid("XML của mẫu Excel không có phần tử gốc.");
        }
        catch (Exception ex) when (ex is XmlException or XmlSchemaException)
        {
            throw new InvalidDataException("XML của mẫu Excel không hợp lệ.", ex);
        }
    }

    private static int Number(XElement element, string name) =>
        int.TryParse(Attribute(element, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value : throw Invalid($"Giá trị {name} không hợp lệ.");

    private static string Attribute(XElement element, string name) =>
        (string?)element.Attribute(name) ?? throw Invalid($"Thiếu thuộc tính {name}.");

    private static string Text(XElement element, string name) =>
        element.Element(name)?.Value is { Length: <= 32_767 } value ? value : throw Invalid($"Nội dung {name} không hợp lệ.");

    private static T ParseEnum<T>(string raw) where T : struct, Enum =>
        Enum.TryParse<T>(raw, out var value) && Enum.IsDefined(value) && value.ToString() == raw ? value : throw Invalid($"Giá trị {raw} chưa đăng ký.");

    private static string Hash(string baseline, string child)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Append(baseline);
        Append(child);
        return Convert.ToHexString(sha.GetHashAndReset());

        void Append(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            Span<byte> length = stackalloc byte[sizeof(uint)];
            BinaryPrimitives.WriteUInt32BigEndian(length, (uint)bytes.Length);
            sha.AppendData(length);
            sha.AppendData(bytes);
        }
    }

    private static InvalidDataException Invalid(string message) => new(message);
}
