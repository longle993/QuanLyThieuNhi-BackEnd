namespace QuanLyThieuNhi.Domain.Entities.UserEntities;

public sealed class GhiDanh : BaseEntity
{
    public Guid ThieuNhiId { get; set; }
    public ThieuNhi ThieuNhi { get; set; } = null!;
    public Guid LopId { get; set; }
    public Lop Lop { get; set; } = null!;
    public Guid NamHocId { get; set; }
    public NamHoc NamHoc { get; set; } = null!;

    public static GhiDanh Create(Guid thieuNhiId, Lop lop, DateTime now) => new()
    {
        ThieuNhiId = thieuNhiId,
        NamHocId = lop.NamHocId,
        LopId = lop.Id,
        CreatedAt = now,
        UpdatedAt = now
    };

    public void MoveTo(Lop lop, DateTime now)
    {
        LopId = lop.Id;
        UpdatedAt = now;
    }
}
