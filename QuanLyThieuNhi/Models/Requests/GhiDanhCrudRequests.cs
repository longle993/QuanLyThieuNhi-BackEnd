using MediatR;
using QuanLyThieuNhi.Application.Commands.GhiDanhCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.GhiDanh;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestGetGhiDanhList(Guid? NamHocId, Guid? LopId, Guid? ThieuNhiId) : IApiRequest<IReadOnlyList<GhiDanhDto>>
{
    public IRequest<IReadOnlyList<GhiDanhDto>> ToRequest() => new GetGhiDanhListQuery(NamHocId, LopId, ThieuNhiId);
}

public sealed record RequestGetGhiDanhById(Guid Id) : IApiRequest<GhiDanhDto>
{
    public IRequest<GhiDanhDto> ToRequest() => new GetGhiDanhByIdQuery(Id);
}

public sealed record RequestCreateGhiDanh(Guid ThieuNhiId, Guid LopId, Guid NamHocId) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateGhiDanhCommand(ThieuNhiId, LopId, NamHocId);
}

public sealed record UpdateGhiDanhBody(Guid LopId);

public sealed record RequestUpdateGhiDanh(Guid Id, UpdateGhiDanhBody Body) : IApiRequest
{
    public IRequest ToRequest() => new UpdateGhiDanhCommand(Id, Body.LopId);
}

public sealed record RequestDeleteGhiDanh(Guid Id) : IApiRequest
{
    public IRequest ToRequest() => new DeleteGhiDanhCommand(Id);
}
