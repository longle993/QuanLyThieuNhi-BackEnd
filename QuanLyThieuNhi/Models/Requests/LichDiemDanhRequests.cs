using System.Text.Json.Serialization;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using QuanLyThieuNhi.Application.Commands.LichDiemDanhCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.LichDiemDanh;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed class RequestGetLichDiemDanhList : IApiRequest<IReadOnlyList<LichDiemDanhDto>>
{
    [FromQuery] public string? DoiTuong { get; init; }
    [FromQuery] public DateOnly? NgayTu { get; init; }
    [FromQuery] public DateOnly? NgayDen { get; init; }

    public IRequest<IReadOnlyList<LichDiemDanhDto>> ToRequest() => new GetLichDiemDanhListQuery(DoiTuong, NgayTu, NgayDen);
}

public sealed class RequestGetLichDiemDanhById : IApiRequest<LichDiemDanhDto>
{
    [FromRoute] public Guid Id { get; init; }

    public IRequest<LichDiemDanhDto> ToRequest() => new GetLichDiemDanhByIdQuery(Id);
}

public sealed record LichDiemDanhBody(
    [property: JsonRequired] DateOnly Ngay,
    [property: JsonRequired] TimeOnly GioTu,
    [property: JsonRequired] TimeOnly GioDen,
    bool IsGiaoLyVien, bool IsThieuNhi);

public sealed class RequestCreateLichDiemDanh : IApiRequest<Guid>
{
    [FromBody] public LichDiemDanhBody Body { get; init; } = null!;

    public IRequest<Guid> ToRequest() =>
        new CreateLichDiemDanhCommand(Body.Ngay, Body.GioTu, Body.GioDen, Body.IsGiaoLyVien, Body.IsThieuNhi);
}

public sealed class RequestUpdateLichDiemDanh : IApiRequest
{
    [FromRoute] public Guid Id { get; init; }
    [FromBody] public LichDiemDanhBody Body { get; init; } = null!;

    public IRequest ToRequest() =>
        new UpdateLichDiemDanhCommand(Id, Body.Ngay, Body.GioTu, Body.GioDen, Body.IsGiaoLyVien, Body.IsThieuNhi);
}

public sealed class RequestDeleteLichDiemDanh : IApiRequest
{
    [FromRoute] public Guid Id { get; init; }

    public IRequest ToRequest() => new DeleteLichDiemDanhCommand(Id);
}

public sealed record LichDiemDanhBulkBody(
    [property: JsonRequired] DateOnly NgayTu,
    [property: JsonRequired] DateOnly NgayDen,
    IReadOnlyList<DayOfWeek> DanhSachThu,
    [property: JsonRequired] TimeOnly GioTu,
    [property: JsonRequired] TimeOnly GioDen,
    bool IsGiaoLyVien, bool IsThieuNhi);

public sealed class RequestCreateLichDiemDanhBulk : IApiRequest<IReadOnlyList<Guid>>
{
    [FromBody] public LichDiemDanhBulkBody Body { get; init; } = null!;

    public IRequest<IReadOnlyList<Guid>> ToRequest() =>
        new CreateLichDiemDanhBulkCommand(Body.NgayTu, Body.NgayDen, Body.DanhSachThu, Body.GioTu, Body.GioDen,
            Body.IsGiaoLyVien, Body.IsThieuNhi);
}
