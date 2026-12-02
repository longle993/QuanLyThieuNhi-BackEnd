using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.LichDiemDanh;

public sealed record GetLichDiemDanhByIdQuery(Guid Id) : IRequest<LichDiemDanhDto>;

public sealed record GetLichDiemDanhListQuery(string? DoiTuong = null, DateOnly? NgayTu = null, DateOnly? NgayDen = null)
    : IRequest<IReadOnlyList<LichDiemDanhDto>>
{
    public const string GiaoLyVien = "giaoLyVien";
    public const string ThieuNhi = "thieuNhi";
}

public sealed class GetLichDiemDanhByIdQueryValidator : AbstractValidator<GetLichDiemDanhByIdQuery>
{
    public GetLichDiemDanhByIdQueryValidator() => RuleFor(x => x.Id).NotEmpty();
}

public sealed class GetLichDiemDanhListQueryValidator : AbstractValidator<GetLichDiemDanhListQuery>
{
    public GetLichDiemDanhListQueryValidator()
    {
        RuleFor(x => x.DoiTuong)
            .Must(value => value is null or GetLichDiemDanhListQuery.GiaoLyVien or GetLichDiemDanhListQuery.ThieuNhi)
            .WithMessage("Đối tượng phải là giaoLyVien hoặc thieuNhi.");
        RuleFor(x => x.NgayDen)
            .Must((query, ngayDen) => query.NgayTu is null || ngayDen is null || query.NgayTu <= ngayDen)
            .WithMessage("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
    }
}

internal sealed class GetLichDiemDanhByIdQueryHandler(ILichDiemDanhService service)
    : IRequestHandler<GetLichDiemDanhByIdQuery, LichDiemDanhDto>
{
    public async Task<LichDiemDanhDto> Handle(GetLichDiemDanhByIdQuery request, CancellationToken ct)
    {
        var item = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException("Lịch điểm danh", request.Id);
        return LichDiemDanhDto.From(item);
    }
}

internal sealed class GetLichDiemDanhListQueryHandler(ILichDiemDanhService service)
    : IRequestHandler<GetLichDiemDanhListQuery, IReadOnlyList<LichDiemDanhDto>>
{
    public async Task<IReadOnlyList<LichDiemDanhDto>> Handle(GetLichDiemDanhListQuery request, CancellationToken ct)
    {
        var isGiaoLyVien = request.DoiTuong == GetLichDiemDanhListQuery.GiaoLyVien;
        var isThieuNhi = request.DoiTuong == GetLichDiemDanhListQuery.ThieuNhi;
        var ngayTu = request.NgayTu;
        var ngayDen = request.NgayDen;
        var items = await service.GetAllAsync(item =>
            (!isGiaoLyVien || item.IsGiaoLyVien)
            && (!isThieuNhi || item.IsThieuNhi)
            && (ngayTu == null || item.Ngay >= ngayTu)
            && (ngayDen == null || item.Ngay <= ngayDen), ct);
        return items.ConvertAll(LichDiemDanhDto.From);
    }
}
