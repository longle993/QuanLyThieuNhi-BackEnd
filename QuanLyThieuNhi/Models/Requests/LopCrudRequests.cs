using MediatR;
using QuanLyThieuNhi.Application.Commands.LopCommand.DeleteLop;
using QuanLyThieuNhi.Application.Commands.LopCommand.UpdateLop;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Application.Queries.Lop;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Models.Interfaces;

namespace QuanLyThieuNhi.Models.Requests;

public sealed record RequestGetLopList(Guid? NamHocId) : IApiRequest<IReadOnlyList<LopDto>>
{
    public IRequest<IReadOnlyList<LopDto>> ToRequest() => new GetLopListQuery(NamHocId);
}

public record RequestCreateLopDto(string TenLop, PhanNganh PhanNganh, Guid NamHocId);

public sealed record UpdateLopBody(string TenLop, PhanNganh PhanNganh, Guid? NamHocId);

public sealed record RequestUpdateLop(Guid Id, UpdateLopBody Body) : IApiRequest
{
    public IRequest ToRequest() => new UpdateLopCommand(Id, Body.PhanNganh, Body.TenLop, Body.NamHocId);
}

public sealed record RequestDeleteLop(Guid Id) : IApiRequest
{
    public IRequest ToRequest() => new DeleteLopCommand(Id);
}
