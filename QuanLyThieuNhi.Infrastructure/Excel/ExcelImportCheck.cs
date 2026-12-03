using System.Globalization;
using System.Text.RegularExpressions;
using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Infrastructure.Excel;

internal static partial class ExcelImportCheck
{
    [GeneratedRegex(@"^\s*(?<name>[^\s<>=]+)\s*(?<op><>|<=|>=|=|<|>)\s*(?<literal>'(?:[^']|'')*'|[^\s']+)\s*$",
        RegexOptions.CultureInvariant)]
    private static partial Regex Expression();

    internal static Func<IReadOnlyDictionary<string, object?>, bool> Parse(string expression,
        IReadOnlyDictionary<string, ExcelTemplateField> fields)
    {
        var match = Expression().Match(expression);
        var name = match.Groups["name"].Value;
        var op = match.Groups["op"].Value;
        var raw = match.Groups["literal"].Value;
        if (!match.Success || !fields.TryGetValue(name, out var field))
            throw Invalid();

        if (raw == "''" && op is "=" or "<>")
            return values => op == "=" ? IsBlank(values[name]) : !IsBlank(values[name]);

        var ordered = field.Type is ExcelFieldType.Date or ExcelFieldType.Number;
        if (!ordered && op is not ("=" or "<>"))
            throw Invalid();

        var literal = ReadLiteral(field.Type, raw);
        return values =>
        {
            if (IsBlank(values[name]))
                return false;

            var comparison = values[name] is string text
                ? string.CompareOrdinal(text, (string)literal)
                : ((IComparable)values[name]!).CompareTo(literal);
            return op switch
            {
                "=" => comparison == 0,
                "<>" => comparison != 0,
                ">" => comparison > 0,
                "<" => comparison < 0,
                ">=" => comparison >= 0,
                "<=" => comparison <= 0,
                _ => false
            };
        };
    }

    private static bool IsBlank(object? value) => value is null || value is string { Length: 0 };

    private static object ReadLiteral(ExcelFieldType type, string raw)
    {
        var quoted = raw[0] == '\'';
        var value = quoted ? raw[1..^1].Replace("''", "'", StringComparison.Ordinal) : raw;
        return type switch
        {
            ExcelFieldType.String or ExcelFieldType.Email or ExcelFieldType.Phone when quoted => value,
            ExcelFieldType.Guid when Guid.TryParseExact(value, "D", out var id) => id,
            ExcelFieldType.Date when DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date) => date,
            ExcelFieldType.Number when decimal.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var number) => number,
            ExcelFieldType.Gender when TryEnum<Gender>(value, out var gender) => gender,
            ExcelFieldType.PhanNganh when TryEnum<PhanNganh>(value, out var branch) => branch,
            _ => throw Invalid()
        };
    }

    private static bool TryEnum<T>(string value, out T parsed) where T : struct, Enum =>
        Enum.TryParse(value, false, out parsed) && !value.Contains(',') && Enum.IsDefined(parsed);

    private static InvalidDataException Invalid() => new("Điều kiện kiểm tra của mẫu Excel không hợp lệ.");
}
