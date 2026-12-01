using FluentValidation;
using MediatR;
using QuanLyThieuNhi.Application.Interfaces;
using QuanLyThieuNhi.Domain.Entities.UserEntities;
using QuanLyThieuNhi.Domain.Enums;
using QuanLyThieuNhi.Domain.Exceptions;

namespace QuanLyThieuNhi.Application.Commands.ThieuNhiCommand;

public sealed record CreateThieuNhiCommand(
    string TenThanh, string HoTenDem, string Ten, DateOnly NgaySinh,
    Gender GioiTinh, Guid LopId, string SoDienThoaiPhuHuynh) : IRequest<Guid>;

public sealed class CreateThieuNhiCommandValidator : AbstractValidator<CreateThieuNhiCommand>
{
    public CreateThieuNhiCommandValidator()
    {
        RuleFor(x => x.TenThanh).NotEmpty().MaximumLength(50);
        RuleFor(x => x.HoTenDem).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Ten).NotEmpty().MaximumLength(50);
        RuleFor(x => x.NgaySinh).NotEmpty();
        RuleFor(x => x.GioiTinh).IsInEnum();
        RuleFor(x => x.LopId).NotEmpty();
        RuleFor(x => x.SoDienThoaiPhuHuynh).NotNull().MaximumLength(20);
    }
}

internal sealed class CreateThieuNhiCommandHandler(IThieuNhiService service, ILopService lopService, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateThieuNhiCommand, Guid>
{
    public async Task<Guid> Handle(CreateThieuNhiCommand request, CancellationToken ct)
    {
        var lop = await lopService.GetByIdAsync(request.LopId, ct)
            ?? throw new NotFoundException(nameof(Lop), request.LopId);

        var now = DateTime.UtcNow;
        var thieuNhi = new ThieuNhi
        {
            TenThanh = request.TenThanh,
            HoTenDem = request.HoTenDem,
            Ten = request.Ten,
            NgaySinh = request.NgaySinh,
            GioiTinh = request.GioiTinh,
            SoDienThoaiPhuHuynh = request.SoDienThoaiPhuHuynh,
            CreatedAt = now,
            UpdatedAt = now
        };
        thieuNhi.GhiDanhs.Add(GhiDanh.Create(thieuNhi.Id, lop, now));
        service.Add(thieuNhi);
        await unitOfWork.SaveChangesAsync(ct);
        return thieuNhi.Id;
    }
}
