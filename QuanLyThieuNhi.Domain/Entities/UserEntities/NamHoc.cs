namespace QuanLyThieuNhi.Domain.Entities.UserEntities;

public sealed class NamHoc : BaseEntity
{
    public string TenNamHoc { get; set; } = string.Empty;
    public DateOnly TuNgay { get; set; }
    public DateOnly DenNgay { get; set; }
}
