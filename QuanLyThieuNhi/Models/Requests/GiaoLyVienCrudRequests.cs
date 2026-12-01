using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.AddGiaoLyVien;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.DeleteGiaoLyVien;
using QuanLyThieuNhi.Application.Commands.GiaoLyVienCommand.UpdateGiaoLyVien;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GiaoLyVien;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestGetGiaoLyVienList : IApiRequest<IReadOnlyList<GiaoLyVienListItemDto>>
{
    public IRequest<IReadOnlyList<GiaoLyVienListItemDto>> ToRequest() => new GetGiaoLyVienListQuery();
}

public class RequestGetGiaoLyVienById : IApiRequest<GiaoLyVienDto?>
{
    [FromRoute(Name = "id")]
    public Guid Id { get; init; } = default!;

    public IRequest<GiaoLyVienDto?> ToRequest()
    {
        return new GetGiaoLyVienByIdQuery(Id);
    }
}

public sealed record RequestCreateGiaoLyVien : IApiRequest<Guid>
{
    public string TenThanh { get; init; } = default!;
    public string HoTenDem { get; init; } = default!;
    public string Ten { get; init; } = default!;
    public DateOnly NgaySinh { get; init; } = default!;
    public Gender GioiTinh { get; init; } = default!;

    public IRequest<Guid> ToRequest()
        => new CreateGiaoLyVienCommand(TenThanh, HoTenDem, Ten, NgaySinh, GioiTinh);
}

public sealed record UpdateGiaoLyVienBody(
    string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh, Gender GioiTinh);

public sealed record RequestUpdateGiaoLyVien(Guid Id, UpdateGiaoLyVienBody Body) : IApiRequest
{
    public IRequest ToRequest()
        => new UpdateGiaoLyVienCommand(Id, Body.TenThanh, Body.HoTenDem, Body.Ten, Body.NgaySinh, Body.GioiTinh);
}

public sealed record RequestDeleteGiaoLyVien(Guid Id) : IApiRequest
{
    public IRequest ToRequest() => new DeleteGiaoLyVienCommand(Id);
}
