using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Application.Models.Dtos;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Queries.Qr;

public sealed record GetQrScanDetailsQuery(QrOwner Owner, Guid? NamHocId) : IRequest<QrScanDto>;

internal sealed class GetQrScanDetailsQueryHandler(
    IGiaoLyVienService giaoLyVienService, IThieuNhiService thieuNhiService, IGhiDanhService ghiDanhService,
    ILopService lopService) : IRequestHandler<GetQrScanDetailsQuery, QrScanDto>
{
    public async Task<QrScanDto> Handle(GetQrScanDetailsQuery request, CancellationToken ct)
    {
        var personId = request.Owner.PersonId;
        if (request.Owner.Kind == QrPersonKind.GiaoLyVien)
        {
            var giaoLyVien = await giaoLyVienService.GetByIdAsync(personId, ct)
                ?? throw new NotFoundException(nameof(GiaoLyVien), personId);
            return new QrScanDto("giaoLyVien", personId, giaoLyVien.TenThanh, giaoLyVien.HoTenDem, giaoLyVien.Ten, null);
        }

        var thieuNhi = await thieuNhiService.GetDetailsAsync(personId, ct)
            ?? throw new NotFoundException(nameof(ThieuNhi), personId);
        var lopId = thieuNhi.LopId;
        if (request.NamHocId is { } yearId)
        {
            var ghiDanh = await ghiDanhService.GetByChildAndYearAsync(personId, yearId, ct);
            lopId = ghiDanh?.LopId;
        }

        var lop = lopId is { } id ? await lopService.GetByIdAsync(id, ct) : null;
        var lopDto = lop is null ? null : new QrClassDto(lop.NamHocId, lop.Id, lop.TenLop, lop.PhanNganh);
        return new QrScanDto("thieuNhi", personId, thieuNhi.TenThanh, thieuNhi.HoTenDem, thieuNhi.Ten, lopDto);
    }
}
