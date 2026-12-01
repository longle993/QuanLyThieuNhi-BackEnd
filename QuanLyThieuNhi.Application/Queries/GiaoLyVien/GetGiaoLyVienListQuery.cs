using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;

namespace QuanLyThieuNhi.Application.Queries.GiaoLyVien;

public sealed record GetGiaoLyVienListQuery : IRequest<IReadOnlyList<GiaoLyVienListItemDto>>;

internal sealed class GetGiaoLyVienListQueryHandler(IGiaoLyVienService service)
    : IRequestHandler<GetGiaoLyVienListQuery, IReadOnlyList<GiaoLyVienListItemDto>>
{
    public async Task<IReadOnlyList<GiaoLyVienListItemDto>> Handle(GetGiaoLyVienListQuery request, CancellationToken ct)
    {
        var entities = await service.GetAllAsync(x => true, ct);
        return entities.Select(x => new GiaoLyVienListItemDto(
            x.Id, x.TenThanh, x.HoTenDem, x.Ten, x.NgaySinh, x.GioiTinh)).ToArray();
    }
}
