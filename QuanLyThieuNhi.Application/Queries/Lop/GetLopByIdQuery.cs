using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using FluentValidation;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;
using System;
using System.Collections.Generic;
using System.Text;

namespace QuanLyThieuNhi.Application.Queries.Lop
{
    public record GetLopByIdQuery(Guid Id) : IRequest<LopDto?>;
    public sealed class GetLopByIdQueryValidator : AbstractValidator<GetLopByIdQuery>
    {
        public GetLopByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
    }

    public sealed class GetLopByIdQueryHandler(ILopService service) : IRequestHandler<GetLopByIdQuery, LopDto?>
    {
        public async Task<LopDto?> Handle(GetLopByIdQuery request, CancellationToken cancellationToken)
        {
            var lop = await service.GetByIdAsync(request.Id, cancellationToken);
            if (lop is null) throw new NotFoundException(nameof(Lop), request.Id);
            return new LopDto(lop.Id, lop.TenLop, lop.PhanNganh, lop.NamHocId);
        }
    }
}
