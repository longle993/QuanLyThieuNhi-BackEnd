using QuanLyThieuNhi.Domain.Entities;
using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Commands.Excel.Import;

public static class ImportPlanner
{
    public static IReadOnlyList<ExcelRowResult> Plan(ExcelResource resource, ExcelMode mode,
        IReadOnlyList<ExcelRow> rows, IReadOnlyList<Lop> classes, IReadOnlyList<BaseUserEntity> people,
        IReadOnlyDictionary<int, int>? classKeys = null, IReadOnlyDictionary<int, Lop>? classMatches = null)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var classesByName = classes.ToLookup(ClassKey, StringComparer.OrdinalIgnoreCase);
        var peopleById = people.ToDictionary(x => x.Id);
        var peopleByName = people.ToLookup(PersonKey, StringComparer.OrdinalIgnoreCase);
        var result = new List<ExcelRowResult>(rows.Count);

        foreach (var row in rows)
        {
            if (row.Error is { } error)
            {
                result.Add(new(row.Number, "error", error));
                continue;
            }

            var matchedClass = classMatches is null
                ? row.Class is { } requested ? classesByName[ClassKey(requested)].FirstOrDefault() : null
                : classMatches.GetValueOrDefault(row.Number);
            if (resource == ExcelResource.ThieuNhi && matchedClass is null)
            {
                result.Add(new(row.Number, "error", "Không tìm thấy lớp trong năm học đã chọn."));
                continue;
            }

            BaseEntity? match;
            string key;
            if (row.Entity is Lop lop)
            {
                key = classKeys is null ? ClassKey(lop) : classKeys[row.Number].ToString();
                match = classMatches is null ? classesByName[key].FirstOrDefault() : matchedClass;
            }
            else
            {
                var person = (BaseUserEntity)row.Entity;
                var name = PersonKey(person);
                if (row.Id is { } id)
                {
                    match = peopleById.GetValueOrDefault(id);
                    if (match is null)
                    {
                        result.Add(new(row.Number, "error", "ID không tồn tại trong danh sách này."));
                        continue;
                    }
                    key = id.ToString("D");
                }
                else
                {
                    var candidates = peopleByName[name].Select(x => x.Id).Order().ToArray();
                    if (candidates.Length > 0)
                    {
                        result.Add(new(row.Number, mode == ExcelMode.Replace ? "error" : "skip",
                            "Có bản ghi trùng họ tên và ngày sinh. Dùng ID từ tệp xuất để xác định đúng người.",
                            CandidateIds: candidates));
                        continue;
                    }
                    else
                    {
                        key = name;
                        match = null;
                    }
                }
            }

            if (!seen.Add(key))
            {
                result.Add(new(row.Number, mode == ExcelMode.Skip ? "skip" : "error", "Dòng trùng trong tệp.", match?.Id));
                continue;
            }

            result.Add(match is null
                ? new(row.Number, "create", "Bản ghi mới.")
                : mode == ExcelMode.Skip
                    ? new(row.Number, "skip", "Bản ghi đã tồn tại.", match.Id)
                    : new(row.Number, "replace", "Thay thế bản ghi đã xác định.", match.Id));
        }
        return result;
    }

    private static string ClassKey(Lop lop) => $"{(int)lop.PhanNganh}:{lop.TenLop.TrimEnd()}";

    private static string PersonKey(BaseUserEntity person) =>
        $"{person.NgaySinh:yyyy-MM-dd}|{person.HoTenDem.Trim()} {person.Ten.Trim()}".Normalize();
}
