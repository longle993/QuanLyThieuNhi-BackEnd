using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using FluentValidation;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.GiaoLyVien
{
    public record GetGiaoLyVienByIdQuery(Guid Id) : IRequest<GiaoLyVienDto?>;
    public sealed class GetGiaoLyVienByIdQueryValidator : AbstractValidator<GetGiaoLyVienByIdQuery>
    {
        public GetGiaoLyVienByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
    }

    public class GetGiaoLyVienByIdQueryHandler (IGiaoLyVienService giaoLyVienService) : IRequestHandler<GetGiaoLyVienByIdQuery, GiaoLyVienDto?>
    {
        public async Task<GiaoLyVienDto?> Handle(GetGiaoLyVienByIdQuery request, CancellationToken cancellationToken)
        {
            var giaoLyVien = await giaoLyVienService.GetByIdAsync(request.Id, cancellationToken);
            if (giaoLyVien is null) throw new NotFoundException(nameof(GiaoLyVien), request.Id);
            return new GiaoLyVienDto(
                giaoLyVien.TenThanh,
                giaoLyVien.HoTenDem,
                giaoLyVien.Ten,
                giaoLyVien.NgaySinh,
                giaoLyVien.GioiTinh
            );
        
        }
    }
}
