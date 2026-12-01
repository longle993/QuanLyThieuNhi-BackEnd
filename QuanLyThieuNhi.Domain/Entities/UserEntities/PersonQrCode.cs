namespace QuanLyThieuNhi.Domain.Entities.UserEntities;

public sealed class PersonQrCode : BaseEntity
{
    public const int CodeLength = 64;

    public Guid? GiaoLyVienId { get; set; }
    public Guid? ThieuNhiId { get; set; }
    public string Code { get; set; } = string.Empty;
}
