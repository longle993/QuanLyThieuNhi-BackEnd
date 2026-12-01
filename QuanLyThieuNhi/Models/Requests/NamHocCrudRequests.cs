using MediatR;
using QuanLyThieuNhi.Application.Commands.NamHocCommand;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.NamHoc;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestGetNamHocList : IApiRequest<IReadOnlyList<NamHocDto>>
{
    public IRequest<IReadOnlyList<NamHocDto>> ToRequest() => new GetNamHocListQuery();
}

public sealed record RequestGetNamHocById(Guid Id) : IApiRequest<NamHocDto>
{
    public IRequest<NamHocDto> ToRequest() => new GetNamHocByIdQuery(Id);
}

public sealed record RequestCreateNamHoc(string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay) : IApiRequest<Guid>
{
    public IRequest<Guid> ToRequest() => new CreateNamHocCommand(TenNamHoc, TuNgay, DenNgay);
}

public sealed record UpdateNamHocBody(string TenNamHoc, DateOnly TuNgay, DateOnly DenNgay);

public sealed record RequestUpdateNamHoc(Guid Id, UpdateNamHocBody Body) : IApiRequest
{
    public IRequest ToRequest() => new UpdateNamHocCommand(Id, Body.TenNamHoc, Body.TuNgay, Body.DenNgay);
}

public sealed record RequestDeleteNamHoc(Guid Id) : IApiRequest
{
    public IRequest ToRequest() => new DeleteNamHocCommand(Id);
}
