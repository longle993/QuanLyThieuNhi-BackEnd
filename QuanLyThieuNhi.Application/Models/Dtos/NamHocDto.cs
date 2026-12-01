using QuanLyThieuNhi.Domain.Entities.UserEntities;

namespace QuanLyThieuNhi.Application.Models.Dtos;

public sealed record NamHocDto(Guid Id, string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay)
{
    internal static NamHocDto FromEntity(NamHoc namHoc) =>
        new(namHoc.Id, namHoc.TenNamHoc, namHoc.TuNgay, namHoc.DenNgay);
}
