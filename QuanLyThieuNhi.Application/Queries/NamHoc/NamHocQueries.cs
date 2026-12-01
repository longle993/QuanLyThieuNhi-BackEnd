using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.NamHoc;

public sealed record GetNamHocByIdQuery(Guid Id) : IRequest<NamHocDto>;

public sealed record GetNamHocListQuery
    : IRequest<IReadOnlyList<NamHocDto>>;

public sealed class GetNamHocByIdQueryValidator : AbstractValidator<GetNamHocByIdQuery>
{
    public GetNamHocByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class GetNamHocByIdQueryHandler(INamHocService service)
    : IRequestHandler<GetNamHocByIdQuery, NamHocDto>
{
    public async Task<NamHocDto> Handle(GetNamHocByIdQuery request, CancellationToken ct)
    {
        var entity = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(NamHoc), request.Id);
        return NamHocDto.FromEntity(entity);
    }
}

internal sealed class GetNamHocListQueryHandler(INamHocService service)
    : IRequestHandler<GetNamHocListQuery, IReadOnlyList<NamHocDto>>
{
    public async Task<IReadOnlyList<NamHocDto>> Handle(GetNamHocListQuery request, CancellationToken ct)
    {
        var entities = await service.GetListAsync(ct);
        return entities.Select(NamHocDto.FromEntity).ToArray();
    }
}
