using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.GhiDanh;

public sealed record GetGhiDanhByIdQuery(Guid Id) : IRequest<GhiDanhDto>;

public sealed record GetGhiDanhListQuery(Guid? NamHocId = null, Guid? LopId = null, Guid? ThieuNhiId = null)
    : IRequest<IReadOnlyList<GhiDanhDto>>;

public sealed class GetGhiDanhByIdQueryValidator : AbstractValidator<GetGhiDanhByIdQuery>
{
    public GetGhiDanhByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class GetGhiDanhListQueryValidator : AbstractValidator<GetGhiDanhListQuery>
{
    public GetGhiDanhListQueryValidator()
    {
        RuleFor(x => x.NamHocId).NotEqual(Guid.Empty);
        RuleFor(x => x.LopId).NotEqual(Guid.Empty);
        RuleFor(x => x.ThieuNhiId).NotEqual(Guid.Empty);
    }
}

internal sealed class GetGhiDanhByIdQueryHandler(IGhiDanhService service)
    : IRequestHandler<GetGhiDanhByIdQuery, GhiDanhDto>
{
    public async Task<GhiDanhDto> Handle(GetGhiDanhByIdQuery request, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(GhiDanh), request.Id);
        return GhiDanhDto.FromEntity(entity);
    }
}

internal sealed class GetGhiDanhListQueryHandler(IGhiDanhService service)
    : IRequestHandler<GetGhiDanhListQuery, IReadOnlyList<GhiDanhDto>>
{
    public async Task<IReadOnlyList<GhiDanhDto>> Handle(GetGhiDanhListQuery request, CancellationToken ct)
    {
        var entities = await service.GetListAsync(request.NamHocId, request.LopId, request.ThieuNhiId, ct);
        return entities.Select(GhiDanhDto.FromEntity).ToArray();
    }
}
