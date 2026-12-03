using QuanLyThieuNhi.Application.Commands.Excel;
using QuanLyThieuNhi.Domain.Entities;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;

namespace QuanLyThieuNhi.Infrastructure.Excel;

internal static class ExcelFieldRegistry
{
    internal sealed record Field(ExcelFieldType Type, bool Required, int MaxLength, Func<BaseEntity, object> Read,
        bool Writable = true);

    private static readonly IReadOnlyDictionary<string, Field> Person = new Dictionary<string, Field>
    {
        [nameof(BaseEntity.Id)] = new(ExcelFieldType.Guid, false, 36, x => x.Id),
        [nameof(BaseUserEntity.TenThanh)] = new(ExcelFieldType.String, true, 50, x => ((BaseUserEntity)x).TenThanh),
        [nameof(BaseUserEntity.HoTenDem)] = new(ExcelFieldType.String, true, 50, x => ((BaseUserEntity)x).HoTenDem),
        [nameof(BaseUserEntity.Ten)] = new(ExcelFieldType.String, true, 50, x => ((BaseUserEntity)x).Ten),
        [nameof(BaseUserEntity.NgaySinh)] = new(ExcelFieldType.Date, true, 0, x => ((BaseUserEntity)x).NgaySinh),
        [nameof(BaseUserEntity.GioiTinh)] = new(ExcelFieldType.Gender, true, 0, x => ((BaseUserEntity)x).GioiTinh)
    };

    private static readonly IReadOnlyDictionary<ExcelResource, IReadOnlyDictionary<string, Field>> Fields =
        new Dictionary<ExcelResource, IReadOnlyDictionary<string, Field>>
        {
            [ExcelResource.Lop] = new Dictionary<string, Field>
            {
                [nameof(Lop.Id)] = new(ExcelFieldType.Guid, false, 36, x => x.Id, Writable: false),
                [nameof(Lop.PhanNganh)] = new(ExcelFieldType.PhanNganh, true, 0, x => ((Lop)x).PhanNganh),
                [nameof(Lop.TenLop)] = new(ExcelFieldType.String, true, 50, x => ((Lop)x).TenLop)
            },
            [ExcelResource.GiaoLyVien] = new Dictionary<string, Field>(Person)
            {
                [nameof(GiaoLyVien.Email)] = new(ExcelFieldType.Email, false, 254, x => ((GiaoLyVien)x).Email),
                [nameof(GiaoLyVien.SoDienThoai)] = new(ExcelFieldType.Phone, false, 20, x => ((GiaoLyVien)x).SoDienThoai)
            },
            [ExcelResource.ThieuNhi] = new Dictionary<string, Field>(Person)
            {
                [nameof(ThieuNhi.SoDienThoaiPhuHuynh)] = new(ExcelFieldType.Phone, false, 20, x => ((ThieuNhi)x).SoDienThoaiPhuHuynh)
            }
        };

    internal static Field Get(ExcelResource source, string field) =>
        Fields[source].TryGetValue(field, out var registered)
            ? registered
            : throw new InvalidDataException($"Trường Excel chưa đăng ký: {source}.{field}.");

    internal static IEnumerable<string> Required(ExcelResource source) =>
        Fields[source].Where(pair => pair.Value.Required).Select(pair => pair.Key);

    internal static bool SupportsSources(ExcelResource resource, IReadOnlyList<ExcelResource> sources) =>
        resource == ExcelResource.ThieuNhi
            ? sources.SequenceEqual([ExcelResource.ThieuNhi, ExcelResource.Lop])
            : sources.SequenceEqual([resource]);

    internal static ExcelRow CreateRow(ExcelResource resource, int number,
        IReadOnlyDictionary<(int Source, string Name), object?> values)
    {
        T Value<T>(int source, string field) => values.GetValueOrDefault((source, field)) is T value ? value : default!;
        Lop ReadClass(int source) => new()
        {
            PhanNganh = Value<PhanNganh>(source, nameof(Lop.PhanNganh)),
            TenLop = Value<string>(source, nameof(Lop.TenLop))
        };

        if (resource == ExcelResource.Lop)
            return new(number, ReadClass(1));

        BaseUserEntity person = resource == ExcelResource.GiaoLyVien
            ? new GiaoLyVien
            {
                Email = Value<string>(1, nameof(GiaoLyVien.Email)) ?? "",
                SoDienThoai = Value<string>(1, nameof(GiaoLyVien.SoDienThoai)) ?? ""
            }
            : new ThieuNhi { SoDienThoaiPhuHuynh = Value<string>(1, nameof(ThieuNhi.SoDienThoaiPhuHuynh)) ?? "" };

        person.TenThanh = Value<string>(1, nameof(BaseUserEntity.TenThanh));
        person.HoTenDem = Value<string>(1, nameof(BaseUserEntity.HoTenDem));
        person.Ten = Value<string>(1, nameof(BaseUserEntity.Ten));
        person.NgaySinh = Value<DateOnly>(1, nameof(BaseUserEntity.NgaySinh));
        person.GioiTinh = Value<Gender>(1, nameof(BaseUserEntity.GioiTinh));
        return new(number, person, Id: Value<Guid?>(1, nameof(BaseEntity.Id)),
            Class: resource == ExcelResource.ThieuNhi ? ReadClass(2) : null,
            PresentFields: values.Keys.Where(key => key.Source == 1).Select(key => key.Name).ToHashSet(StringComparer.Ordinal));
    }
}
