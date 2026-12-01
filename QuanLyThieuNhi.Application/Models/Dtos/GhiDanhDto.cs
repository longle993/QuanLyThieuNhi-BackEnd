using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Models.Dtos;

public sealed record GhiDanhDto(Guid Id, Guid ThieuNhiId, Guid LopId, Guid NamHocId)
{
    internal static GhiDanhDto FromEntity(GhiDanh ghiDanh) =>
        new(ghiDanh.Id, ghiDanh.ThieuNhiId, ghiDanh.LopId, ghiDanh.NamHocId);
}
