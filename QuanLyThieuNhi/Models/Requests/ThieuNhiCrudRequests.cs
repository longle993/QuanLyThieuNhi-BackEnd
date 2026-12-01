using MediatR;
using QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.ThieuNhi;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestGetThieuNhiList : IApiRequest<IReadOnlyList<ThieuNhiDto>>
{
    public IRequest<IReadOnlyList<ThieuNhiDto>> ToRequest() => new GetThieuNhiListQuery();
}

public sealed record RequestGetThieuNhiById(Guid Id) : IApiRequest<ThieuNhiDto>
{
    public IRequest<ThieuNhiDto> ToRequest() => new GetThieuNhiByIdQuery(Id);
}

public sealed record ThieuNhiBody(
    string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh, Gender GioiTinh,
    Guid LopId, string? SoDienThoaiPhuHuynh);

public sealed record RequestCreateThieuNhi(ThieuNhiBody Body) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateThieuNhiCommand(
        Body.TenThanh, Body.HoTenDem, Body.Ten, Body.NgaySinh, Body.GioiTinh,
        Body.LopId, Body.SoDienThoaiPhuHuynh ?? string.Empty);
}

public sealed record RequestUpdateThieuNhi(Guid Id, ThieuNhiBody Body) : IApiRequest
{
    public IRequest ToRequest() => new UpdateThieuNhiCommand(
        Id, Body.TenThanh, Body.HoTenDem, Body.Ten, Body.NgaySinh, Body.GioiTinh,
        Body.LopId, Body.SoDienThoaiPhuHuynh ?? string.Empty);
}

public sealed record RequestDeleteThieuNhi(Guid Id) : IApiRequest
{
    public IRequest ToRequest() => new DeleteThieuNhiCommand(Id);
}
