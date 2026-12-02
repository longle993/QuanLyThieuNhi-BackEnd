namespace QuanLyThieuNhi.Domain.Entities.UserEntities;

public sealed class LichDiemDanh
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public DateOnly Ngay { get; private set; }
    public DayOfWeek Thu => Ngay.DayOfWeek;
    public TimeOnly GioTu { get; private set; }
    public TimeOnly GioDen { get; private set; }
    public bool IsGiaoLyVien { get; private set; }
    public bool IsThieuNhi { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public static LichDiemDanh Create(DateOnly ngay, TimeOnly gioTu, TimeOnly gioDen,
        bool isGiaoLyVien, bool isThieuNhi, DateTime utcNow)
    {
        var item = new LichDiemDanh { CreatedAt = utcNow };
        item.Update(ngay, gioTu, gioDen, isGiaoLyVien, isThieuNhi, utcNow);
        return item;
    }

    private LichDiemDanh() { }

    public void Update(DateOnly ngay, TimeOnly gioTu, TimeOnly gioDen, bool isGiaoLyVien, bool isThieuNhi, DateTime utcNow)
    {
        if (gioTu >= gioDen)
        {
            throw new ArgumentException("Giờ bắt đầu phải trước giờ kết thúc.", nameof(gioTu));
        }

        if (!isGiaoLyVien && !isThieuNhi)
        {
            throw new ArgumentException("Phải chọn ít nhất một đối tượng.", nameof(isGiaoLyVien));
        }

        Ngay = ngay;
        GioTu = gioTu;
        GioDen = gioDen;
        IsGiaoLyVien = isGiaoLyVien;
        IsThieuNhi = isThieuNhi;
        UpdatedAt = utcNow;
    }
}
