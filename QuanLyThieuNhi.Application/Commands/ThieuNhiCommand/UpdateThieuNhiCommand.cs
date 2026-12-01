using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;

public sealed record UpdateThieuNhiCommand(
    Guid Id, string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh,
    Gender GioiTinh, Guid LopId, string SoDienThoaiPhuHuynh) : IRequest;

public sealed class UpdateThieuNhiCommandValidator : AbstractValidator<UpdateThieuNhiCommand>
{
    public UpdateThieuNhiCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TenThanh).NotEmpty().MaximumLength(50);
        RuleFor(x => x.HoTenDem).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Ten).NotEmpty().MaximumLength(50);
        RuleFor(x => x.NgaySinh).NotEmpty();
        RuleFor(x => x.GioiTinh).IsInEnum();
        RuleFor(x => x.LopId).NotEmpty();
        RuleFor(x => x.SoDienThoaiPhuHuynh).NotNull().MaximumLength(20);
    }
}

internal sealed class UpdateThieuNhiCommandHandler(
    IThieuNhiService service, ILopService lopService, IGhiDanhService ghiDanhService, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateThieuNhiCommand>
{
    public async Task Handle(UpdateThieuNhiCommand request, CancellationToken ct)
    {
        var thieuNhi = await service.GetByIdAsync(request.Id, ct)
            ?? throw new NotFoundException(nameof(ThieuNhi), request.Id);
        var lop = await lopService.GetByIdAsync(request.LopId, ct)
            ?? throw new NotFoundException(nameof(Lop), request.LopId);
        var enrollment = await ghiDanhService.GetByChildAndYearAsync(thieuNhi.Id, lop.NamHocId, ct);
        var now = DateTime.UtcNow;
        if (enrollment is null)
        {
            ghiDanhService.Add(GhiDanh.Create(thieuNhi.Id, lop, now));
        }
        else if (enrollment.LopId != lop.Id)
        {
            enrollment.MoveTo(lop, now);
        }

        thieuNhi.TenThanh = request.TenThanh;
        thieuNhi.HoTenDem = request.HoTenDem;
        thieuNhi.Ten = request.Ten;
        thieuNhi.NgaySinh = request.NgaySinh;
        thieuNhi.GioiTinh = request.GioiTinh;
        thieuNhi.SoDienThoaiPhuHuynh = request.SoDienThoaiPhuHuynh;
        thieuNhi.UpdatedAt = now;
        await unitOfWork.SaveChangesAsync(ct);
    }
}
