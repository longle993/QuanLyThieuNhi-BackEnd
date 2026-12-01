using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.ThieuNhi;

public sealed record GetThieuNhiByIdQuery(Guid Id) : IRequest<ThieuNhiDto>;

public sealed class GetThieuNhiByIdQueryValidator : AbstractValidator<GetThieuNhiByIdQuery>
{
    public GetThieuNhiByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

internal sealed class GetThieuNhiByIdQueryHandler(IThieuNhiService service)
    : IRequestHandler<GetThieuNhiByIdQuery, ThieuNhiDto>
{
    public async Task<ThieuNhiDto> Handle(GetThieuNhiByIdQuery request, CancellationToken ct)
    {
        return await service.GetDetailsAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(ThieuNhi), request.Id);
    }
}
