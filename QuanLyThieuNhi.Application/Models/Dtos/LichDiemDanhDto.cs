using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Models.Dtos;

public sealed record LichDiemDanhDto(Guid Id, DateOnly Ngay, DayOfWeek Thu, TimeOnly GioTu, TimeOnly GioDen,
    bool IsGiaoLyVien, bool IsThieuNhi, DateTime CreatedAt, DateTime UpdatedAt)
{
    internal static LichDiemDanhDto From(LichDiemDanh item) =>
        new(item.Id, item.Ngay, item.Thu, item.GioTu, item.GioDen, item.IsGiaoLyVien, item.IsThieuNhi,
            item.CreatedAt, item.UpdatedAt);
}
