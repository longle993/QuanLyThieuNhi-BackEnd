using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;

namespace QuanLyThieuNhi.Application.Queries.ThieuNhi;

public sealed record GetThieuNhiListQuery : IRequest<IReadOnlyList<ThieuNhiDto>>;

internal sealed class GetThieuNhiListQueryHandler(IThieuNhiService service)
    : IRequestHandler<GetThieuNhiListQuery, IReadOnlyList<ThieuNhiDto>>
{
    public async Task<IReadOnlyList<ThieuNhiDto>> Handle(GetThieuNhiListQuery request, CancellationToken ct)
    {
        return await service.GetAllAsync(ct);
    }
}
