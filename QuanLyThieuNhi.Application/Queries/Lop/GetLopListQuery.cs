using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;

namespace QuanLyThieuNhi.Application.Queries.Lop;

public sealed record GetLopListQuery(Guid? NamHocId = null) : IRequest<IReadOnlyList<LopDto>>;

public sealed class GetLopListQueryValidator : AbstractValidator<GetLopListQuery>
{
    public GetLopListQueryValidator() => RuleFor(x => x.NamHocId).NotEqual(Guid.Empty);
}

internal sealed class GetLopListQueryHandler(ILopService service)
    : IRequestHandler<GetLopListQuery, IReadOnlyList<LopDto>>
{
    public async Task<IReadOnlyList<LopDto>> Handle(GetLopListQuery request, CancellationToken ct)
    {
        var entities = await service.GetAllAsync(request.NamHocId, ct);
        return entities.Select(x => new LopDto(
            x.Id, x.TenLop, x.PhanNganh, x.NamHocId)).ToArray();
    }
}
